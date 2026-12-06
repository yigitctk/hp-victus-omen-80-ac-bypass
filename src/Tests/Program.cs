using System;
using System.IO;
using System.Threading;
using VictusBattery.Core;

namespace VictusBattery.Tests
{
    public class Program
    {
        private static int passedCount = 0;
        private static int failedCount = 0;

        private static void Assert(bool condition, string testName)
        {
            if (condition)
            {
                passedCount++;
                Console.WriteLine("[PASS] " + testName);
            }
            else
            {
                failedCount++;
                Console.WriteLine("[FAIL] " + testName);
            }
        }

        private static BatterySnapshot MakeBattery(int percentage, bool powerOnline, bool present)
        {
            BatterySnapshot b = new BatterySnapshot();
            b.BatteryPresent = present;
            b.Percentage = percentage;
            b.PowerOnline = powerOnline;
            return b;
        }

        private static FirmwareReadback MakeFirmware(byte rawMode)
        {
            FirmwareReadback f = new FirmwareReadback();
            f.Supported = true;
            f.ReturnCode = 0;
            f.Sign = "PASS";
            f.RawModeByte = rawMode;
            f.ModeName = FirmwareReadback.GetModeName(rawMode);
            return f;
        }

        public static void Main(string[] args)
        {
            Console.WriteLine("Starting VictusBattery Automated Tests (C# 5)...");

            // Test 1: At 80% with firmware Auto (0) -> Desired Inhibit, NeedsHardwareWrite = true
            try
            {
                LimiterConfig config = new LimiterConfig();
                PersistedState state = new PersistedState();
                state.DesiredMode = "Auto";
                PolicyDecision pd = ChargePolicyEngine.Evaluate(config, state, MakeBattery(80, true, true), MakeFirmware(0));
                Assert(pd.DesiredMode == ChargeMode.Inhibit && pd.NeedsHardwareWrite, "Test 1: At 80% with firmware Auto (0) -> Desired Inhibit, NeedsHardwareWrite = true");
            }
            catch (Exception ex) { Assert(false, "Test 1 exception: " + ex.Message); }

            // Test 2: At 100% with firmware Inhibit (4) -> Desired Inhibit, NeedsHardwareWrite = false
            try
            {
                LimiterConfig config = new LimiterConfig();
                PersistedState state = new PersistedState();
                state.DesiredMode = "Inhibit";
                PolicyDecision pd = ChargePolicyEngine.Evaluate(config, state, MakeBattery(100, true, true), MakeFirmware(4));
                Assert(pd.DesiredMode == ChargeMode.Inhibit && !pd.NeedsHardwareWrite, "Test 2: At 100% with firmware Inhibit (4) -> Desired Inhibit, NeedsHardwareWrite = false");
            }
            catch (Exception ex) { Assert(false, "Test 2 exception: " + ex.Message); }

            // Test 3: At 75% (StartThreshold) with firmware Inhibit (4) -> Desired Auto, NeedsHardwareWrite = true
            try
            {
                LimiterConfig config = new LimiterConfig();
                PersistedState state = new PersistedState();
                state.DesiredMode = "Inhibit";
                PolicyDecision pd = ChargePolicyEngine.Evaluate(config, state, MakeBattery(75, true, true), MakeFirmware(4));
                Assert(pd.DesiredMode == ChargeMode.Auto && pd.NeedsHardwareWrite, "Test 3: At 75% (StartThreshold) with firmware Inhibit (4) -> Desired Auto, NeedsHardwareWrite = true");
            }
            catch (Exception ex) { Assert(false, "Test 3 exception: " + ex.Message); }

            // Test 4: At 70% with firmware Auto (0) -> Desired Auto, NeedsHardwareWrite = false
            try
            {
                LimiterConfig config = new LimiterConfig();
                PersistedState state = new PersistedState();
                state.DesiredMode = "Auto";
                PolicyDecision pd = ChargePolicyEngine.Evaluate(config, state, MakeBattery(70, true, true), MakeFirmware(0));
                Assert(pd.DesiredMode == ChargeMode.Auto && !pd.NeedsHardwareWrite, "Test 4: At 70% with firmware Auto (0) -> Desired Auto, NeedsHardwareWrite = false");
            }
            catch (Exception ex) { Assert(false, "Test 4 exception: " + ex.Message); }

            // Test 5: Hysteresis rising (78% with priorState='Auto', firmware=0) -> Desired Auto, NeedsHardwareWrite = false
            try
            {
                LimiterConfig config = new LimiterConfig();
                PersistedState state = new PersistedState();
                state.DesiredMode = "Auto";
                PolicyDecision pd = ChargePolicyEngine.Evaluate(config, state, MakeBattery(78, true, true), MakeFirmware(0));
                Assert(pd.DesiredMode == ChargeMode.Auto && !pd.NeedsHardwareWrite, "Test 5: Hysteresis rising (78% with priorState='Auto', firmware=0) -> Desired Auto, NeedsHardwareWrite = false");
            }
            catch (Exception ex) { Assert(false, "Test 5 exception: " + ex.Message); }

            // Test 6: Hysteresis falling/plugged-in (78% with priorState='Inhibit', firmware=4) -> Desired Inhibit, NeedsHardwareWrite = false
            try
            {
                LimiterConfig config = new LimiterConfig();
                PersistedState state = new PersistedState();
                state.DesiredMode = "Inhibit";
                PolicyDecision pd = ChargePolicyEngine.Evaluate(config, state, MakeBattery(78, true, true), MakeFirmware(4));
                Assert(pd.DesiredMode == ChargeMode.Inhibit && !pd.NeedsHardwareWrite, "Test 6: Hysteresis falling/plugged-in (78% with priorState='Inhibit', firmware=4) -> Desired Inhibit, NeedsHardwareWrite = false");
            }
            catch (Exception ex) { Assert(false, "Test 6 exception: " + ex.Message); }

            // Test 7: Hysteresis default when priorState is null at 78% -> Desired Inhibit
            try
            {
                LimiterConfig config = new LimiterConfig();
                PolicyDecision pd = ChargePolicyEngine.Evaluate(config, null, MakeBattery(78, true, true), MakeFirmware(0));
                Assert(pd.DesiredMode == ChargeMode.Inhibit && pd.NeedsHardwareWrite, "Test 7: Hysteresis default when priorState is null at 78% -> Desired Inhibit, NeedsHardwareWrite = true");
            }
            catch (Exception ex) { Assert(false, "Test 7 exception: " + ex.Message); }

            // Test 8: Self-healing after sleep/OMEN reset at 82% when firmware dropped to Auto (0) -> NeedsHardwareWrite = true
            try
            {
                LimiterConfig config = new LimiterConfig();
                PersistedState state = new PersistedState();
                state.DesiredMode = "Inhibit";
                PolicyDecision pd = ChargePolicyEngine.Evaluate(config, state, MakeBattery(82, true, true), MakeFirmware(0));
                Assert(pd.DesiredMode == ChargeMode.Inhibit && pd.NeedsHardwareWrite, "Test 8: Self-healing after sleep/OMEN reset at 82% -> Desired Inhibit, NeedsHardwareWrite = true");
            }
            catch (Exception ex) { Assert(false, "Test 8 exception: " + ex.Message); }

            // Test 9: BypassOnceTo100 at 85% -> Desired Auto, ClearBypassFlag = false, NeedsHardwareWrite = true
            try
            {
                LimiterConfig config = new LimiterConfig();
                config.BypassOnceTo100 = true;
                PersistedState state = new PersistedState();
                PolicyDecision pd = ChargePolicyEngine.Evaluate(config, state, MakeBattery(85, true, true), MakeFirmware(4));
                Assert(pd.DesiredMode == ChargeMode.Auto && !pd.ClearBypassFlag && pd.NeedsHardwareWrite, "Test 9: BypassOnceTo100 at 85% -> Desired Auto, ClearBypassFlag = false, NeedsHardwareWrite = true");
            }
            catch (Exception ex) { Assert(false, "Test 9 exception: " + ex.Message); }

            // Test 10: BypassOnceTo100 reaches 100% -> ClearBypassFlag = true, Desired Inhibit, NeedsHardwareWrite = true
            try
            {
                LimiterConfig config = new LimiterConfig();
                config.BypassOnceTo100 = true;
                PersistedState state = new PersistedState();
                PolicyDecision pd = ChargePolicyEngine.Evaluate(config, state, MakeBattery(100, true, true), MakeFirmware(0));
                Assert(pd.DesiredMode == ChargeMode.Inhibit && pd.ClearBypassFlag && pd.NeedsHardwareWrite, "Test 10: BypassOnceTo100 reaches 100% -> ClearBypassFlag = true, Desired Inhibit, NeedsHardwareWrite = true");
            }
            catch (Exception ex) { Assert(false, "Test 10 exception: " + ex.Message); }

            // Test 11: Protection Disabled (Enabled=false) with firmware=4 -> Desired Auto, NeedsHardwareWrite = true
            try
            {
                LimiterConfig config = new LimiterConfig();
                config.Enabled = false;
                PersistedState state = new PersistedState();
                PolicyDecision pd = ChargePolicyEngine.Evaluate(config, state, MakeBattery(80, true, true), MakeFirmware(4));
                Assert(pd.DesiredMode == ChargeMode.Auto && pd.NeedsHardwareWrite, "Test 11: Protection Disabled (Enabled=false) with firmware=4 -> Desired Auto, NeedsHardwareWrite = true");
            }
            catch (Exception ex) { Assert(false, "Test 11 exception: " + ex.Message); }

            // Test 12: Shutdown mode evaluation for Inhibit, Hold, Auto, and Bypass
            try
            {
                LimiterConfig config = new LimiterConfig();
                config.Enabled = true;
                config.StopThreshold = 80;
                BatterySnapshot battery = MakeBattery(85, true, true);

                config.OffMode = "Inhibit";
                ChargeMode mode1 = ChargePolicyEngine.EvaluateShutdownMode(config, ChargeMode.Inhibit, battery);
                config.OffMode = "Hold";
                ChargeMode mode2 = ChargePolicyEngine.EvaluateShutdownMode(config, ChargeMode.Inhibit, battery);
                config.OffMode = "Auto";
                ChargeMode mode3 = ChargePolicyEngine.EvaluateShutdownMode(config, ChargeMode.Inhibit, battery);
                config.OffMode = "Inhibit";
                config.BypassOnceTo100 = true;
                ChargeMode mode4 = ChargePolicyEngine.EvaluateShutdownMode(config, ChargeMode.Inhibit, battery);

                Assert(mode1 == ChargeMode.Inhibit && mode2 == ChargeMode.Hold && mode3 == ChargeMode.Auto && mode4 == ChargeMode.Auto, "Test 12: Shutdown mode evaluation for Inhibit, Hold, Auto, Bypass");
            }
            catch (Exception ex) { Assert(false, "Test 12 exception: " + ex.Message); }

            // Test 13: LimiterConfig.ValidateOrThrow rejects invalid bounds & OffMode
            try
            {
                bool caught1 = false;
                try { LimiterConfig c = new LimiterConfig(); c.StopThreshold = 40; c.ValidateOrThrow(); } catch { caught1 = true; }

                bool caught2 = false;
                try { LimiterConfig c = new LimiterConfig(); c.StopThreshold = 80; c.StartThreshold = 79; c.ValidateOrThrow(); } catch { caught2 = true; }

                bool caught3 = false;
                try { LimiterConfig c = new LimiterConfig(); c.OffMode = "InvalidMode"; c.ValidateOrThrow(); } catch { caught3 = true; }

                bool caught4 = false;
                try { LimiterConfig c = new LimiterConfig(); c.StartThreshold = 15; c.ValidateOrThrow(); } catch { caught4 = true; }

                Assert(caught1 && caught2 && caught3 && caught4, "Test 13: LimiterConfig.ValidateOrThrow rejects invalid thresholds, narrow gap, invalid OffMode");
            }
            catch (Exception ex) { Assert(false, "Test 13 exception: " + ex.Message); }

            // Test 14: ConfigAndStateStore temp-dir round-trip
            try
            {
                string tempDir = Path.Combine(Path.GetTempPath(), "VictusPilTest_" + Guid.NewGuid().ToString("N"));
                ConfigAndStateStore store = new ConfigAndStateStore(tempDir);
                LimiterConfig c1 = new LimiterConfig();
                c1.StopThreshold = 85;
                c1.StartThreshold = 78;
                store.SaveConfig(c1);
                LimiterConfig c2 = store.LoadConfig();

                PersistedState s1 = new PersistedState();
                s1.DesiredMode = "Inhibit";
                s1.LastUpdatedUtc = DateTime.UtcNow.ToString("o");
                store.SaveState(s1);
                PersistedState s2 = store.LoadState();

                LimiterStatus st1 = new LimiterStatus();
                st1.ServiceRunning = true;
                st1.DesiredMode = "Inhibit";
                store.SaveStatus(st1);
                LimiterStatus st2 = store.LoadStatus();

                store.AppendLog("Test log entry");

                bool ok = c2 != null && c2.StopThreshold == 85 && c2.StartThreshold == 78
                    && s2 != null && s2.DesiredMode == "Inhibit"
                    && st2 != null && st2.ServiceRunning && st2.DesiredMode == "Inhibit";

                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }

                Assert(ok, "Test 14: ConfigAndStateStore temp-dir round-trip");
            }
            catch (Exception ex) { Assert(false, "Test 14 exception: " + ex.Message); }

            // Test 15: Real live Named Pipe IPC round-trip
            try
            {
                string uniquePipe = "VictusPilTestPipe_" + Guid.NewGuid().ToString("N");
                using (IpcServer server = new IpcServer(uniquePipe, delegate(IpcRequest req)
                {
                    IpcResponse r = new IpcResponse();
                    r.Ok = true;
                    r.Status = new LimiterStatus();
                    r.Status.ServiceRunning = true;
                    r.Status.DesiredMode = "Inhibit";
                    r.Status.LastActionMessage = "Echo:" + (req != null ? req.Command : "null");
                    return r;
                }, delegate(string msg) { Console.WriteLine("  [IPC-LOG] " + msg); }))
                {
                    server.Start();
                    Thread.Sleep(250);

                    IpcRequest request = new IpcRequest();
                    request.Command = "status";
                    IpcResponse resp = IpcChannel.SendRequest(request, 3000, uniquePipe);

                    if (resp == null || !resp.Ok)
                    {
                        Console.WriteLine("  [IPC-ERR] " + (resp != null ? resp.Error : "null response"));
                    }

                    bool ok = resp != null && resp.Ok && resp.Status != null
                        && resp.Status.ServiceRunning
                        && resp.Status.DesiredMode == "Inhibit"
                        && resp.Status.LastActionMessage == "Echo:status";
                    Assert(ok, "Test 15: Real Named Pipe IPC round-trip Ok == true and payload verified");
                }
            }
            catch (Exception ex) { Assert(false, "Test 15 exception: " + ex.Message); }

            Console.WriteLine(string.Format("Test summary: Passed={0}, Failed={1}", passedCount, failedCount));
            Environment.Exit(failedCount > 0 ? 1 : 0);
        }
    }
}
