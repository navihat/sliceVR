using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace SliceVR.VRInputProbe
{
    public static class ProbeReportFormatter
    {
        private static readonly char[] CsvSpecial = { ',', '"', '\r', '\n' };
        private const string Header = "SessionId,Platform,DeviceModel,ModeTag,SlotId,Status,RawLegacyKeys," +
            "NormalizedKeys,DualKey,NewInputControls,AxisH,AxisV,ExtraAxes,ArrowFallback,AxisType," +
            "HoldBehavior,MaxHoldMs,PressCount,VolumeDelta,MouseNoTouch,ICadeSuspected,Notes";

        public static string ToJson(ProbeSessionReport report) => JsonUtility.ToJson(report, true);

        private static string CsvField(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.IndexOfAny(CsvSpecial) < 0 ? value : "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        public static string ToCsv(ProbeSessionReport report)
        {
            var text = new StringBuilder(Header).Append("\r\n");
            foreach (SlotCaptureRecord slot in report.slots)
            {
                string[] row =
                {
                    report.sessionId, report.platform, report.deviceModel, report.modeTag, slot.slotId, slot.status,
                    string.Join("; ", slot.rawLegacyKeyCodes), string.Join("; ", slot.normalizedKeyCodes),
                    slot.dualKeyDetected.ToString(), string.Join("; ", slot.newInputControls),
                    slot.axisPeakH.ToString("R", CultureInfo.InvariantCulture),
                    slot.axisPeakV.ToString("R", CultureInfo.InvariantCulture),
                    slot.extraAxisPeaks, slot.usedArrowFallback.ToString(), slot.axisType, slot.holdBehavior,
                    slot.maxHoldDurationMs.ToString(), slot.pressEventCount.ToString(), slot.volumeDelta.ToString(),
                    slot.mouseMoveNoTouch.ToString(), slot.icadeSuspected.ToString(), slot.notes
                };
                text.AppendJoin(",", Array.ConvertAll(row, CsvField)).Append("\r\n");
            }
            return text.ToString();
        }

        private static string Cell(string value)
        {
            return (value ?? "").Replace("\\", "\\\\").Replace("|", "\\|").Replace('\n', ' ').Replace('\r', ' ');
        }

        public static string ToMarkdownSummary(ProbeSessionReport report)
        {
            var text = new StringBuilder();
            text.AppendLine($"**Device** {Cell(report.deviceModel)} ({report.platform}) · **OS** {Cell(report.osVersion)}  ");
            text.AppendLine($"**ModeTag** {report.modeTag} · **ActiveInputHandling** {report.activeInputHandling}  ");
            text.AppendLine($"**Joysticks** {Cell(string.Join(", ", report.legacyJoystickNames))}  ");
            text.AppendLine($"**New** {Cell(string.Join(", ", report.newInputDevices))}");
            text.AppendLine();
            text.AppendLine("| Slot | Status | Legacy Keys | New Input | Axis (H,V/Type) | Hold/OS |");
            text.AppendLine("|---|---|---|---|---|---|");
            int clean = 0;
            foreach (SlotCaptureRecord slot in report.slots)
            {
                string keys = string.Join(" + ", slot.rawLegacyKeyCodes);
                if (slot.dualKeyDetected) keys += " (dual)";
                if (slot.icadeSuspected) keys += " (iCade?)";
                string controls = string.Join(", ", slot.newInputControls);
                string axes = FormattableString.Invariant($"{slot.axisPeakH:F2},{slot.axisPeakV:F2}/{slot.axisType}");
                string hold = slot.holdBehavior;
                if (slot.pressEventCount > 0) hold += $" {slot.maxHoldDurationMs}ms ×{slot.pressEventCount}";
                if (slot.volumeDelta != 0) hold += $" {slot.volumeDelta:+0;-0}";
                text.AppendLine($"| {slot.slotId} | {slot.status} | {Cell(keys)} | {Cell(controls)} | {axes} {slot.extraAxisPeaks} | {hold} |");
                int codes = slot.normalizedKeyCodes.Count > 0 ? slot.normalizedKeyCodes.Count : slot.newInputControls.Count;
                if (codes == 1 && slot.status == nameof(SlotStatus.Captured) && !slot.dualKeyDetected && !slot.icadeSuspected &&
                    (slot.holdBehavior == "Held_Continuous" || slot.holdBehavior == "Pulse_Only"))
                    clean++;
            }
            text.AppendLine().Append($"Nút sạch (một mã, không bị OS chặn, không nghi iCade) · {clean}/10");
            return text.ToString();
        }
    }
}
