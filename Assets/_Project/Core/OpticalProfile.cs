using System;
using UnityEngine;

namespace SliceVR.Core
{
    // Đơn vị mm. Các giá trị này độc lập với khoảng cách hai camera trong cảnh.
    [Serializable]
    public struct OpticalProfile
    {
        public const float MinLens = 58.5f, MaxLens = 70.5f;
        public const float MinWidth = 80f, MaxWidth = 190f, MaxShift = 8f;

        [SerializeField] private float _lens;
        [SerializeField] private float _width;
        [SerializeField] private float _x;
        [SerializeField] private float _y;
        [SerializeField] private bool _enabled;

        public float Lens => _lens;
        public float Width => _width;
        public float X => _x;
        public float Y => _y;
        public bool Enabled => _enabled;
        public bool Valid => _lens >= MinLens && _lens <= MaxLens &&
            _width >= MinWidth && _width <= MaxWidth &&
            Mathf.Abs(_x) <= MaxShift && Mathf.Abs(_y) <= MaxShift &&
            _lens + 2 * Mathf.Abs(_x) < _width;

        public OpticalProfile(float width, bool enabled, float lens = 64.5f, float x = 0, float y = 0)
        {
            _width = width;
            _enabled = enabled;
            _lens = lens;
            _x = x;
            _y = y;
        }
    }
}
