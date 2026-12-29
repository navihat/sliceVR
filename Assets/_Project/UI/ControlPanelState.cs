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
        private FunctionPreset _custom;

        public int FunctionIndex { get; private set; }
        public SliceAxisType SliceAxis { get; private set; } = SliceAxisType.X;
        public float SliceValue { get; private set; }

        /// <summary>Pháp tuyến của mặt phẳng tự nhập; null khi cắt theo SliceAxis.</summary>
        public Vector3? PlaneNormal { get; private set; }
        public bool IsCustomPlane => PlaneNormal != null;
        public float ParameterP { get; private set; }
        public float ModelYawDegrees { get; private set; }
        public HiddenHalf HiddenHalf { get; private set; }
        public bool HeightColoringEnabled { get; private set; } = true;
        public bool StereoEnabled { get; private set; } = true;

        public IReadOnlyList<FunctionPreset> Presets => _presets;
        public bool IsCustomFunction => _custom != null;
        public FunctionPreset CurrentPreset => _custom ?? (_presets.Count > 0 ? _presets[FunctionIndex] : null);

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
            _custom = null;
            ParameterP = CurrentPreset.PDefault;
            SliceValue = ClampSliceValue(SliceValue);
            return true;
        }

        /// <summary>Chuyển sang hàm tự nhập, giữ đến khi chọn lại một hàm mẫu.</summary>
        public void SelectCustomFunction(FunctionPreset function)
        {
            _custom = function;
            ParameterP = function.PDefault;
            SliceValue = ClampSliceValue(SliceValue);
        }

        /// <summary>Chọn trục cắt và bỏ mặt phẳng tự nhập.</summary>
        public void SelectAxis(SliceAxisType axis)
        {
            SliceAxis = axis;
            PlaneNormal = null;
            SliceValue = ClampSliceValue(SliceValue);
        }

        public float StepSliceValue(int direction, float step)
        {
            var delta = Math.Sign(direction) * Math.Abs(step);
            SliceValue = ClampSliceValue((float)Math.Round(SliceValue + delta, 2));
            return SliceValue;
        }

        /// <summary>
        /// Cắt bằng mặt phẳng tự nhập normal · (x, y, z) = value, giữ đến khi chọn lại trục x, y hoặc z.
        /// Trả về false và giữ mặt cắt cũ nếu mặt phẳng không đi qua hộp miền vẽ.
        /// </summary>
        public bool SelectPlane(Vector3 normal, float value)
        {
            var old = PlaneNormal;
            PlaneNormal = normal;
            GetSliceBounds(out var min, out var max);
            if (value < min || value > max)
            {
                PlaneNormal = old;
                return false;
            }

            SliceValue = value;
            return true;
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

            var limit = SectionFrame.Extent(PlaneNormal ?? SectionFrame.AxisNormal((SectionAxis)SliceAxis),
                preset.Range, preset.ZLimit);
            min = -limit;
            max = limit;
        }

        private float ClampSliceValue(float value)
        {
            GetSliceBounds(out var min, out var max);
            return Mathf.Clamp(value, min, max);
        }
    }
}
