using System;
using UnityEngine;

namespace SliceVR.VRInputProbe
{
    public sealed class AndroidVolumeObserver : IDisposable
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _audio;
        private int _last = -1;
        private float _nextPoll;
#endif

        public bool PollVolumeDelta(out int delta)
        {
            delta = 0;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Time.unscaledTime < _nextPoll) return false;
            _nextPoll = Time.unscaledTime + 0.12f;
            try
            {
                if (_audio == null)
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    _audio = activity.Call<AndroidJavaObject>("getSystemService", "audio");
                }
                const int StreamMusic = 3;
                int current = _audio.Call<int>("getStreamVolume", StreamMusic);
                if (_last >= 0) delta = Math.Sign(current - _last);
                _last = current;
            }
            catch (Exception)
            {
                Dispose();
                _nextPoll = Time.unscaledTime + 5f;
            }
#endif
            return delta != 0;
        }

        public void Dispose()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _audio?.Dispose();
            _audio = null;
            _last = -1;
#endif
        }
    }
}
