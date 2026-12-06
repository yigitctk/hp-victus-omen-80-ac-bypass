using System;
using System.Management;
using System.Text;

namespace VictusBattery.Core
{
    public interface IBatteryHardware
    {
        BatterySnapshot ReadBattery();
        FirmwareReadback ReadChargeMode();
        uint SetChargeMode(ChargeMode mode);
    }

    public sealed class HpBiosWmiClient : IBatteryHardware
    {
        private const string WmiRootNamespace = @"root\wmi";
        private const string CimRootNamespace = @"root\cimv2";
        private const string BiosClassName = "hpqBIntM";
        private const string BiosMethodName = "hpqBIOSInt4";
        private const string BiosInputClassName = "hpqBDataIn";
        private const uint CommandRead = 1u;
        private const uint CommandWrite = 2u;
        private const uint CommandTypeChargeMode = 0x2Bu;
        private const uint RequiredPayloadSize = 4u;

        private static readonly byte[] SecuSign = new byte[4] { 0x53, 0x45, 0x43, 0x55 };

        public FirmwareReadback ReadChargeMode()
        {
            byte[] emptyPayload = new byte[4] { 0x00, 0x00, 0x00, 0x00 };
            uint rc;
            string sign;
            byte[] outBytes;

            InvokeBiosInt4(CommandRead, CommandTypeChargeMode, emptyPayload, out rc, out sign, out outBytes);

            byte rawByte = 0;
            if (outBytes != null && outBytes.Length > 0)
            {
                rawByte = outBytes[0];
            }

            FirmwareReadback result = new FirmwareReadback();
            result.ReturnCode = rc;
            result.Sign = sign;
            result.RawModeByte = rawByte;
            result.Supported = (rc == 0u && string.Equals(sign, "PASS", StringComparison.Ordinal));
            result.ModeName = FirmwareReadback.GetModeName(rawByte);
            return result;
        }

        public uint SetChargeMode(ChargeMode mode)
        {
            byte[] payload;
            if (mode == ChargeMode.Auto)
            {
                payload = new byte[4] { 0x00, 0x00, 0x00, 0x00 };
            }
            else if (mode == ChargeMode.Hold)
            {
                payload = new byte[4] { 0x00, 0x03, 0x00, 0x00 };
            }
            else if (mode == ChargeMode.Inhibit)
            {
                payload = new byte[4] { 0x00, 0x05, 0x00, 0x00 };
            }
            else
            {
                throw new ArgumentOutOfRangeException("mode", "Unsupported ChargeMode.");
            }

            uint rc;
            string sign;
            byte[] outBytes;
            InvokeBiosInt4(CommandWrite, CommandTypeChargeMode, payload, out rc, out sign, out outBytes);

            if (rc != 0u)
            {
                return rc;
            }
            if (!string.Equals(sign, "PASS", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(string.Format("HP BIOS WMI Sign was '{0}' instead of 'PASS'.", sign));
            }
            return rc;
        }

        public BatterySnapshot ReadBattery()
        {
            BatterySnapshot snapshot = new BatterySnapshot();
            bool wmiBatteryStatusFound = false;

            try
            {
                ManagementScope wmiScope = new ManagementScope(WmiRootNamespace);
                wmiScope.Connect();

                try
                {
                    using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(wmiScope, new ObjectQuery("SELECT * FROM BatteryStatus")))
                    using (ManagementObjectCollection results = searcher.Get())
                    {
                        ManagementObject selected = null;
                        foreach (ManagementObject obj in results)
                        {
                            if (selected == null)
                            {
                                selected = obj;
                            }
                            else
                            {
                                bool isActive = ReadBool(obj, "Active");
                                if (isActive)
                                {
                                    selected.Dispose();
                                    selected = obj;
                                }
                                else
                                {
                                    obj.Dispose();
                                }
                            }
                        }

                        if (selected != null)
                        {
                            using (selected)
                            {
                                wmiBatteryStatusFound = true;
                                snapshot.PowerOnline = ReadBool(selected, "PowerOnline");
                                snapshot.Charging = ReadBool(selected, "Charging");
                                snapshot.Discharging = ReadBool(selected, "Discharging");
                                snapshot.ChargeRateMw = SafeWmiInt(selected["ChargeRate"]);
                                snapshot.DischargeRateMw = SafeWmiInt(selected["DischargeRate"]);
                                snapshot.RemainingCapacityMwh = SafeWmiInt(selected["RemainingCapacity"]);
                                snapshot.VoltageMv = SafeWmiInt(selected["Voltage"]);
                            }
                        }
                    }
                }
                catch
                {
                    // BatteryStatus may be unavailable on systems without a battery
                }

                try
                {
                    using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(wmiScope, new ObjectQuery("SELECT * FROM BatteryFullChargedCapacity")))
                    using (ManagementObjectCollection results = searcher.Get())
                    {
                        foreach (ManagementObject obj in results)
                        {
                            using (obj)
                            {
                                snapshot.FullChargedCapacityMwh = SafeWmiInt(obj["FullChargedCapacity"]);
                                break;
                            }
                        }
                    }
                }
                catch
                {
                    // Optional WMI class
                }

                try
                {
                    using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(wmiScope, new ObjectQuery("SELECT * FROM BatteryStaticData")))
                    using (ManagementObjectCollection results = searcher.Get())
                    {
                        foreach (ManagementObject obj in results)
                        {
                            using (obj)
                            {
                                snapshot.DesignedCapacityMwh = SafeWmiInt(obj["DesignedCapacity"]);
                                break;
                            }
                        }
                    }
                }
                catch
                {
                    // Optional WMI class
                }

                try
                {
                    using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(wmiScope, new ObjectQuery("SELECT * FROM BatteryCycleCount")))
                    using (ManagementObjectCollection results = searcher.Get())
                    {
                        foreach (ManagementObject obj in results)
                        {
                            using (obj)
                            {
                                snapshot.CycleCount = SafeWmiInt(obj["CycleCount"]);
                                break;
                            }
                        }
                    }
                }
                catch
                {
                    // Optional WMI class
                }
            }
            catch
            {
                // root\wmi may fail if inaccessible; fallback to Win32_Battery below
            }

            bool cimBatteryFound = false;
            int win32Percentage = -1;

            try
            {
                ManagementScope cimScope = new ManagementScope(CimRootNamespace);
                cimScope.Connect();
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(cimScope, new ObjectQuery("SELECT * FROM Win32_Battery")))
                using (ManagementObjectCollection results = searcher.Get())
                {
                    foreach (ManagementObject obj in results)
                    {
                        using (obj)
                        {
                            cimBatteryFound = true;
                            object pctObj = obj["EstimatedChargeRemaining"];
                            if (pctObj != null)
                            {
                                int pct = Convert.ToInt32(pctObj);
                                if (pct >= 0 && pct <= 100)
                                {
                                    win32Percentage = pct;
                                }
                            }
                            break;
                        }
                    }
                }
            }
            catch
            {
                // Win32_Battery fallback unavailable
            }

            snapshot.BatteryPresent = wmiBatteryStatusFound || cimBatteryFound;

            if (win32Percentage >= 0 && win32Percentage <= 100)
            {
                snapshot.Percentage = win32Percentage;
            }
            else if (snapshot.FullChargedCapacityMwh > 0 && snapshot.RemainingCapacityMwh >= 0)
            {
                long computed = ((long)snapshot.RemainingCapacityMwh * 100L) / (long)snapshot.FullChargedCapacityMwh;
                snapshot.Percentage = (int)Math.Max(0L, Math.Min(100L, computed));
            }
            else
            {
                snapshot.Percentage = 0;
            }

            return snapshot;
        }

        private static void InvokeBiosInt4(
            uint command,
            uint commandType,
            byte[] payload,
            out uint returnCode,
            out string sign,
            out byte[] outBytes)
        {
            if (payload == null || payload.Length != 4)
            {
                throw new ArgumentException("hpqBData payload must always be exactly 4 bytes.");
            }

            ManagementScope scope = new ManagementScope(WmiRootNamespace);
            scope.Connect();

            ManagementObject biosInstance = null;
            using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT * FROM " + BiosClassName)))
            using (ManagementObjectCollection collection = searcher.Get())
            {
                foreach (ManagementObject obj in collection)
                {
                    biosInstance = obj;
                    break;
                }
            }

            if (biosInstance == null)
            {
                throw new InvalidOperationException("HP BIOS WMI class hpqBIntM was not found on this machine.");
            }

            using (biosInstance)
            using (ManagementClass inputClass = new ManagementClass(scope, new ManagementPath(BiosInputClassName), null))
            using (ManagementObject inData = inputClass.CreateInstance())
            {
                inData["Sign"] = new byte[4] { SecuSign[0], SecuSign[1], SecuSign[2], SecuSign[3] };
                inData["Command"] = command;
                inData["CommandType"] = commandType;
                inData["Size"] = RequiredPayloadSize;
                inData["hpqBData"] = payload;

                using (ManagementBaseObject inParams = biosInstance.GetMethodParameters(BiosMethodName))
                {
                    inParams["InData"] = inData;
                    using (ManagementBaseObject outParams = biosInstance.InvokeMethod(BiosMethodName, inParams, null))
                    {
                        if (outParams == null)
                        {
                            throw new InvalidOperationException("hpqBIOSInt4 returned null OutParams.");
                        }

                        ManagementBaseObject outData = outParams["OutData"] as ManagementBaseObject;
                        if (outData == null)
                        {
                            throw new InvalidOperationException("hpqBIOSInt4 returned null OutData.");
                        }

                        using (outData)
                        {
                            returnCode = outData["rwReturnCode"] != null ? Convert.ToUInt32(outData["rwReturnCode"]) : 0xFFFFFFFFu;
                            sign = ReadSignString(outData["Sign"]);
                            outBytes = ReadByteArray(outData["Data"]);
                        }
                    }
                }
            }
        }

        private static string ReadSignString(object signObj)
        {
            if (signObj == null)
            {
                return string.Empty;
            }
            byte[] bytes = signObj as byte[];
            if (bytes != null)
            {
                return Encoding.ASCII.GetString(bytes).TrimEnd('\0', ' ');
            }
            Array arr = signObj as Array;
            if (arr != null)
            {
                byte[] buf = new byte[arr.Length];
                for (int i = 0; i < arr.Length; i++)
                {
                    buf[i] = Convert.ToByte(arr.GetValue(i));
                }
                return Encoding.ASCII.GetString(buf).TrimEnd('\0', ' ');
            }
            return signObj.ToString().TrimEnd('\0', ' ');
        }

        private static byte[] ReadByteArray(object dataObj)
        {
            if (dataObj == null)
            {
                return new byte[0];
            }
            byte[] bytes = dataObj as byte[];
            if (bytes != null)
            {
                return bytes;
            }
            Array arr = dataObj as Array;
            if (arr != null)
            {
                byte[] buf = new byte[arr.Length];
                for (int i = 0; i < arr.Length; i++)
                {
                    buf[i] = Convert.ToByte(arr.GetValue(i));
                }
                return buf;
            }
            return new byte[0];
        }

        private static bool ReadBool(ManagementBaseObject obj, string propertyName)
        {
            try
            {
                object val = obj[propertyName];
                if (val == null)
                {
                    return false;
                }
                return Convert.ToBoolean(val);
            }
            catch
            {
                return false;
            }
        }

        private static int SafeWmiInt(object rawValue)
        {
            if (rawValue == null)
            {
                return 0;
            }
            try
            {
                ulong unsignedVal = Convert.ToUInt64(rawValue);
                if (unsignedVal == 0xFFFFFFFFUL || unsignedVal > (ulong)int.MaxValue)
                {
                    return 0;
                }
                return Math.Max(0, Convert.ToInt32(unsignedVal));
            }
            catch
            {
                return 0;
            }
        }
    }
}
