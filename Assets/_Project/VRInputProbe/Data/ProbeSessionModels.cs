using System;
using System.Collections.Generic;

namespace SliceVR.VRInputProbe
{
    public enum PhysicalSlotId
    {
        Joystick_Up, Joystick_Down, Joystick_Left, Joystick_Right,
        Trigger_Top, Trigger_Bottom, Btn_A, Btn_B, Btn_C, Btn_D
    }

    public enum ModeTag
    {
        Mode_C_Vertical, Mode_B_Horizontal, Mode_A_Music, Mode_D_Mouse, Switch_iOS, Other
    }

    public enum SlotStatus { NotTested, Captured, NoSignal, OSIntercepted }

    // Store stable names, not enum ordinals, in the interchange format.
    [Serializable]
    public sealed class ProbeSessionReport
    {
        public int schemaVersion = 1;
        public string sessionId = "";
        public string timestampIso = "";
        public string platform = "";
        public string deviceModel = "";
        public string osVersion = "";
        public string unityVersion = "";
        public string activeInputHandling = "";
        public string modeTag = "";
        public string note = "";
        public string[] legacyJoystickNames = Array.Empty<string>();
        public string[] newInputDevices = Array.Empty<string>();
        public SlotCaptureRecord[] slots = new SlotCaptureRecord[10];
        public RawEvent[] rawEvents = Array.Empty<RawEvent>();

        public ProbeSessionReport()
        {
            for (int i = 0; i < slots.Length; i++)
                slots[i] = new SlotCaptureRecord((PhysicalSlotId)i);
        }
    }

    [Serializable]
    public sealed class SlotCaptureRecord
    {
        public string slotId;
        public string status = nameof(SlotStatus.NotTested);
        public List<string> rawLegacyKeyCodes = new List<string>();
        public List<string> normalizedKeyCodes = new List<string>();
        public bool dualKeyDetected;
        public List<string> newInputControls = new List<string>();
        public float axisPeakH;
        public float axisPeakV;
        public string extraAxisPeaks = "";
        public bool usedArrowFallback;
        public string axisType = "None";
        public string holdBehavior = "None";
        public int maxHoldDurationMs;
        public int pressEventCount;
        public int volumeDelta;
        public bool mouseMoveNoTouch;
        public bool icadeSuspected;
        public string notes = "";

        public SlotCaptureRecord(PhysicalSlotId id)
        {
            slotId = id.ToString();
        }
    }

    [Serializable]
    public sealed class RawEvent
    {
        public float elapsedSec;
        public string source;
        public string eventType;
        public string detail;
    }
}
