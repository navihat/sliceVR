using System;
using UnityEngine;

namespace SliceVR.XR
{
    // 60 FPS requested on a 90 Hz panel can round down to 45. Prefer a matched
    // mode, then follow the actual display if Android declines the request.
    internal static class DisplayPacing
    {
        internal static int RequestedHz { get; private set; } = 60;
        internal static int FixedFps { get; private set; }
        internal static float ActualHz { get; private set; }
#if UNITY_ANDROID && !UNITY_EDITOR
        private static float _nextCheck;
#endif

        internal static void Start()
        {
#if SLICEVR_P0 && UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            RequestedHz = intent.Call<int>("getIntExtra", "slicevrHz", 60) == 90 ? 90 : 60;
            int target = intent.Call<int>("getIntExtra", "slicevrFps", 0);
            FixedFps = target == 60 || target == 90 ? target : 0;
            using var bridge = new AndroidJavaClass("vn.slicevr.measure.PixelProbe");
            bridge.CallStatic("requestMode", activity, RequestedHz);
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            _nextCheck = 0;
#endif
            Application.targetFrameRate = FixedFps > 0 ? FixedFps : RequestedHz;
        }

        internal static void Poll()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + 2f;
#if SLICEVR_P0
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var bridge = new AndroidJavaClass("vn.slicevr.measure.PixelProbe");
            float hz = bridge.CallStatic<float>("refresh", activity);
#else
            float hz = (float)Screen.currentResolution.refreshRateRatio.value;
#endif
            int fps = StereoHeadTracker.TargetForRefresh(hz, FixedFps);
            if (Math.Abs(hz - ActualHz) < .1f && fps == Application.targetFrameRate) return;
            ActualHz = hz;
            Application.targetFrameRate = fps;
            Debug.Log($"[XR-P0] requestedHz={RequestedHz} actualHz={hz:F2} targetFps={fps} screen={Screen.width}x{Screen.height}");
#endif
        }
    }
}
