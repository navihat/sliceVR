using UnityEngine;
#if SLICEVR_ROOM && UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
using UnityEngine.UI;
#endif

namespace SliceVR.XR
{
    // Chỉ bản thử Room gọi dịch vụ camera Android. Mọi vị trí đều tính bằng mét so với cùng một anchor.
    public sealed class RoomTracking : MonoBehaviour
    {
        public static bool TryConvert(float[] sample, out Pose pose)
        {
            pose = Pose.identity;
            if (sample == null || sample.Length != 7) return false;
            for (int i = 0; i < sample.Length; i++)
                if (!float.IsFinite(sample[i])) return false;
            // ARCore nhìn về -Z, Unity nhìn về +Z.
            var q = new Quaternion(-sample[3], -sample[4], sample[5], sample[6]);
            if (Quaternion.Dot(q, q) < .5f) return false;
            pose = new Pose(new Vector3(sample[0], sample[1], -sample[2]), q.normalized);
            return true;
        }

        public static Vector3 ToRoomPosition(Vector3 sample, Vector3 origin, Quaternion heading)
            => heading * (sample - origin);

#if SLICEVR_ROOM && UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _source;
        private readonly Text[] _eyes = new Text[2];
        private GameObject _cover;
        private bool _paused;
        private bool _failed;
        private bool _tracked;
        private bool _requested;
        private const string PermissionHint = "Cần quyền camera để định vị.\nCho phép camera trong cài đặt ứng dụng.";
        private const string SearchHint = "Cầm máy ngang trên tay.\nDi chuyển chậm trước vùng đủ sáng, có chi tiết.\nDừng lại khi mất định vị.";
        private const string LostHint = "Mất định vị. Hãy dừng lại.\nHướng camera về vùng đã quét.";

        private void Awake()
        {
            _cover = new GameObject("Room tracking status", typeof(RectTransform), typeof(Canvas));
            _cover.transform.SetParent(transform, false);
            var canvas = _cover.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31990;
            var background = _cover.AddComponent<Image>();
            background.color = new Color32(10, 23, 38, 255);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < 2; i++)
            {
                var label = _eyes[i] = new GameObject("Status", typeof(RectTransform)).AddComponent<Text>();
                var rect = label.rectTransform;
                rect.SetParent(_cover.transform, false);
                rect.anchorMin = new Vector2(i * .5f + .05f, .30f);
                rect.anchorMax = new Vector2(i * .5f + .45f, .70f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                label.font = font;
                label.alignment = TextAnchor.MiddleCenter;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 16;
                label.resizeTextMaxSize = 48;
            }
            Show(SearchHint);
        }

        private void Show(string message)
        {
            if (!_cover.activeSelf) _cover.SetActive(true);
            _eyes[0].text = _eyes[1].text = message;
        }

        public bool TryRead(out Pose sample)
        {
            sample = Pose.identity;
            if (_paused || _failed) return false;
            if (_source == null && !Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                Show(PermissionHint);
                if (!_requested)
                {
                    _requested = true;
                    Permission.RequestUserPermission(Permission.Camera);
                }
                return false;
            }
            try
            {
                if (_source == null)
                {
                    using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                    _source = new AndroidJavaObject("vn.slicevr.tracking.RoomPose", activity, Screen.width, Screen.height);
                }
                if (!TryConvert(_source.Call<float[]>("read"), out sample))
                {
                    Show(_tracked ? LostHint : SearchHint);
                    return false;
                }
                _tracked = true;
                if (_cover.activeSelf) _cover.SetActive(false);
                return true;
            }
            catch (AndroidJavaException error)
            {
                Fail(error);
                return false;
            }
        }

        private void Fail(AndroidJavaException error)
        {
            _failed = true;
            Debug.LogException(error);
            Show("Không thể mở ARCore. Kiểm tra camera và\nDịch vụ Google Play cho AR rồi mở lại ứng dụng.");
        }

        private void OnApplicationPause(bool paused)
        {
            if (_paused == paused) return;
            _paused = paused;
            if (_source == null || _failed) return;
            try { _source.Call(paused ? "pause" : "resume"); }
            catch (AndroidJavaException error) { Fail(error); }
        }

        private void OnDestroy()
        {
            if (_source == null) return;
            try { _source.Call("close"); }
            finally { _source.Dispose(); }
        }
#endif
    }
}
