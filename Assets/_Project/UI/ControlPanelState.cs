using System;
using System.Collections.Generic;
using SliceVR.Core;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Trạng thái thuần C# của bảng điều khiển (không phụ thuộc MonoBehaviour để dễ kiểm thử EditMode).
    /// Quản lý hàm đang chọn, trục cắt x/y/z, giá trị c, góc xoay mô hình 45°, ẩn nửa mặt, tô màu, p và stereo.
    /// </summary>
    public sealed class ControlPanelState
    {
        private readonly IReadOnlyList<FunctionPreset> _presets;

        public int FunctionIndex { get; private set; }
        public SliceAxisType SliceAxis { get; private set; } = SliceAxisType.X;
        public float SliceValue { get; private set; }
        public float ParameterP { get; private set; }
        public float ModelYawDegrees { get; private set; }
        public HiddenHalf HiddenHalf { get; private set; }
        public bool HeightColoringEnabled { get; private set; }
        public bool StereoEnabled { get; private set; } = true;

        public IReadOnlyList<FunctionPreset> Presets => _presets;
        public FunctionPreset CurrentPreset => _presets.Count > 0 ? _presets[FunctionIndex] : null;

        public ControlPanelState(IReadOnlyList<FunctionPreset> presets)
        {
            _presets = presets != null && presets.Count > 0
                ? presets
                : FunctionCatalog.CreateDefaultPresets();

            FunctionIndex = 0;
            ParameterP = CurrentPreset.PDefault;
            SliceValue = 0f;
        }

        public bool SelectFunction(int index)
        {
            if (index < 0 || index >= _presets.Count)
            {
                return false;
            }

            FunctionIndex = index;
            ParameterP = CurrentPreset.PDefault;
            SliceValue = ClampSliceValue(SliceValue);
            return true;
        }

        public void SelectAxis(SliceAxisType axis)
        {
            SliceAxis = axis;
            SliceValue = ClampSliceValue(SliceValue);
        }

        public float StepSliceValue(int direction, float step)
        {
            var delta = Math.Sign(direction) * Math.Abs(step);
            SliceValue = ClampSliceValue(SliceValue + delta);
            return SliceValue;
        }

        public float StepParameterP(int direction, float step)
        {
            var preset = CurrentPreset;
            if (preset == null || !preset.HasParameterP)
            {
                return ParameterP;
            }

            var delta = Math.Sign(direction) * Math.Abs(step);
            var clamped = Mathf.Clamp(ParameterP + delta, preset.PMin, preset.PMax);
            ParameterP = (float)Math.Round(clamped, 2);
            return ParameterP;
        }

        public float RotateModel(int direction, float stepDegrees = 45f)
        {
            var delta = Math.Sign(direction) * Math.Abs(stepDegrees);
            ModelYawDegrees = ((ModelYawDegrees + delta) % 360f + 360f) % 360f;
            return ModelYawDegrees;
        }

        internal void SyncModelYaw(float degrees) => ModelYawDegrees = degrees;

        /// <summary>Hiện cả mặt → ẩn phía &gt; c → ẩn phía &lt; c → hiện cả mặt.</summary>
        public HiddenHalf CycleHiddenHalf()
        {
            HiddenHalf = HiddenHalf == HiddenHalf.None ? HiddenHalf.Above
                : HiddenHalf == HiddenHalf.Above ? HiddenHalf.Below : HiddenHalf.None;
            return HiddenHalf;
        }

        public bool ToggleHeightColoring()
        {
            HeightColoringEnabled = !HeightColoringEnabled;
            return HeightColoringEnabled;
        }

        public bool ToggleStereo()
        {
            StereoEnabled = !StereoEnabled;
            return StereoEnabled;
        }

        public void GetSliceBounds(out float min, out float max)
        {
            var preset = CurrentPreset;
            if (preset == null)
            {
                min = -2f;
                max = 2f;
                return;
            }

            var limit = SliceAxis == SliceAxisType.Z ? preset.ZLimit : preset.Range;
            min = -limit;
            max = limit;
        }

        private float ClampSliceValue(float value)
        {
            GetSliceBounds(out var min, out var max);
            var clamped = Mathf.Clamp(value, min, max);
            return (float)Math.Round(clamped, 2);
        }
    }
}
