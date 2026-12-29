#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("SliceVR.Sandbox.Duy.Tests")]
#endif

namespace SliceVR.Sandbox
{
    // Thời gian lấy từ cùng một đồng hồ không phụ thuộc timeScale.
    internal sealed class DoubleTapDetector
    {
        private const float MaxGap = .4f;
        private const float MaxHold = .3f;
        private bool _touchDown;
        private float _pressedAt;
        private float _lastRelease = float.NegativeInfinity;

        public bool Sample(bool down, float now)
        {
            if (down == _touchDown) return false;
            _touchDown = down;
            if (down)
            {
                _pressedAt = now;
                if (now - _lastRelease > MaxGap) _lastRelease = float.NegativeInfinity;
            }
            else if (now - _pressedAt > MaxHold) Reset();
            else if (_lastRelease >= 0f)
            {
                Reset();
                return true;
            }
            else _lastRelease = now;
            return false;
        }

        public void Reset()
        {
            _touchDown = false;
            _lastRelease = float.NegativeInfinity;
        }
    }
}
