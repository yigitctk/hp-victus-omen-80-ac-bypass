using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace VictusBattery.Core
{
    public enum ChargeMode
    {
        Auto = 0,
        Hold = 3,
        Inhibit = 4
    }

    [DataContract]
    public sealed class LimiterConfig
    {
        public LimiterConfig()
        {
            Enabled = true;
            StopThreshold = 80;
            StartThreshold = 75;
            OffMode = "Inhibit";
            BypassOnceTo100 = false;
        }

        [DataMember]
        public bool Enabled { get; set; }

        [DataMember]
        public int StopThreshold { get; set; }

        [DataMember]
        public int StartThreshold { get; set; }

        [DataMember]
        public string OffMode { get; set; }

        [DataMember]
        public bool BypassOnceTo100 { get; set; }

        public void ValidateOrThrow()
        {
            if (StopThreshold < 50 || StopThreshold > 100)
            {
                throw new ArgumentOutOfRangeException("StopThreshold", "StopThreshold must be between 50 and 100.");
            }
            if (StartThreshold < 20 || StartThreshold > 98)
            {
                throw new ArgumentOutOfRangeException("StartThreshold", "StartThreshold must be between 20 and 98.");
            }
            if (StopThreshold - StartThreshold < 2)
            {
                throw new ArgumentException("StopThreshold must be at least 2 higher than StartThreshold.");
            }
            if (string.IsNullOrEmpty(OffMode))
            {
                OffMode = "Inhibit";
            }
            if (OffMode != "Inhibit" && OffMode != "Hold" && OffMode != "Auto")
            {
                throw new ArgumentException("OffMode must be Inhibit, Hold, or Auto.");
            }
        }

        public LimiterConfig Clone()
        {
            LimiterConfig copy = new LimiterConfig();
            copy.Enabled = Enabled;
            copy.StopThreshold = StopThreshold;
            copy.StartThreshold = StartThreshold;
            copy.OffMode = OffMode;
            copy.BypassOnceTo100 = BypassOnceTo100;
            return copy;
        }
    }

    [DataContract]
    public sealed class PersistedState
    {
        public PersistedState()
        {
            DesiredMode = "Inhibit";
            LastUpdatedUtc = string.Empty;
        }

        [DataMember]
        public string DesiredMode { get; set; }

        [DataMember]
        public string LastUpdatedUtc { get; set; }
    }

    [DataContract]
    public sealed class BatterySnapshot
    {
        [DataMember]
        public bool BatteryPresent { get; set; }

        [DataMember]
        public int Percentage { get; set; }

        [DataMember]
        public bool PowerOnline { get; set; }

        [DataMember]
        public bool Charging { get; set; }

        [DataMember]
        public bool Discharging { get; set; }

        [DataMember]
        public int ChargeRateMw { get; set; }

        [DataMember]
        public int DischargeRateMw { get; set; }

        [DataMember]
        public int RemainingCapacityMwh { get; set; }

        [DataMember]
        public int FullChargedCapacityMwh { get; set; }

        [DataMember]
        public int DesignedCapacityMwh { get; set; }

        [DataMember]
        public int VoltageMv { get; set; }

        [DataMember]
        public int CycleCount { get; set; }
    }

    [DataContract]
    public sealed class FirmwareReadback
    {
        [DataMember]
        public bool Supported { get; set; }

        [DataMember]
        public uint ReturnCode { get; set; }

        [DataMember]
        public string Sign { get; set; }

        [DataMember]
        public byte RawModeByte { get; set; }

        [DataMember]
        public string ModeName { get; set; }

        public static string GetModeName(byte raw)
        {
            if (raw == 0 || raw == 1 || raw == 2)
            {
                return "Auto";
            }
            if (raw == 3)
            {
                return "Hold (SBTC)";
            }
            if (raw == 4)
            {
                return "Inhibit (SBIS)";
            }
            return string.Format("Unknown ({0})", raw);
        }
    }

    [DataContract]
    public sealed class LimiterStatus
    {
        [DataMember]
        public bool ServiceRunning { get; set; }

        [DataMember]
        public LimiterConfig Config { get; set; }

        [DataMember]
        public BatterySnapshot Battery { get; set; }

        [DataMember]
        public FirmwareReadback Firmware { get; set; }

        [DataMember]
        public string DesiredMode { get; set; }

        [DataMember]
        public string LastActionMessage { get; set; }

        [DataMember]
        public string UpdatedAtLocal { get; set; }
    }

    [DataContract]
    public sealed class IpcRequest
    {
        [DataMember]
        public string Command { get; set; }

        [DataMember]
        public LimiterConfig Config { get; set; }

        [DataMember]
        public bool BypassEnable { get; set; }
    }

    [DataContract]
    public sealed class IpcResponse
    {
        [DataMember]
        public bool Ok { get; set; }

        [DataMember]
        public string Error { get; set; }

        [DataMember]
        public LimiterStatus Status { get; set; }
    }

    [DataContract]
    public sealed class HardwareVerifyReport
    {
        public HardwareVerifyReport()
        {
            Steps = new List<string>();
        }

        [DataMember]
        public bool AllChecksPassed { get; set; }

        [DataMember]
        public string MachineSummary { get; set; }

        [DataMember]
        public byte InitialGbco { get; set; }

        [DataMember]
        public byte InhibitReadbackGbco { get; set; }

        [DataMember]
        public bool InhibitKeptAcOnline { get; set; }

        [DataMember]
        public bool InhibitNotDischarging { get; set; }

        [DataMember]
        public byte HoldReadbackGbco { get; set; }

        [DataMember]
        public byte AutoReadbackGbco { get; set; }

        [DataMember]
        public bool ServiceInstalledAndRunning { get; set; }

        [DataMember]
        public bool IpcRoundTripSucceeded { get; set; }

        [DataMember]
        public byte FinalServiceGbco { get; set; }

        [DataMember]
        public List<string> Steps { get; set; }

        [DataMember]
        public string ErrorDetail { get; set; }
    }
}
