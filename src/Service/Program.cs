using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.Serialization.Json;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Xml;
using Microsoft.Win32;
using VictusBattery.Core;

namespace VictusBattery.Service
{
    public static class Program
    {
        private const string BiosRegistryPath = @"HARDWARE\DESCRIPTION\System\BIOS";
        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string UiRunValueName = "VictusBatteryControl";
        private const string LegacyUiRunValueName = "VictusPilKontrol";
        private const string ServiceDisplayName = "HP Victus Battery Charge Limiter";
        private const string ServiceDescription = "Limits HP Victus battery charging via native ACPI/WMI SBIS without reducing AC performance.";

        public static int Main(string[] args)
        {
            if (args != null && args.Length > 0 && string.Equals(args[0], "--service", StringComparison.OrdinalIgnoreCase))
            {
                ServiceBase.Run(new VictusLimiterService());
                return 0;
            }

            try
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
            catch
            {
            }

            if (args == null || args.Length == 0)
            {
                PrintUsage();
                return 1;
            }

            string command = args[0].Trim().ToLowerInvariant();
            if (command == "diagnose")
            {
                return RunDiagnose();
            }
            if (command == "status")
            {
                return RunStatus();
            }
            if (command == "set")
            {
                return RunSet(args);
            }
            if (command == "bypass")
            {
                return RunBypass(args);
            }
            if (command == "install-and-verify")
            {
                return RunInstallAndVerify(args);
            }
            if (command == "uninstall")
            {
                return RunUninstall();
            }

            Console.Error.WriteLine(string.Format("Unknown command: {0}", args[0]));
            PrintUsage();
            return 1;
        }

        private static void PrintUsage()
        {
            Console.WriteLine("VictusPilService CLI:");
            Console.WriteLine("  --service");
            Console.WriteLine("  diagnose");
            Console.WriteLine("  status");
            Console.WriteLine("  set --stop <50..100> --start <20..98> [--enabled true|false] [--off-mode inhibit|hold|auto]");
            Console.WriteLine("  bypass [--enable|--cancel]");
            Console.WriteLine("  install-and-verify [--report <path>]");
            Console.WriteLine("  uninstall");
        }

        private static int RunDiagnose()
        {
            Console.WriteLine("=== Machine / BIOS Info ===");
            Console.WriteLine(GetMachineSummary());

            HpBiosWmiClient client = new HpBiosWmiClient();

            Console.WriteLine();
            Console.WriteLine("=== Battery Snapshot ===");
            try
            {
                BatterySnapshot battery = client.ReadBattery();
                PrintBattery(battery);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Battery read error: " + ex.Message);
            }

            Console.WriteLine();
            Console.WriteLine("=== HP BIOS WMI (GBCO) ===");
            try
            {
                FirmwareReadback fw = client.ReadChargeMode();
                Console.WriteLine(string.Format("Supported  : {0}", fw.Supported));
                Console.WriteLine(string.Format("ReturnCode : 0x{0:X8} ({0})", fw.ReturnCode));
                Console.WriteLine(string.Format("Sign       : {0}", fw.Sign));
                Console.WriteLine(string.Format("RawModeByte: {0} ({1})", fw.RawModeByte, fw.ModeName));
                return 0;
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine("Access denied reading HP BIOS WMI (administrator elevation required): " + ex.Message);
                return 1;
            }
            catch (ManagementException ex)
            {
                if (ex.ErrorCode == ManagementStatus.AccessDenied)
                {
                    Console.WriteLine("WMI AccessDenied: run 'diagnose' in an elevated (Administrator) shell.");
                }
                else
                {
                    Console.WriteLine(string.Format("WMI error ({0}): {1}", ex.ErrorCode, ex.Message));
                }
                return 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine("BIOS WMI read error (elevation may be required): " + ex.Message);
                return 1;
            }
        }

        private static int RunStatus()
        {
            IpcRequest req = new IpcRequest();
            req.Command = "status";
            IpcResponse resp = IpcChannel.SendRequest(req, 3000, ConfigAndStateStore.PipeName);

            if (!resp.Ok || resp.Status == null)
            {
                Console.Error.WriteLine("Servis durumu alinamadi (Service status unavailable): " + (resp.Error ?? "Unknown error"));
                return 1;
            }

            PrintStatusSummary(resp.Status);
            return 0;
        }

        private static int RunSet(string[] args)
        {
            int? stopVal = null;
            int? startVal = null;
            bool? enabledVal = null;
            string offModeVal = null;

            for (int i = 1; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.Equals(arg, "--stop", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    int parsed;
                    if (!int.TryParse(args[++i], out parsed))
                    {
                        Console.Error.WriteLine("Invalid integer for --stop.");
                        return 1;
                    }
                    stopVal = parsed;
                }
                else if (string.Equals(arg, "--start", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    int parsed;
                    if (!int.TryParse(args[++i], out parsed))
                    {
                        Console.Error.WriteLine("Invalid integer for --start.");
                        return 1;
                    }
                    startVal = parsed;
                }
                else if (string.Equals(arg, "--enabled", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    bool parsed;
                    if (!bool.TryParse(args[++i], out parsed))
                    {
                        Console.Error.WriteLine("Invalid boolean for --enabled (use true or false).");
                        return 1;
                    }
                    enabledVal = parsed;
                }
                else if (string.Equals(arg, "--off-mode", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    string rawMode = args[++i].Trim().ToLowerInvariant();
                    if (rawMode == "inhibit")
                    {
                        offModeVal = "Inhibit";
                    }
                    else if (rawMode == "hold")
                    {
                        offModeVal = "Hold";
                    }
                    else if (rawMode == "auto")
                    {
                        offModeVal = "Auto";
                    }
                    else
                    {
                        Console.Error.WriteLine("Invalid --off-mode (use inhibit, hold, or auto).");
                        return 1;
                    }
                }
                else
                {
                    Console.Error.WriteLine("Unknown or incomplete option: " + arg);
                    return 1;
                }
            }

            IpcRequest statusReq = new IpcRequest();
            statusReq.Command = "status";
            IpcResponse statusResp = IpcChannel.SendRequest(statusReq, 3000, ConfigAndStateStore.PipeName);
            if (!statusResp.Ok || statusResp.Status == null || statusResp.Status.Config == null)
            {
                Console.Error.WriteLine("Mevcut yapilandirma servisten alinamadi: " + (statusResp.Error ?? "Unknown error"));
                return 1;
            }

            LimiterConfig cfg = statusResp.Status.Config.Clone();
            if (stopVal.HasValue)
            {
                cfg.StopThreshold = stopVal.Value;
            }
            if (startVal.HasValue)
            {
                cfg.StartThreshold = startVal.Value;
            }
            if (enabledVal.HasValue)
            {
                cfg.Enabled = enabledVal.Value;
            }
            if (!string.IsNullOrEmpty(offModeVal))
            {
                cfg.OffMode = offModeVal;
            }

            try
            {
                cfg.ValidateOrThrow();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Validation error: " + ex.Message);
                return 1;
            }

            IpcRequest setReq = new IpcRequest();
            setReq.Command = "set-config";
            setReq.Config = cfg;
            IpcResponse setResp = IpcChannel.SendRequest(setReq, 5000, ConfigAndStateStore.PipeName);
            if (!setResp.Ok || setResp.Status == null)
            {
                Console.Error.WriteLine("Ayar kaydedilemedi: " + (setResp.Error ?? "Unknown error"));
                return 1;
            }

            Console.WriteLine("Ayarlar guncellendi (Configuration updated).");
            PrintStatusSummary(setResp.Status);
            return 0;
        }

        private static int RunBypass(string[] args)
        {
            bool enable = true;
            for (int i = 1; i < args.Length; i++)
            {
                string arg = args[i].Trim().ToLowerInvariant();
                if (arg == "--enable")
                {
                    enable = true;
                }
                else if (arg == "--cancel")
                {
                    enable = false;
                }
                else
                {
                    Console.Error.WriteLine("Unknown option for bypass: " + args[i]);
                    return 1;
                }
            }

            IpcRequest req = new IpcRequest();
            req.Command = "bypass";
            req.BypassEnable = enable;

            IpcResponse resp = IpcChannel.SendRequest(req, 5000, ConfigAndStateStore.PipeName);
            if (!resp.Ok || resp.Status == null)
            {
                Console.Error.WriteLine("Bypass komutu basarisiz: " + (resp.Error ?? "Unknown error"));
                return 1;
            }

            Console.WriteLine(enable
                ? "Tek seferlik %100 sarj (Bypass) etkinlestirildi."
                : "Tek seferlik %100 sarj (Bypass) iptal edildi.");
            PrintStatusSummary(resp.Status);
            return 0;
        }

        private static int RunInstallAndVerify(string[] args)
        {
            if (!IsElevated())
            {
                Console.Error.WriteLine("HATA: install-and-verify yonetici (Administrator) yetkisi gerektirir.");
                return 2;
            }

            string reportPath = null;
            for (int i = 1; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--report", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    reportPath = args[++i];
                }
            }

            HardwareVerifyReport report = new HardwareVerifyReport();
            report.MachineSummary = GetMachineSummary();

            try
            {
                // Step 1: Stop existing VictusPilLimiterSvc if present
                using (ServiceController existing = FindService(ConfigAndStateStore.ServiceName))
                {
                    if (existing != null)
                    {
                        if (existing.Status != ServiceControllerStatus.Stopped && existing.Status != ServiceControllerStatus.StopPending)
                        {
                            existing.Stop();
                        }
                        if (existing.Status != ServiceControllerStatus.Stopped)
                        {
                            existing.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
                        }
                        report.Steps.Add("Step 1: Stopped existing service " + ConfigAndStateStore.ServiceName);
                    }
                    else
                    {
                        report.Steps.Add("Step 1: No existing service to stop.");
                    }
                }

                // Step 2: Ensure InstallDir and copy binaries
                Directory.CreateDirectory(ConfigAndStateStore.InstallDir);
                string sourceDir = AppDomain.CurrentDomain.BaseDirectory;
                string[] requiredFiles = new string[] { "VictusBattery.Core.dll", "VictusBatteryService.exe" };
                string[] optionalFiles = new string[] { "VictusBatteryControl.exe" };

                for (int i = 0; i < requiredFiles.Length; i++)
                {
                    CopyBinaryIfNeeded(sourceDir, ConfigAndStateStore.InstallDir, requiredFiles[i], true, report.Steps);
                }
                for (int i = 0; i < optionalFiles.Length; i++)
                {
                    CopyBinaryIfNeeded(sourceDir, ConfigAndStateStore.InstallDir, optionalFiles[i], false, report.Steps);
                }

                // Step 3: Ensure DataDir and default config.json if missing
                Directory.CreateDirectory(ConfigAndStateStore.DataDir);
                ConfigAndStateStore store = new ConfigAndStateStore(ConfigAndStateStore.DataDir);
                string configPath = Path.Combine(ConfigAndStateStore.DataDir, "config.json");
                if (!File.Exists(configPath))
                {
                    LimiterConfig defCfg = new LimiterConfig();
                    store.SaveConfig(defCfg);
                    report.Steps.Add("Step 3: Created default config.json (80/75, Enabled=true, OffMode=Inhibit).");
                }
                else
                {
                    report.Steps.Add("Step 3: Preserved existing config.json.");
                }

                // Step 4: Live WMI Hardware Verification
                HpBiosWmiClient wmi = new HpBiosWmiClient();
                BatterySnapshot initialBattery = wmi.ReadBattery();
                FirmwareReadback initialFw = wmi.ReadChargeMode();
                report.InitialGbco = initialFw.RawModeByte;
                report.Steps.Add(string.Format(
                    "Step 4a: Initial Battery={0}%, PowerOnline={1}, InitialGbco={2} ({3}), rc=0x{4:X}",
                    initialBattery.Percentage,
                    initialBattery.PowerOnline,
                    initialFw.RawModeByte,
                    initialFw.ModeName,
                    initialFw.ReturnCode));

                // Inhibit (0x0500)
                uint inhibitRc = wmi.SetChargeMode(ChargeMode.Inhibit);
                Thread.Sleep(500);
                FirmwareReadback inhibitFw = wmi.ReadChargeMode();
                BatterySnapshot inhibitBatt = wmi.ReadBattery();
                report.InhibitReadbackGbco = inhibitFw.RawModeByte;
                report.InhibitKeptAcOnline = inhibitBatt.PowerOnline;
                report.InhibitNotDischarging = !inhibitBatt.Discharging;
                report.Steps.Add(string.Format(
                    "Step 4b: Set Inhibit -> rc={0}, GBCO={1}, PowerOnline={2}, Discharging={3}",
                    inhibitRc,
                    inhibitFw.RawModeByte,
                    inhibitBatt.PowerOnline,
                    inhibitBatt.Discharging));

                // Hold (0x0300)
                uint holdRc = wmi.SetChargeMode(ChargeMode.Hold);
                Thread.Sleep(500);
                FirmwareReadback holdFw = wmi.ReadChargeMode();
                report.HoldReadbackGbco = holdFw.RawModeByte;
                report.Steps.Add(string.Format(
                    "Step 4c: Set Hold -> rc={0}, GBCO={1}",
                    holdRc,
                    holdFw.RawModeByte));

                // Auto (0x0000)
                uint autoRc = wmi.SetChargeMode(ChargeMode.Auto);
                Thread.Sleep(500);
                FirmwareReadback autoFw = wmi.ReadChargeMode();
                report.AutoReadbackGbco = autoFw.RawModeByte;
                report.Steps.Add(string.Format(
                    "Step 4d: Set Auto -> rc={0}, GBCO={1}",
                    autoRc,
                    autoFw.RawModeByte));

                bool wmiVerifyOk =
                    inhibitRc == 0u &&
                    report.InhibitReadbackGbco == 4 &&
                    report.InhibitKeptAcOnline &&
                    report.InhibitNotDischarging &&
                    holdRc == 0u &&
                    report.HoldReadbackGbco == 3 &&
                    autoRc == 0u &&
                    (report.AutoReadbackGbco == 0 || report.AutoReadbackGbco == 1 || report.AutoReadbackGbco == 2);

                // Step 5: Install or update Windows Service via sc.exe
                string installedExe = Path.Combine(ConfigAndStateStore.InstallDir, "VictusBatteryService.exe");
                string binPathArg = string.Format("\"\\\"{0}\\\" --service\"", installedExe);

                bool exists;
                using (ServiceController scCheck = FindService(ConfigAndStateStore.ServiceName))
                {
                    exists = (scCheck != null);
                }

                if (!exists)
                {
                    RunScOrThrow(string.Format(
                        "create {0} binPath= {1} start= auto DisplayName= \"{2}\"",
                        ConfigAndStateStore.ServiceName,
                        binPathArg,
                        ServiceDisplayName));
                    report.Steps.Add("Step 5a: Created Windows service " + ConfigAndStateStore.ServiceName);
                }
                else
                {
                    RunScOrThrow(string.Format(
                        "config {0} binPath= {1} start= auto DisplayName= \"{2}\"",
                        ConfigAndStateStore.ServiceName,
                        binPathArg,
                        ServiceDisplayName));
                    report.Steps.Add("Step 5a: Updated Windows service " + ConfigAndStateStore.ServiceName);
                }

                RunScOrThrow(string.Format("description {0} \"{1}\"", ConfigAndStateStore.ServiceName, ServiceDescription));
                RunScOrThrow(string.Format("failure {0} reset= 86400 actions= restart/5000/restart/5000/restart/5000", ConfigAndStateStore.ServiceName));

                using (ServiceController svc = FindService(ConfigAndStateStore.ServiceName))
                {
                    if (svc != null)
                    {
                        if (svc.Status != ServiceControllerStatus.Running)
                        {
                            svc.Start();
                        }
                        svc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(15));
                        report.ServiceInstalledAndRunning = (svc.Status == ServiceControllerStatus.Running);
                    }
                }
                report.Steps.Add("Step 5b: Service started, Running=" + report.ServiceInstalledAndRunning);

                // Step 6: Poll IPC up to 10 times (500ms apart)
                IpcResponse finalResp = null;
                for (int attempt = 1; attempt <= 10; attempt++)
                {
                    IpcRequest req = new IpcRequest();
                    req.Command = "status";
                    IpcResponse resp = IpcChannel.SendRequest(req, 3000, ConfigAndStateStore.PipeName);
                    if (resp != null && resp.Ok && resp.Status != null)
                    {
                        finalResp = resp;
                        report.IpcRoundTripSucceeded = true;
                        break;
                    }
                    Thread.Sleep(500);
                }

                bool finalPolicyOk = false;
                if (report.IpcRoundTripSucceeded && finalResp.Status != null)
                {
                    if (finalResp.Status.Firmware != null)
                    {
                        report.FinalServiceGbco = finalResp.Status.Firmware.RawModeByte;
                    }

                    bool highBattery = (finalResp.Status.Battery != null && finalResp.Status.Battery.Percentage >= 80);
                    if (highBattery)
                    {
                        finalPolicyOk = (report.FinalServiceGbco == 4);
                    }
                    else
                    {
                        finalPolicyOk = true;
                    }

                    report.Steps.Add(string.Format(
                        "Step 6: IPC OK. Battery={0}%, FinalServiceGbco={1}, PolicyOk={2}",
                        finalResp.Status.Battery != null ? finalResp.Status.Battery.Percentage : -1,
                        report.FinalServiceGbco,
                        finalPolicyOk));
                }
                else
                {
                    report.Steps.Add("Step 6: IPC round-trip failed after 10 attempts.");
                }

                report.AllChecksPassed = wmiVerifyOk && report.ServiceInstalledAndRunning && report.IpcRoundTripSucceeded && finalPolicyOk;
                if (!report.AllChecksPassed && string.IsNullOrEmpty(report.ErrorDetail))
                {
                    report.ErrorDetail = string.Format(
                        "Checks summary: wmiVerifyOk={0}, serviceRunning={1}, ipcOk={2}, finalPolicyOk={3}",
                        wmiVerifyOk,
                        report.ServiceInstalledAndRunning,
                        report.IpcRoundTripSucceeded,
                        finalPolicyOk);
                }
            }
            catch (Exception ex)
            {
                report.AllChecksPassed = false;
                report.ErrorDetail = ex.ToString();
                report.Steps.Add("Exception: " + ex.Message);
            }

            if (!string.IsNullOrEmpty(reportPath))
            {
                try
                {
                    string parent = Path.GetDirectoryName(Path.GetFullPath(reportPath));
                    if (!string.IsNullOrEmpty(parent))
                    {
                        Directory.CreateDirectory(parent);
                    }
                    File.WriteAllText(reportPath, ToPrettyJson(report), new UTF8Encoding(false));
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("Failed to write report file: " + ex.Message);
                }
            }

            Console.WriteLine("=== Hardware Verify Report ===");
            for (int i = 0; i < report.Steps.Count; i++)
            {
                Console.WriteLine("  " + report.Steps[i]);
            }
            Console.WriteLine("AllChecksPassed: " + report.AllChecksPassed);
            if (!string.IsNullOrEmpty(report.ErrorDetail))
            {
                Console.WriteLine("ErrorDetail: " + report.ErrorDetail);
            }

            return report.AllChecksPassed ? 0 : 1;
        }

        private static int RunUninstall()
        {
            if (!IsElevated())
            {
                Console.Error.WriteLine("HATA: uninstall yonetici (Administrator) yetkisi gerektirir.");
                return 2;
            }

            // 1. Stop service if running
            try
            {
                using (ServiceController svc = FindService(ConfigAndStateStore.ServiceName))
                {
                    if (svc != null)
                    {
                        if (svc.Status != ServiceControllerStatus.Stopped && svc.Status != ServiceControllerStatus.StopPending)
                        {
                            svc.Stop();
                        }
                        if (svc.Status != ServiceControllerStatus.Stopped)
                        {
                            svc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Servis durdurulurken uyari: " + ex.Message);
            }

            // 2. Always restore firmware to Auto charging mode
            try
            {
                HpBiosWmiClient wmi = new HpBiosWmiClient();
                uint rc = wmi.SetChargeMode(ChargeMode.Auto);
                Console.WriteLine(string.Format("Firmware sarj modu Auto (normal) olarak geri yuklendi (rc={0}).", rc));
            }
            catch (Exception ex)
            {
                Console.WriteLine("Firmware Auto moduna dondurulurken uyari: " + ex.Message);
            }

            // 3. Delete service via sc.exe
            try
            {
                using (ServiceController svc = FindService(ConfigAndStateStore.ServiceName))
                {
                    if (svc != null)
                    {
                        RunScOrThrow("delete " + ConfigAndStateStore.ServiceName);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Servis silinirken uyari: " + ex.Message);
            }

            // 4. Remove HKCU Run entry if present
            try
            {
                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                {
                    if (runKey != null)
                    {
                        if (runKey.GetValue(UiRunValueName) != null)
                        {
                            runKey.DeleteValue(UiRunValueName, false);
                        }
                        if (runKey.GetValue(LegacyUiRunValueName) != null)
                        {
                            runKey.DeleteValue(LegacyUiRunValueName, false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Baslangic kaydi silinirken uyari: " + ex.Message);
            }

            Console.WriteLine("VictusPilLimiter basariyla kaldirildi ve pil sarj kontrolu varsayilan Auto moduna donduruldu.");
            return 0;
        }

        private static void CopyBinaryIfNeeded(string sourceDir, string destDir, string fileName, bool required, List<string> steps)
        {
            string srcPath = Path.GetFullPath(Path.Combine(sourceDir, fileName));
            string dstPath = Path.GetFullPath(Path.Combine(destDir, fileName));

            if (!File.Exists(srcPath))
            {
                if (required)
                {
                    throw new FileNotFoundException("Required binary not found: " + srcPath, srcPath);
                }
                steps.Add("Step 2: Skipped optional binary (not found): " + fileName);
                return;
            }

            if (string.Equals(srcPath, dstPath, StringComparison.OrdinalIgnoreCase))
            {
                steps.Add("Step 2: Already in InstallDir (skipped copy): " + fileName);
                return;
            }

            File.Copy(srcPath, dstPath, true);
            steps.Add("Step 2: Copied " + fileName + " -> " + dstPath);
        }

        private static void RunScOrThrow(string arguments)
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = "sc.exe";
            psi.Arguments = arguments;
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.CreateNoWindow = true;

            using (Process proc = Process.Start(psi))
            {
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit(15000);

                if (proc.ExitCode != 0)
                {
                    throw new InvalidOperationException(string.Format(
                        "sc.exe {0} failed with exit code {1}: {2} {3}",
                        arguments,
                        proc.ExitCode,
                        stdout.Trim(),
                        stderr.Trim()));
                }
            }
        }

        private static ServiceController FindService(string serviceName)
        {
            ServiceController[] services = ServiceController.GetServices();
            ServiceController found = null;
            for (int i = 0; i < services.Length; i++)
            {
                if (found == null && string.Equals(services[i].ServiceName, serviceName, StringComparison.OrdinalIgnoreCase))
                {
                    found = services[i];
                }
                else
                {
                    services[i].Dispose();
                }
            }
            return found;
        }

        private static bool IsElevated()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    if (identity == null)
                    {
                        return false;
                    }
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        private static string GetMachineSummary()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(BiosRegistryPath, false))
                {
                    if (key == null)
                    {
                        return "Unknown machine (BIOS registry key missing)";
                    }
                    string mfg = Convert.ToString(key.GetValue("SystemManufacturer") ?? string.Empty).Trim();
                    string product = Convert.ToString(key.GetValue("SystemProductName") ?? string.Empty).Trim();
                    string biosVer = Convert.ToString(key.GetValue("BIOSVersion") ?? string.Empty).Trim();
                    string biosDate = Convert.ToString(key.GetValue("BIOSReleaseDate") ?? string.Empty).Trim();
                    return string.Format("{0} | {1} | BIOS {2} ({3})", mfg, product, biosVer, biosDate);
                }
            }
            catch (Exception ex)
            {
                return "Unable to read BIOS info: " + ex.Message;
            }
        }

        private static void PrintBattery(BatterySnapshot b)
        {
            if (b == null)
            {
                Console.WriteLine("Battery: null");
                return;
            }
            Console.WriteLine(string.Format("BatteryPresent   : {0}", b.BatteryPresent));
            Console.WriteLine(string.Format("Percentage       : {0}%", b.Percentage));
            Console.WriteLine(string.Format("PowerOnline (AC) : {0}", b.PowerOnline));
            Console.WriteLine(string.Format("Charging         : {0} ({1} mW)", b.Charging, b.ChargeRateMw));
            Console.WriteLine(string.Format("Discharging      : {0} ({1} mW)", b.Discharging, b.DischargeRateMw));
            Console.WriteLine(string.Format("Capacity (mWh)   : {0} / {1} (Design: {2})", b.RemainingCapacityMwh, b.FullChargedCapacityMwh, b.DesignedCapacityMwh));
            Console.WriteLine(string.Format("Voltage / Cycles : {0} mV / {1}", b.VoltageMv, b.CycleCount));
        }

        private static void PrintStatusSummary(LimiterStatus status)
        {
            Console.WriteLine("=== HP Victus Pil Limiter Durumu (Status) ===");
            Console.WriteLine(string.Format("Servis Calisiyor (ServiceRunning): {0}", status.ServiceRunning));
            if (status.Battery != null)
            {
                Console.WriteLine(string.Format(
                    "Pil (Battery)    : %{0} | AC Online: {1} | Charging: {2} | Discharging: {3}",
                    status.Battery.Percentage,
                    status.Battery.PowerOnline,
                    status.Battery.Charging,
                    status.Battery.Discharging));
                Console.WriteLine(string.Format(
                    "Guc / Kapasite   : +{0} mW / -{1} mW | {2}/{3} mWh | {4} mV | Dongu: {5}",
                    status.Battery.ChargeRateMw,
                    status.Battery.DischargeRateMw,
                    status.Battery.RemainingCapacityMwh,
                    status.Battery.FullChargedCapacityMwh,
                    status.Battery.VoltageMv,
                    status.Battery.CycleCount));
            }
            if (status.Firmware != null)
            {
                Console.WriteLine(string.Format(
                    "Firmware (GBCO)  : Byte={0} ({1}) | Supported={2} | rc=0x{3:X} | Sign={4}",
                    status.Firmware.RawModeByte,
                    status.Firmware.ModeName,
                    status.Firmware.Supported,
                    status.Firmware.ReturnCode,
                    status.Firmware.Sign));
            }
            if (status.Config != null)
            {
                Console.WriteLine(string.Format(
                    "Esikler (Config) : Enabled={0} | Stop={1}% | Start={2}% | OffMode={3} | BypassOnceTo100={4}",
                    status.Config.Enabled,
                    status.Config.StopThreshold,
                    status.Config.StartThreshold,
                    status.Config.OffMode,
                    status.Config.BypassOnceTo100));
            }
            Console.WriteLine(string.Format("Hedef Mod        : {0}", status.DesiredMode));
            Console.WriteLine(string.Format("Son Islem        : {0}", status.LastActionMessage));
            Console.WriteLine(string.Format("Guncelleme       : {0}", status.UpdatedAtLocal));
        }

        private static string ToPrettyJson<T>(T obj)
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream ms = new MemoryStream())
            {
                using (XmlDictionaryWriter writer = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, true, true, "  "))
                {
                    serializer.WriteObject(writer, obj);
                    writer.Flush();
                }
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }
    }
}
