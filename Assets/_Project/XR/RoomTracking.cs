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

        // Không nhầm tư thế hợp lệ với việc vừa nhìn thấy một mặt phẳng.
        public sealed class Scan
        {
            private float _detectedAt = -1;
            private float _stableAt = -1;
            private Quaternion _direction;
            public bool Detected => _detectedAt >= 0;

            public bool Ready(float now, bool tracking, Quaternion orientation, bool planeVisible)
            {
                if (!tracking)
                {
                    _detectedAt = _stableAt = -1;
                    return false;
                }
                if (!Detected && planeVisible) _detectedAt = now;
                if (!Detected || Mathf.Abs((orientation * Vector3.forward).y) > .35f)
                {
                    _stableAt = -1;
                    return false;
                }
                if (_stableAt < 0 || Quaternion.Angle(_direction, orientation) > 3)
                {
                    _stableAt = now;
                    _direction = orientation;
                }
                return now - _detectedAt >= 2f && now - _stableAt >= .6f;
            }
        }

#if SLICEVR_ROOM && UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _source;
        private AndroidJavaObject _pixels;
        private Texture2D _texture;
        private readonly RawImage[] _views = new RawImage[2];
        private readonly Scan _scan = new Scan();
        private float _lastImage = float.NegativeInfinity;
        private float _nextUpdate;
        private float _recoveredAt = -1;
        private readonly Text[] _eyes = new Text[2];
        private GameObject _cover;
        private bool _paused;
        private bool _failed;
        private bool _tracked;
        private bool _requested;
        private const string PermissionHint = "Cần quyền camera để định vị.\nCho phép camera trong cài đặt ứng dụng.";
        private const string SearchHint = "Đang quét mặt phẳng\nLia chậm qua sàn, mặt bàn hoặc tường có chi tiết.";
        private const string FoundHint = "Đã nhận mặt phẳng\nNhìn thẳng và giữ yên để vào VR.";
        private const string LostHint = "Mất định vị · Dừng lại\nHướng camera về vùng đã quét.";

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
                var view = _views[i] = new GameObject("Room camera", typeof(RectTransform)).AddComponent<RawImage>();
                view.rectTransform.SetParent(_cover.transform, false);
                view.rectTransform.anchorMin = view.rectTransform.anchorMax = new Vector2(.25f + i * .5f, .60f);
                view.uvRect = new Rect(0, 1, 1, -1);
                view.raycastTarget = false;
                view.enabled = false;
                var label = _eyes[i] = new GameObject("Status", typeof(RectTransform)).AddComponent<Text>();
                var rect = label.rectTransform;
                rect.SetParent(_cover.transform, false);
                rect.anchorMin = new Vector2(i * .5f + .035f, .025f);
                rect.anchorMax = new Vector2(i * .5f + .465f, .19f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                label.font = font;
                label.alignment = TextAnchor.MiddleCenter;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 16;
                label.resizeTextMaxSize = 48;
            }
            Show("Đang mở camera…");
        }

        private bool RefreshPreview(float now)
        {
            if (now - _lastImage > .45f) _views[0].enabled = _views[1].enabled = false;
            if (now < _nextUpdate) return false;
            _nextUpdate = now + 1f / 20f;
            int count = _source.Call<int>("updatePreview");
            if (count < 0) return false;
            // Bộ đệm do Java giữ suốt phiên. Dùng chung một texture cho hai mắt.
            _pixels ??= _source.Call<AndroidJavaObject>("pixels");
            var bytes = AndroidJNI.GetDirectByteBuffer(_pixels.GetRawObject());
            if (!_texture)
            {
                int width = _source.Call<int>("previewWidth");
                int height = bytes.Length / (4 * width);
                _texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                _texture.wrapMode = TextureWrapMode.Clamp;
                float scale = Mathf.Min(Screen.width * .49f / width, Screen.height * .78f / height);
                foreach (var view in _views)
                {
                    view.texture = _texture;
                    view.rectTransform.sizeDelta = new Vector2(width, height) * scale;
                }
                Debug.Log($"[Room] Camera {width}x{height}");
            }
            _texture.LoadRawTextureData(bytes);
            _texture.Apply(false, false);
            _lastImage = now;
            _views[0].enabled = _views[1].enabled = true;
            return count > 0;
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
                bool valid = TryConvert(_source.Call<float[]>("read"), out sample);
                if (_tracked && valid && !_cover.activeSelf) return true;
                float now = Time.unscaledTime;
                bool visible = RefreshPreview(now);
                if (!_tracked)
                {
                    bool detected = _scan.Detected;
                    bool ready = _scan.Ready(now, valid, sample.rotation, visible);
                    if (!detected && _scan.Detected) Debug.Log("[Room] Plane visible");
                    if (!ready)
                    {
                        Show(_scan.Detected ? FoundHint : SearchHint);
                        return false;
                    }
                }
                else if (!valid)
                {
                    _recoveredAt = -1;
                    Show(LostHint);
                    return false;
                }
                else
                {
                    if (_recoveredAt < 0) _recoveredAt = now;
                    if (now - _recoveredAt < .6f)
                    {
                        Show("Đã tìm lại mốc · Giữ yên");
                        return false;
                    }
                }
                Debug.Log("[Room] Enter VR");
                _tracked = true;
                _cover.SetActive(false);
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
            _views[0].enabled = _views[1].enabled = false;
            Debug.LogException(error);
            Show("Không thể mở ARCore. Kiểm tra camera và\nDịch vụ Google Play cho AR rồi mở lại ứng dụng.");
        }

        private void OnApplicationPause(bool paused)
        {
            if (_paused == paused) return;
            _paused = paused;
            if (paused)
            {
                _views[0].enabled = _views[1].enabled = false;
                _scan.Ready(0, false, Quaternion.identity, false);
                _recoveredAt = -1;
                Show(_tracked ? LostHint : SearchHint);
            }
            if (_source == null || _failed) return;
            try { _source.Call(paused ? "pause" : "resume"); }
            catch (AndroidJavaException error) { Fail(error); }
        }

        private void OnDestroy()
        {
            if (_texture) Destroy(_texture);
            _pixels?.Dispose();
            if (_source == null) return;
            try { _source.Call("close"); }
            finally { _source.Dispose(); }
        }
#endif
    }
}
