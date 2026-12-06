using System;
using System.ServiceProcess;
using System.Threading;
using VictusBattery.Core;

namespace VictusBattery.Service
{
    public sealed class VictusLimiterService : ServiceBase
    {
        private const int PollIntervalMs = 10000;
        private const int WakeRecheckDelayMs = 3000;
        private const double TelemetryStaleMs = 1000.0;

        private readonly IBatteryHardware _hardware;
        private readonly ConfigAndStateStore _store;
        private readonly object _syncLock;

        private Timer _pollTimer;
        private Timer _wakeRecheckTimer;
        private IpcServer _ipcServer;
        private LimiterStatus _latestStatus;
        private DateTime _lastTelemetryUtc;
        private string _lastActionMessage;
        private ChargeMode _currentDesiredMode;
        private volatile bool _stopping;

        public VictusLimiterService()
            : this(new HpBiosWmiClient(), new ConfigAndStateStore())
        {
        }

        public VictusLimiterService(IBatteryHardware hardware, ConfigAndStateStore store)
        {
            if (hardware == null)
            {
                throw new ArgumentNullException("hardware");
            }
            if (store == null)
            {
                throw new ArgumentNullException("store");
            }

            _hardware = hardware;
            _store = store;
            _syncLock = new object();
            _lastTelemetryUtc = DateTime.MinValue;
            _lastActionMessage = "Initialized";
            _currentDesiredMode = ChargeMode.Auto;

            ServiceName = ConfigAndStateStore.ServiceName;
            CanHandlePowerEvent = true;
            CanShutdown = true;
            CanStop = true;
        }

        protected override void OnStart(string[] args)
        {
            _stopping = false;
            LogMessage("VictusLimiterService starting.");

            EvaluateAndApply("service-start");

            _ipcServer = new IpcServer(ConfigAndStateStore.PipeName, HandleIpcRequest, LogMessage);
            _ipcServer.Start();

            _wakeRecheckTimer = new Timer(OnWakeRecheckTick, null, Timeout.Infinite, Timeout.Infinite);
            _pollTimer = new Timer(OnPollTick, null, PollIntervalMs, PollIntervalMs);
        }

        protected override void OnStop()
        {
            _stopping = true;
            LogMessage("VictusLimiterService stopping.");
            CleanupTimersAndIpc();
            MarkServiceStoppedInStatus();
        }

        protected override void OnShutdown()
        {
            _stopping = true;
            LogMessage("System shutdown notification received.");

            lock (_syncLock)
            {
                try
                {
                    LimiterConfig config = _store.LoadConfig();
                    BatterySnapshot battery = null;
                    try
                    {
                        battery = _hardware.ReadBattery();
                    }
                    catch (Exception ex)
                    {
                        LogMessage("Shutdown battery read error: " + ex.Message);
                    }

                    ChargeMode shutdownMode = ChargePolicyEngine.EvaluateShutdownMode(config, _currentDesiredMode, battery);
                    uint rc = _hardware.SetChargeMode(shutdownMode);
                    LogMessage(string.Format("Shutdown applied ChargeMode={0} (rc={1}).", shutdownMode, rc));
                }
                catch (Exception ex)
                {
                    LogMessage("Shutdown WMI apply error: " + ex.Message);
                }
            }

            CleanupTimersAndIpc();
            MarkServiceStoppedInStatus();
            base.OnShutdown();
        }

        protected override bool OnPowerEvent(PowerBroadcastStatus powerStatus)
        {
            if (powerStatus == PowerBroadcastStatus.PowerStatusChange ||
                powerStatus == PowerBroadcastStatus.ResumeAutomatic ||
                powerStatus == PowerBroadcastStatus.ResumeSuspend ||
                powerStatus == PowerBroadcastStatus.ResumeCritical)
            {
                string trigger = "power-" + powerStatus.ToString();
                ThreadPool.QueueUserWorkItem(delegate(object state)
                {
                    if (!_stopping)
                    {
                        EvaluateAndApply((string)state);
                    }
                }, trigger);

                lock (_syncLock)
                {
                    if (!_stopping && _wakeRecheckTimer != null)
                    {
                        try
                        {
                            _wakeRecheckTimer.Change(WakeRecheckDelayMs, Timeout.Infinite);
                        }
                        catch
                        {
                        }
                    }
                }
            }

            return base.OnPowerEvent(powerStatus);
        }

        public void EvaluateAndApply(string trigger)
        {
            lock (_syncLock)
            {
                if (_stopping)
                {
                    return;
                }

                try
                {
                    LimiterConfig config = _store.LoadConfig();
                    PersistedState priorState = _store.LoadState();
                    BatterySnapshot battery = _hardware.ReadBattery();
                    FirmwareReadback firmware = _hardware.ReadChargeMode();

                    PolicyDecision decision = ChargePolicyEngine.Evaluate(config, priorState, battery, firmware);
                    _currentDesiredMode = decision.DesiredMode;

                    if (decision.ClearBypassFlag)
                    {
                        config.BypassOnceTo100 = false;
                        _store.SaveConfig(config);
                        LogMessage("BypassOnceTo100 reached 100% and was cleared.");
                    }

                    string actionMsg = decision.Reason;
                    if (decision.NeedsHardwareWrite)
                    {
                        uint rc = _hardware.SetChargeMode(decision.DesiredMode);
                        firmware = _hardware.ReadChargeMode();
                        actionMsg = string.Format(
                            "[{0}] {1} -> WMI write {2} (rc={3}, readback={4})",
                            trigger,
                            decision.Reason,
                            decision.DesiredMode,
                            rc,
                            firmware != null ? firmware.RawModeByte.ToString() : "null");
                        LogMessage(actionMsg);
                    }

                    _lastActionMessage = actionMsg;

                    string desiredStr = decision.DesiredMode.ToString();
                    if (priorState == null || !string.Equals(priorState.DesiredMode, desiredStr, StringComparison.Ordinal))
                    {
                        PersistedState nextState = new PersistedState();
                        nextState.DesiredMode = desiredStr;
                        nextState.LastUpdatedUtc = DateTime.UtcNow.ToString("o");
                        _store.SaveState(nextState);
                    }

                    LimiterStatus status = new LimiterStatus();
                    status.ServiceRunning = true;
                    status.Config = config.Clone();
                    status.Battery = battery;
                    status.Firmware = firmware;
                    status.DesiredMode = desiredStr;
                    status.LastActionMessage = _lastActionMessage;
                    status.UpdatedAtLocal = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                    _latestStatus = status;
                    _lastTelemetryUtc = DateTime.UtcNow;
                    _store.SaveStatus(status);
                }
                catch (Exception ex)
                {
                    _lastActionMessage = string.Format("[{0}] Error: {1}", trigger, ex.Message);
                    LogMessage(_lastActionMessage);
                }
            }
        }

        private IpcResponse HandleIpcRequest(IpcRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.Command))
            {
                IpcResponse bad = new IpcResponse();
                bad.Ok = false;
                bad.Error = "Missing IPC command.";
                return bad;
            }

            string cmd = request.Command.Trim().ToLowerInvariant();
            try
            {
                if (cmd == "status")
                {
                    LimiterStatus current = GetFreshStatus();
                    IpcResponse ok = new IpcResponse();
                    ok.Ok = true;
                    ok.Status = current;
                    return ok;
                }

                if (cmd == "set-config")
                {
                    if (request.Config == null)
                    {
                        IpcResponse badCfg = new IpcResponse();
                        badCfg.Ok = false;
                        badCfg.Error = "Config payload is required for set-config.";
                        return badCfg;
                    }

                    request.Config.ValidateOrThrow();
                    lock (_syncLock)
                    {
                        _store.SaveConfig(request.Config);
                    }
                    EvaluateAndApply("ipc-set-config");

                    IpcResponse ok = new IpcResponse();
                    ok.Ok = true;
                    ok.Status = GetCachedStatus();
                    return ok;
                }

                if (cmd == "bypass")
                {
                    lock (_syncLock)
                    {
                        LimiterConfig cfg = _store.LoadConfig();
                        cfg.BypassOnceTo100 = request.BypassEnable;
                        _store.SaveConfig(cfg);
                    }
                    EvaluateAndApply("ipc-bypass");

                    IpcResponse ok = new IpcResponse();
                    ok.Ok = true;
                    ok.Status = GetCachedStatus();
                    return ok;
                }

                if (cmd == "apply-now")
                {
                    EvaluateAndApply("ipc-apply-now");

                    IpcResponse ok = new IpcResponse();
                    ok.Ok = true;
                    ok.Status = GetCachedStatus();
                    return ok;
                }

                IpcResponse unknown = new IpcResponse();
                unknown.Ok = false;
                unknown.Error = string.Format("Unknown IPC command: {0}", request.Command);
                return unknown;
            }
            catch (Exception ex)
            {
                IpcResponse err = new IpcResponse();
                err.Ok = false;
                err.Error = ex.Message;
                return err;
            }
        }

        private LimiterStatus GetCachedStatus()
        {
            lock (_syncLock)
            {
                return _latestStatus;
            }
        }

        private LimiterStatus GetFreshStatus()
        {
            lock (_syncLock)
            {
                if (_latestStatus == null)
                {
                    EvaluateAndApply("ipc-status-init");
                    return _latestStatus;
                }

                double ageMs = (DateTime.UtcNow - _lastTelemetryUtc).TotalMilliseconds;
                if (ageMs > TelemetryStaleMs)
                {
                    try
                    {
                        LimiterConfig config = _store.LoadConfig();
                        BatterySnapshot battery = _hardware.ReadBattery();
                        FirmwareReadback firmware = _hardware.ReadChargeMode();

                        LimiterStatus refreshed = new LimiterStatus();
                        refreshed.ServiceRunning = !_stopping;
                        refreshed.Config = config.Clone();
                        refreshed.Battery = battery;
                        refreshed.Firmware = firmware;
                        refreshed.DesiredMode = _currentDesiredMode.ToString();
                        refreshed.LastActionMessage = _lastActionMessage;
                        refreshed.UpdatedAtLocal = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                        _latestStatus = refreshed;
                        _lastTelemetryUtc = DateTime.UtcNow;
                    }
                    catch (Exception ex)
                    {
                        LogMessage("Telemetry refresh error: " + ex.Message);
                    }
                }

                return _latestStatus;
            }
        }

        private void OnPollTick(object state)
        {
            if (!_stopping)
            {
                EvaluateAndApply("timer");
            }
        }

        private void OnWakeRecheckTick(object state)
        {
            if (!_stopping)
            {
                EvaluateAndApply("power-wake-recheck");
            }
        }

        private void CleanupTimersAndIpc()
        {
            lock (_syncLock)
            {
                if (_pollTimer != null)
                {
                    try
                    {
                        _pollTimer.Dispose();
                    }
                    catch
                    {
                    }
                    _pollTimer = null;
                }

                if (_wakeRecheckTimer != null)
                {
                    try
                    {
                        _wakeRecheckTimer.Dispose();
                    }
                    catch
                    {
                    }
                    _wakeRecheckTimer = null;
                }
            }

            if (_ipcServer != null)
            {
                try
                {
                    _ipcServer.Stop();
                    _ipcServer.Dispose();
                }
                catch
                {
                }
                _ipcServer = null;
            }
        }

        private void MarkServiceStoppedInStatus()
        {
            lock (_syncLock)
            {
                if (_latestStatus != null)
                {
                    _latestStatus.ServiceRunning = false;
                    _latestStatus.UpdatedAtLocal = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    try
                    {
                        _store.SaveStatus(_latestStatus);
                    }
                    catch
                    {
                    }
                }
            }
        }

        private void LogMessage(string message)
        {
            _store.AppendLog(message);
        }
    }
}
