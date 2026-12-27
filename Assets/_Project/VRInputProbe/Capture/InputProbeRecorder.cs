using System;
using UnityEngine;

namespace SliceVR.VRInputProbe
{
    [DisallowMultipleComponent]
    public sealed class InputProbeRecorder : MonoBehaviour
    {
        public const int EventCapacity = 100;
        private readonly RawEvent[] _events = new RawEvent[EventCapacity];
        private readonly AndroidVolumeObserver _volume = new AndroidVolumeObserver();
        internal readonly LegacyInputReader Legacy = new LegacyInputReader();
        internal readonly NewInputSystemReader NewInput = new NewInputSystemReader();
        private float _start;
        private float _nextDevices;
        private int _nextEvent;

        public ProbeSessionReport Report { get; private set; }
        public SlotMeasurement Draft { get; private set; }
        public int Selected { get; private set; }
        public int EventCount { get; private set; }
        public int HoldMs { get; private set; }
        public int LastVolumeDelta { get; private set; }
        public float LastMouseMove { get; private set; }
        internal ProbePointer Pointer { get; private set; }

        private void OnEnable()
        {
            Legacy.Initialize();
            NewInput.Initialize(this);
            if (Report == null) ResetSession();
        }

        private void OnDisable()
        {
            Legacy.Shutdown();
            NewInput.Shutdown();
            _volume.Dispose();
        }

        public void ResetSession()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            string handling = NewInput.IsAvailable ? "Both" : "Legacy";
#else
            string handling = NewInput.IsAvailable ? "New Input System" : "None";
#endif
            Report = new ProbeSessionReport
            {
                platform = Application.platform.ToString(),
                deviceModel = SystemInfo.deviceModel,
                osVersion = SystemInfo.operatingSystem,
                unityVersion = Application.unityVersion,
                activeInputHandling = handling,
                legacyJoystickNames = LegacyInputReader.Joysticks(),
                newInputDevices = NewInput.Devices
            };
            _start = Time.unscaledTime;
            _nextDevices = _start + 0.5f;
            Draft = null;
            Selected = 0;
            LastVolumeDelta = 0;
            LastMouseMove = float.NegativeInfinity;
            ClearLog();
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            HoldMs = 0;
            Pointer = LegacyInputReader.ReadPointer();
            bool ignoreMouse = Legacy.Poll(this, Pointer, now);
            NewInput.Poll(now, ignoreMouse);
            Report.newInputDevices = NewInput.Devices;
            if (_volume.PollVolumeDelta(out int delta))
            {
                LastVolumeDelta = delta;
                Draft?.Volume(delta);
                Log("Android", "VolumeDelta", $"STREAM_MUSIC {delta:+0;-0}");
            }
            if (now < _nextDevices) return;
            _nextDevices = now + 0.5f;
            string[] names = LegacyInputReader.Joysticks();
            if (names.AsSpan().SequenceEqual(Report.legacyJoystickNames)) return;
            Log("Legacy", "DeviceListChanged",
                $"[{string.Join(", ", Report.legacyJoystickNames)}] → [{string.Join(", ", names)}]");
            Report.legacyJoystickNames = names;
        }

        internal void Hold(float since, float now)
        {
            HoldMs = Math.Max(HoldMs, Mathf.RoundToInt((now - since) * 1000));
            Draft?.Hold(since, now);
        }

        internal void MouseMoved(Vector2 position)
        {
            LastMouseMove = Time.unscaledTime;
            if (Draft != null) Draft.Row.mouseMoveNoTouch = true;
            Log("Mouse", "MouseMoveNoTouch", position.ToString("F0"));
        }

        public void Log(string source, string type, string detail)
        {
            _events[_nextEvent] = new RawEvent
            {
                elapsedSec = Time.unscaledTime - _start, source = source, eventType = type, detail = detail
            };
            _nextEvent = (_nextEvent + 1) % EventCapacity;
            EventCount = Math.Min(EventCount + 1, EventCapacity);
        }

        public RawEvent RecentEvent(int offset)
        {
            if (offset < 0 || offset >= EventCount) throw new ArgumentOutOfRangeException(nameof(offset));
            return _events[(_nextEvent + EventCapacity - 1 - offset) % EventCapacity];
        }

        public void ClearLog()
        {
            Array.Clear(_events, 0, EventCapacity);
            EventCount = 0;
            _nextEvent = 0;
            Report.rawEvents = Array.Empty<RawEvent>();
        }

        public void BeginSlot(int index)
        {
            if (index < 0 || index >= Report.slots.Length) throw new ArgumentOutOfRangeException(nameof(index));
            Selected = index;
            Draft = new SlotMeasurement((PhysicalSlotId)index, Time.unscaledTime);
            Log("Probe", "Start", Draft.Row.slotId);
        }

        public void FinishSlot(SlotStatus status)
        {
            if (Draft == null) throw new InvalidOperationException("Chọn dòng cần đo trước.");
            var row = Draft.Finish(status);
            Report.slots[Selected] = row;
            Log("Probe", row.status, row.slotId);
            Draft = null;
            Selected = (Selected + 1) % Report.slots.Length;
        }

        public void SaveCurrentSession(out string jsonPath, out string csvPath)
        {
            if (string.IsNullOrEmpty(Report.modeTag))
                throw new InvalidOperationException("Chọn chế độ tay cầm trước khi lưu.");
            if (Draft != null) throw new InvalidOperationException("Chốt dòng đang đo trước khi lưu.");
            Report.rawEvents = new RawEvent[EventCount];
            for (int i = 0; i < EventCount; i++)
                Report.rawEvents[i] = RecentEvent(EventCount - 1 - i);
            new ProbeFileStorage().SaveSessionFiles(Report, out jsonPath, out csvPath);
        }
    }
}
