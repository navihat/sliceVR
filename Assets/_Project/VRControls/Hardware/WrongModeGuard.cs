using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace VRControls
{
    public sealed class WrongModeGuard : IDisposable
    {
        public const string Warning = "Phát hiện tín hiệu Chuột / Back / Âm lượng (@+A hoặc @+D). " +
                                      "Hãy nhấn giữ @ + C trên tay cầm VR Park Y1!";
        public bool IsWrongModeSuspected { get; private set; }
        private float _lastTouch = float.NegativeInfinity;
        private float _lastSuspicious = float.NegativeInfinity;
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _audio;
        private int _lastVolume = -1;
        private float _nextVolumeCheck;
#endif

        public void Poll(float now, bool validControllerSignal)
        {
            bool suspicious = VolumeChanged(now);
            foreach (var device in InputSystem.devices)
            {
                if (device is Touchscreen screen && (screen.press.isPressed || screen.press.wasReleasedThisFrame))
                    _lastTouch = now;
            }
            foreach (var device in InputSystem.devices)
            {
                if (device is Keyboard keyboard)
                    suspicious |= keyboard.escapeKey.wasPressedThisFrame;
                if (device is Mouse mouse)
                {
                    suspicious |= mouse.backButton.wasPressedThisFrame;
                    if (now - _lastTouch >= 0.18f && mouse.delta.ReadValue() != Vector2.zero)
                        suspicious = true;
                }
            }

            if (validControllerSignal) _lastSuspicious = float.NegativeInfinity;
            else if (suspicious) _lastSuspicious = now;
            IsWrongModeSuspected = now < _lastSuspicious + 3f;
        }

        private bool VolumeChanged(float now)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (now < _nextVolumeCheck) return false;
            _nextVolumeCheck = now + 0.15f;
            try
            {
                if (_audio == null)
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    _audio = activity.Call<AndroidJavaObject>("getSystemService", "audio");
                }

                const int StreamMusic = 3;
                int volume = _audio.Call<int>("getStreamVolume", StreamMusic);
                bool changed = _lastVolume >= 0 && _lastVolume != volume;
                _lastVolume = volume;
                return changed;
            }
            catch (Exception)
            {
                Dispose();
                _nextVolumeCheck = now + 3f;
            }
#endif
            return false;
        }

        public void Dispose()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _audio?.Dispose();
            _audio = null;
            _lastVolume = -1;
#endif
        }
    }
}
