using System;

namespace VictusBattery.Core
{
    public sealed class PolicyDecision
    {
        public ChargeMode DesiredMode { get; set; }
        public bool NeedsHardwareWrite { get; set; }
        public bool ClearBypassFlag { get; set; }
        public string Reason { get; set; }
    }

    public static class ChargePolicyEngine
    {
        public static PolicyDecision Evaluate(
            LimiterConfig config,
            PersistedState priorState,
            BatterySnapshot battery,
            FirmwareReadback firmware)
        {
            LimiterConfig cfg = config != null ? config : new LimiterConfig();
            PolicyDecision decision = new PolicyDecision();

            if (battery == null || !battery.BatteryPresent)
            {
                decision.DesiredMode = ChargeMode.Auto;
                decision.NeedsHardwareWrite = false;
                decision.ClearBypassFlag = false;
                decision.Reason = "Battery not present; defaulting to Auto without hardware write.";
                return decision;
            }

            if (!cfg.Enabled)
            {
                decision.DesiredMode = ChargeMode.Auto;
                decision.NeedsHardwareWrite = (firmware != null && (firmware.RawModeByte == 3 || firmware.RawModeByte == 4));
                decision.ClearBypassFlag = false;
                decision.Reason = "Limiter disabled; ensuring Auto charging mode.";
                return decision;
            }

            if (cfg.BypassOnceTo100)
            {
                if (battery.Percentage >= 100)
                {
                    decision.ClearBypassFlag = true;
                    decision.DesiredMode = ChargeMode.Inhibit;
                    decision.NeedsHardwareWrite = (firmware == null || firmware.RawModeByte != 4);
                    decision.Reason = "Bypass reached 100%; clearing bypass flag and restoring Inhibit.";
                    return decision;
                }

                decision.ClearBypassFlag = false;
                decision.DesiredMode = ChargeMode.Auto;
                decision.NeedsHardwareWrite = (firmware != null && (firmware.RawModeByte == 3 || firmware.RawModeByte == 4));
                decision.Reason = string.Format("One-time bypass to 100% active (current {0}%); allowing Auto charge.", battery.Percentage);
                return decision;
            }

            if (battery.Percentage >= cfg.StopThreshold)
            {
                decision.DesiredMode = ChargeMode.Inhibit;
                decision.Reason = string.Format("Battery {0}% >= stop threshold {1}%; enforcing Inhibit.", battery.Percentage, cfg.StopThreshold);
            }
            else if (battery.Percentage <= cfg.StartThreshold)
            {
                decision.DesiredMode = ChargeMode.Auto;
                decision.Reason = string.Format("Battery {0}% <= start threshold {1}%; allowing Auto.", battery.Percentage, cfg.StartThreshold);
            }
            else
            {
                if (priorState != null && string.Equals(priorState.DesiredMode, "Auto", StringComparison.OrdinalIgnoreCase))
                {
                    decision.DesiredMode = ChargeMode.Auto;
                    decision.Reason = string.Format("Battery {0}% in hysteresis band ({1}-{2}%); keeping prior Auto.", battery.Percentage, cfg.StartThreshold, cfg.StopThreshold);
                }
                else
                {
                    decision.DesiredMode = ChargeMode.Inhibit;
                    decision.Reason = string.Format("Battery {0}% in hysteresis band ({1}-{2}%); keeping Inhibit.", battery.Percentage, cfg.StartThreshold, cfg.StopThreshold);
                }
            }

            if (decision.DesiredMode == ChargeMode.Inhibit)
            {
                decision.NeedsHardwareWrite = (firmware == null || firmware.RawModeByte != 4);
            }
            else
            {
                decision.NeedsHardwareWrite = (firmware != null && (firmware.RawModeByte == 3 || firmware.RawModeByte == 4));
            }

            return decision;
        }

        public static ChargeMode EvaluateShutdownMode(
            LimiterConfig config,
            ChargeMode currentDesired,
            BatterySnapshot battery)
        {
            LimiterConfig cfg = config != null ? config : new LimiterConfig();
            if (!cfg.Enabled || cfg.BypassOnceTo100)
            {
                return ChargeMode.Auto;
            }

            if (battery != null && (battery.Percentage >= cfg.StopThreshold || currentDesired == ChargeMode.Inhibit))
            {
                if (cfg.OffMode == "Hold")
                {
                    return ChargeMode.Hold;
                }
                if (cfg.OffMode == "Auto")
                {
                    return ChargeMode.Auto;
                }
                return ChargeMode.Inhibit;
            }

            return ChargeMode.Auto;
        }
    }
}
