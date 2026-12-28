using System;
using UnityEngine;

namespace SliceVR.XR
{
    public enum RotationMode { Smooth = 0, SnapTurn = 1 }

    [Serializable]
    public sealed class VRControlsProfile
    {
        public const int SchemaVersion = 1;
        internal static readonly VRControlActionId[] Actions =
            (VRControlActionId[])Enum.GetValues(typeof(VRControlActionId));

        public int schemaVersion = SchemaVersion;
#if UNITY_ANDROID && !UNITY_EDITOR
        private const string DefaultRecenter = "buttonEast";
        public string tabControlName = "buttonNorth";
        public string selectControlName = "buttonSouth";
#else
        private const string DefaultRecenter = "button2";
        public string tabControlName = "button5";
        public string selectControlName = "trigger";
#endif
        public bool swapXY = true;
        public bool invertH;
        public bool invertV = true;
        public float deadzone = 0.15f;
        public RotationMode rotationMode = RotationMode.Smooth;
        public float rotationSpeed = 90f;
        public float smoothAcceleration = 6.5f;
        public float snapAngleDegrees = 30f;
        public float snapRepeatSeconds = 0.45f;
        public float pulseBridgeSeconds = 0.34f;

        // Tên trường là khóa JSON v1 trong PlayerPrefs. Đổi sang _extraBindings sẽ mất nút đã gán.
        [SerializeField] private string[] extraBindings = new string[Actions.Length - 2];

        public static VRControlsProfile CreatePlatformDefault() => new VRControlsProfile();

        public VRControlsProfile Copy()
        {
            var copy = (VRControlsProfile)MemberwiseClone();
            copy.extraBindings = (string[])extraBindings.Clone();
            return copy;
        }

        public string GetBinding(VRControlActionId action)
        {
            switch (action)
            {
                case VRControlActionId.Tab: return tabControlName;
                case VRControlActionId.Select: return selectControlName;
                case VRControlActionId.Recenter:
                    // Hồ sơ v1 cũ chưa có phím này. Giữ phím D nếu Tab/Chọn chưa dùng nó.
                    string name = extraBindings[(int)action - 2];
                    if (string.IsNullOrWhiteSpace(name)) name = DefaultRecenter;
                    return string.Equals(name, tabControlName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, selectControlName, StringComparison.OrdinalIgnoreCase) ? "" : name;
                default: return extraBindings[(int)action - 2];
            }
        }

        private void SetBinding(VRControlActionId action, string name)
        {
            switch (action)
            {
                case VRControlActionId.Tab: tabControlName = name; break;
                case VRControlActionId.Select: selectControlName = name; break;
                default: extraBindings[(int)action - 2] = name; break;
            }
        }

        public static string Label(VRControlActionId action)
        {
            return action switch
            {
                VRControlActionId.Select => "Chọn",
                VRControlActionId.Recenter => "Căn IMU",
                _ => action.ToString()
            };
        }

        public string AssignBindingWithAutoSwap(VRControlActionId targetAction, string newControlName)
        {
            if (string.IsNullOrWhiteSpace(newControlName)) return "Tên nút không hợp lệ.";
            string previous = GetBinding(targetAction);
            foreach (var other in Actions)
            {
                if (other == targetAction || !string.Equals(GetBinding(other), newControlName,
                        StringComparison.OrdinalIgnoreCase)) continue;
                if (string.IsNullOrEmpty(previous))
                    return $"Nút này đang dùng cho {Label(other)}. Hãy chọn nút khác hoặc gán lại {Label(other)} trước.";
                SetBinding(other, previous);
                SetBinding(targetAction, newControlName);
                return $"Đã tự hoán đổi nút {Label(targetAction)} và {Label(other)}.";
            }
            SetBinding(targetAction, newControlName);
            return $"Đã gán {newControlName} cho {Label(targetAction)}.";
        }

        internal bool Validate()
        {
            if (schemaVersion != SchemaVersion || string.IsNullOrWhiteSpace(tabControlName) ||
                string.IsNullOrWhiteSpace(selectControlName) ||
                string.Equals(tabControlName, selectControlName, StringComparison.OrdinalIgnoreCase) ||
                !Enum.IsDefined(typeof(RotationMode), rotationMode)) return false;

            Array.Resize(ref extraBindings, Actions.Length - 2);
            rotationSpeed = Mathf.Clamp(rotationSpeed, 20, 240);
            smoothAcceleration = Mathf.Clamp(smoothAcceleration, 2, 20);
            deadzone = Mathf.Clamp(deadzone, 0.05f, 0.4f);
            pulseBridgeSeconds = Mathf.Clamp(pulseBridgeSeconds, 0.25f, 0.6f);
            if (snapAngleDegrees != 15 && snapAngleDegrees != 45) snapAngleDegrees = 30;
            if (!(snapRepeatSeconds > 0)) snapRepeatSeconds = 0.45f;
            return !float.IsNaN(rotationSpeed + smoothAcceleration + deadzone + pulseBridgeSeconds);
        }
    }
}
