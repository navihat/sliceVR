using System.Text;
using UnityEngine;

namespace SliceVR.VRInputProbe
{
    public static class ProbeClassifiers
    {
        private const float TouchDebounce = 0.15f;

        public static bool SuppressMouse(float secondsSinceTouch, bool overUI, bool uiPress, int hotControl)
        {
            return secondsSinceTouch < TouchDebounce || overUI || uiPress || hotControl != 0;
        }

        public static bool IsMouseMoveNoTouch(float secondsSinceTouch, float distance)
        {
            return secondsSinceTouch > 0.2f && distance > 12f;
        }

        public static KeyCode NormalizeJoystickKeyCode(KeyCode raw)
        {
            if (raw < KeyCode.Joystick1Button0 || raw > KeyCode.Joystick8Button19)
                return raw;

            return KeyCode.JoystickButton0 + ((int)raw - (int)KeyCode.Joystick1Button0) % 20;
        }

        public static string ClassifyHoldBehavior(float maxHoldMs, int downCount, bool hadVolumeDelta,
            bool hadBackEscape, bool hadMouseNoTouch)
        {
            if (hadVolumeDelta) return "Volume_Intercepted";
            if (hadMouseNoTouch) return "Mouse_Cursor_Move";
            if (hadBackEscape) return "Back_Escape";
            if (downCount == 0) return "None";
            return maxHoldMs >= 250f && downCount <= 2 ? "Held_Continuous" : "Pulse_Only";
        }

        public static string ClassifyAxisType(bool sawAnalogIntermediate, bool sawAxisPeak, bool usedArrowFallback)
        {
            if (sawAnalogIntermediate) return "Analog";
            // Unity also maps arrows onto Horizontal/Vertical by default.
            if (usedArrowFallback) return "Arrow_DPad";
            return sawAxisPeak ? "Digital_0_1" : "None";
        }

        public static bool IsICadeKey(KeyCode code)
        {
            return code >= KeyCode.A && code <= KeyCode.Z &&
                   "WEXZAQDCYTHRUFJNIMKPOGLV".IndexOf((char)('A' + (code - KeyCode.A))) >= 0;
        }

        public static bool IsArrow(KeyCode code)
        {
            return code >= KeyCode.UpArrow && code <= KeyCode.RightArrow;
        }

        public static string SanitizeFileToken(string input)
        {
            var token = new StringBuilder(24);
            foreach (char c in input ?? "")
            {
                if (char.IsWhiteSpace(c))
                    token.Append('_');
                else if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                         (c >= '0' && c <= '9') || c == '-' || c == '_')
                    token.Append(c);

                if (token.Length == 24) break;
            }
            return token.Length == 0 ? "Unknown" : token.ToString();
        }
    }
}
