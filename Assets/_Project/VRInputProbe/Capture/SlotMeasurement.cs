using System;
using System.Collections.Generic;
using UnityEngine;

namespace SliceVR.VRInputProbe
{
    // A draft is separate from the committed row, so retesting can be cancelled.
    public sealed class SlotMeasurement
    {
        public SlotCaptureRecord Row { get; }
        public float StartedAt { get; }
        private readonly float[] _extraPeaks = new float[6];
        private readonly Dictionary<string, (int index, float peak)> _controls =
            new Dictionary<string, (int, float)>();
        private readonly HashSet<KeyCode> _frameKeys = new HashSet<KeyCode>();
        private int _legacyPresses;
        private int _newPresses;
        private bool _hadVolume;
        private bool _hadBack;
        private bool _analog;
        private bool _axis;
        private KeyCode _previousKey;
        private float _lastDown = float.NegativeInfinity;
        private string _previousButton;
        private float _lastButtonDown = float.NegativeInfinity;

        public SlotMeasurement(PhysicalSlotId id, float now)
        {
            Row = new SlotCaptureRecord(id);
            StartedAt = now;
        }

        public void LegacyDown(KeyCode raw, float now)
        {
            KeyCode key = ProbeClassifiers.NormalizeJoystickKeyCode(raw);
            string rawName = raw.ToString();
            string normalized = key.ToString();
            if (!Row.rawLegacyKeyCodes.Contains(rawName)) Row.rawLegacyKeyCodes.Add(rawName);
            if (!Row.normalizedKeyCodes.Contains(normalized)) Row.normalizedKeyCodes.Add(normalized);
            ObserveKey(key);

            // Legacy can report both the generic and numbered alias on the same frame.
            if (now != _lastDown) _frameKeys.Clear();
            if (!_frameKeys.Add(key)) return;
            if (key != _previousKey && now <= _lastDown + 0.060f) Row.dualKeyDetected = true;
            _lastDown = now;
            _previousKey = key;
            _legacyPresses++;
            CountPresses();
        }

        private void ObserveKey(KeyCode key)
        {
            _hadBack |= key == KeyCode.Escape;
            Row.usedArrowFallback |= ProbeClassifiers.IsArrow(key);
            Row.icadeSuspected |= ProbeClassifiers.IsICadeKey(key);
        }

        public void NewButtonDown(string path, float value, KeyCode key, float now)
        {
            ObserveKey(key);
            if (_previousButton != path && now <= _lastButtonDown + 0.060f) Row.dualKeyDetected = true;
            _previousButton = path;
            _lastButtonDown = now;
            _newPresses++;
            CountPresses();
            NewControl(path, value);
        }

        public void NewControl(string path, float value)
        {
            if (!_controls.TryGetValue(path, out var control))
            {
                control.index = Row.newInputControls.Count;
                Row.newInputControls.Add("");
            }
            else if (Math.Abs(control.peak) >= Math.Abs(value)) return;

            _controls[path] = (control.index, value);
            Row.newInputControls[control.index] = FormattableString.Invariant($"{path} ({value:F2})");
        }

        private void CountPresses()
        {
            // Prefer Legacy for the event count when both APIs describe the same press.
            Row.pressEventCount = _legacyPresses > 0 ? _legacyPresses : _newPresses;
        }

        public void Hold(float since, float now)
        {
            if (since < StartedAt) return;
            int duration = (int)Math.Round((now - since) * 1000);
            Row.maxHoldDurationMs = Math.Max(Row.maxHoldDurationMs, duration);
        }

        public void Axis(int index, float value)
        {
            float magnitude = Math.Abs(value);
            if (magnitude <= 0.05f) return;
            _axis = true;
            _analog |= magnitude < 0.95f;
            if (index == 0)
            {
                if (magnitude > Math.Abs(Row.axisPeakH)) Row.axisPeakH = value;
            }
            else if (index == 1)
            {
                if (magnitude > Math.Abs(Row.axisPeakV)) Row.axisPeakV = value;
            }
            else if (magnitude > Math.Abs(_extraPeaks[index - 2]))
            {
                _extraPeaks[index - 2] = value;
            }
        }

        public void Volume(int delta)
        {
            _hadVolume |= delta != 0;
            Row.volumeDelta += delta;
        }

        public SlotCaptureRecord Finish(SlotStatus status)
        {
            Row.status = status.ToString();
            Row.axisType = ProbeClassifiers.ClassifyAxisType(_analog, _axis, Row.usedArrowFallback);
            Row.holdBehavior = ProbeClassifiers.ClassifyHoldBehavior(Row.maxHoldDurationMs,
                Row.pressEventCount, _hadVolume, _hadBack, Row.mouseMoveNoTouch);
            if (status == SlotStatus.NoSignal) Row.holdBehavior = "No_Signal";

            var axes = new List<string>();
            for (int i = 0; i < _extraPeaks.Length; i++)
            {
                if (_extraPeaks[i] != 0)
                    axes.Add(FormattableString.Invariant($"Axis{i + 3}={_extraPeaks[i]:F2}"));
            }
            Row.extraAxisPeaks = string.Join("; ", axes);
            return Row;
        }
    }
}
