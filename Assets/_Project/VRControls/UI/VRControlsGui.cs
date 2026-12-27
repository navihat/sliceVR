using UnityEngine;
using UnityEngine.InputSystem;

namespace VRControls
{
    // IMGUI draws in reference pixels. Touch and mouse use the same safe-area transform.
    internal sealed class VRControlsGui
    {
        public static readonly Color Background = new Color32(10, 16, 28, 255);
        public static readonly Color Panel = new Color32(21, 32, 50, 255);
        public static readonly Color Surface = new Color32(37, 53, 76, 255);
        public static readonly Color Line = new Color32(56, 76, 100, 255);
        public static readonly Color Ink = new Color32(241, 247, 255, 255);
        public static readonly Color Subtle = new Color32(168, 189, 215, 255);
        public static readonly Color Accent = new Color32(104, 210, 255, 255);
        public static readonly Color Green = new Color32(75, 225, 164, 255);
        public static readonly Color Selected = new Color32(24, 81, 115, 255);
        public static readonly Color Warning = new Color32(158, 42, 61, 255);

        public Matrix4x4 Matrix { get; private set; }
        private GUIStyle _text;
        private Vector2 _point;
        private Vector2 _start;
        private bool _pressed;
        private bool _tapped;

        public void ReadPointer()
        {
            Rect safe = Screen.safeArea;
            // During a Game View resize Unity may report the previous display's safe area.
            if (safe.width <= 0 || safe.height <= 0 || safe.xMin < 0 || safe.yMin < 0 ||
                safe.xMax > Screen.width || safe.yMax > Screen.height)
                safe = new Rect(0, 0, Screen.width, Screen.height);
            float scale = Mathf.Min(safe.width / 1280f, safe.height / 720f);
            Vector3 origin = new Vector3(safe.center.x - 640 * scale, Screen.height - safe.center.y - 360 * scale);
            Matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1));

            _tapped = false;
            var touch = Touchscreen.current?.primaryTouch;
            bool touching = touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame);
            // In @+A and @+D the Y1 trigger itself emits Mouse0 on Android.
            var mouse = Application.isMobilePlatform ? null : Mouse.current;
            var button = touching ? touch.press : mouse?.leftButton;
            if (button == null)
            {
                _pressed = false;
                return;
            }

            var position = touching ? touch.position.ReadValue() : mouse.position.ReadValue();
            _point = Matrix.inverse.MultiplyPoint3x4(new Vector3(position.x, Screen.height - position.y));
            if (button.wasPressedThisFrame)
            {
                _pressed = true;
                _start = _point;
            }
            _tapped = _pressed && button.wasReleasedThisFrame && (_start - _point).sqrMagnitude < 400;
            _pressed &= button.isPressed;
        }

        public static void Box(Rect rect, Color color, float radius = 8)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }

        public static void Dot(Vector2 center, float radius, Color color)
        {
            Box(new Rect(center.x - radius, center.y - radius, 2 * radius, 2 * radius), color, radius);
        }

        public void Label(Rect rect, string value, int size, Color color, bool bold = false,
            TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            _text ??= new GUIStyle(GUI.skin.label)
            {
                padding = new RectOffset(), wordWrap = false, richText = false, clipping = TextClipping.Clip
            };
            _text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            _text.fontSize = size;
            _text.normal.textColor = color;
            _text.alignment = anchor;
            GUI.Label(rect, value, _text);
        }

        public bool Hit(Rect rect)
        {
            if (!_tapped || !rect.Contains(_point) || !rect.Contains(_start)) return false;
            _tapped = false;
            return true;
        }

        public bool Button(Rect rect, string title, Color background, Color ink, int size = 18)
        {
            if (_pressed && rect.Contains(_start)) background = Color.Lerp(background, Ink, 0.12f);
            Box(rect, background);
            Label(rect, title, size, ink, true, TextAnchor.MiddleCenter);
            return Hit(rect);
        }

        public bool Check(Rect rect, string title, bool value)
        {
            Box(rect, value ? Selected : Surface);
            var mark = new Rect(rect.x + 12, rect.center.y - 10, 20, 20);
            Box(mark, value ? Accent : Line, 4);
            if (value) Label(mark, "✓", 16, Background, true, TextAnchor.MiddleCenter);
            Label(new Rect(rect.x + 42, rect.y, rect.width - 45, rect.height), title, 18, Ink);
            return Hit(rect) ? !value : value;
        }

        public float Slider(float y, string title, float value, float min, float max, string format, string unit = "")
        {
            var rect = new Rect(228, y, 334, 46);
            if ((_pressed || _tapped) && rect.Contains(_start))
            {
                value = Mathf.Lerp(min, max, Mathf.InverseLerp(rect.xMin, rect.xMax, _point.x));
                _tapped = false;
            }
            Label(new Rect(48, y, 176, 46), title, 19, Ink);
            float width = Mathf.InverseLerp(min, max, value) * rect.width;
            Box(new Rect(rect.x, rect.center.y - 3, rect.width, 6), Line, 3);
            Box(new Rect(rect.x, rect.center.y - 3, width, 6), Accent, 3);
            Dot(new Vector2(rect.x + width, rect.center.y), 10, Ink);
            Label(new Rect(578, y, 102, 46), value.ToString(format) + unit, 19, Accent, true, TextAnchor.MiddleRight);
            return value;
        }
    }
}
