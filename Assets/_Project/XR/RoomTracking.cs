using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_ANDROID
using UnityEngine.Android;
using UnityEngine.UI;
#endif

namespace SliceVR.XR
{
    // Chỉ bản thử Room gọi dịch vụ camera Android. Mọi vị trí đều tính bằng mét so với cùng một anchor.
    [DefaultExecutionOrder(150)]
    public sealed class RoomTracking : MonoBehaviour
    {
#if UNITY_ANDROID
        private GazePointer _pointer;
        private SliceVR.Core.IGazeTarget _focus;
        private bool _controller;
        private bool _downArmed;
        private bool _permissionMissing;
        private bool CameraUnavailable => _failed || _permissionMissing;
        private StereoControl _display;
        private bool _single;
        private float _nextDiagnostic;
        private string _lastDiagnostic;
        private bool _selected;
        private float _progress;
        private float _nextPermissionCheck;
        private float _releaseAt;
        private readonly RoomSession _session = new RoomSession();
        private readonly float[] _values = new float[7];
        private AndroidJavaObject _activity;
        private AndroidJavaObject _buffer;
        private RoomPoseSpace _space;
        private RoomTrace _trace;
        private bool _prefer60;
        private float _started;
        private float _downSince = -1;
        private Pose _sample;
        private bool _ready;
        private bool _valid;
        private bool _fallback;
        private bool _waitRelease = true;
        private RoomSession.Phase _previous;
        private bool _calibrated;
        private long _timestamp;
        public bool UsingImu => _session.State == RoomSession.Phase.Fallback;
        public bool Live => _session.State == RoomSession.Phase.Live;
        public bool Blocked => !UsingImu && (!Live || _waitRelease);
        public bool Transition => _ready || _fallback;
        public bool CanCenter => !Blocked && _valid;
        public Pose Rig => _space.ToRig(_sample);
        private AndroidJavaObject _source;
        private AndroidJavaObject _pixels;
        private Texture2D _texture;
        private readonly RawImage[] _views = new RawImage[2];
        private float _lastImage = float.NegativeInfinity;
        private float _nextUpdate;
        private readonly Text[] _eyes = new Text[2];
        private GameObject _cover;
        private bool _paused;
        private bool _failed;
        private bool _requested;
        private const string PermissionHint = "Cần quyền camera để định vị.\nCho phép camera trong cài đặt ứng dụng.";
        private const string SearchHint = "Đang định vị 6DoF\nDịch máy chậm sang hai bên, hướng tới vật có chi tiết.";
        private const string FoundHint = "Đã nhận mặt phẳng\nNhìn thẳng và giữ yên để vào VR.";
        private const string LostHint = "Mất định vị · Dừng lại\nHướng camera về vùng đã quét.";

        private void Awake()
        {
            _display = GetComponent<StereoControl>();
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
            _started = Time.unscaledTime;
            Show("Đang mở camera…");
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            _activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = _activity.Call<AndroidJavaObject>("getIntent");
            _prefer60 = intent.Call<int>("getIntExtra", "slicevrCameraHz", 0) == 60;
            var path = Path.Combine(Application.persistentDataPath, "Room");
            RoomPoseSpace.Profile profile = null;
            try
            {
                string file = Path.Combine(path, "profile.json");
                if (File.Exists(file)) profile = JsonUtility.FromJson<RoomPoseSpace.Profile>(File.ReadAllText(file));
            }
            catch (System.Exception) { Debug.LogWarning("[Room] Không đọc được hồ sơ tâm mắt."); }
            _calibrated = profile?.Valid == true;
            _space = new RoomPoseSpace(profile);
            Debug.Log(_calibrated ? "[Room] Đã bù tâm mắt" : "[Room] Chưa hiệu chuẩn, dùng tâm camera");
            if (intent.Call<int>("getIntExtra", "slicevrRoomTrial", 0) == 1)
            {
                _trace = RoomTrace.Open(path, _calibrated ? profile : null);
                _pointer = GetComponent<GazePointer>();
                if (_pointer) _pointer.Selected += OnSelected;
            }
            if (intent.Call<int>("getIntExtra", "slicevrGrid", 0) == 1) ShowGrid();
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

        private const string ExitHint = "\nNhìn ngang rồi cúi 60° trong 2 s để dùng 3DoF (chỉ xoay)";
        private void Show(string message)
        {
            if (!_cover.activeSelf) _cover.SetActive(true);
            if (_eyes[0].text != message) _eyes[0].text = _eyes[1].text = message;
        }


        private float _gridUntil;
        private GameObject _grid;

        private void ShowGrid()
        {
            _gridUntil = _started + 12f;
            _grid = new GameObject("Lưới kiểm tra", typeof(RectTransform));
            _grid.transform.SetParent(_cover.transform, false);
            float step = Mathf.Min(Screen.width / 20f, Screen.height / 10f);
            for (int eye = -1; eye <= 1; eye += 2)
                for (int i = -5; i <= 5; i++)
                    for (int axis = 0; axis < 2; axis++)
                    {
                        var line = new GameObject("Grid", typeof(RectTransform)).AddComponent<Image>();
                        line.rectTransform.SetParent(_grid.transform, false);
                        line.rectTransform.sizeDelta = axis == 0 ? new Vector2(step * 10, 2) : new Vector2(2, step * 10);
                        line.rectTransform.anchoredPosition = Vector2.right * (eye * Screen.width * .25f)
                            + (axis == 0 ? Vector2.up : Vector2.right) * (i * step);
                        line.color = i == 0 ? Color.cyan : Color.white;
                    }
        }

        private bool OpenCamera(float now)
        {
            if (_source != null && now < _nextPermissionCheck) return true;
            _nextPermissionCheck = now + 1f;
            _permissionMissing = !Permission.HasUserAuthorizedPermission(Permission.Camera);
            if (_permissionMissing)
            {
                if (_source != null)
                {
                    Fail("Đã mất quyền camera.");
                    return false;
                }
                Show(PermissionHint + ExitHint);
                if (!_requested)
                {
                    _requested = true;
                    Permission.RequestUserPermission(Permission.Camera);
                }
                return false;
            }
            if (_source != null) return true;
            using var bridge = new AndroidJavaClass("vn.slicevr.tracking.RoomPose");
            int status = bridge.CallStatic<int>("availability", _activity);
            if (status == 0 && now - _started < 20f) return false;
            if (status != 1)
            {
                Fail("Cần cài hoặc cập nhật Dịch vụ Google Play cho AR.");
                return false;
            }
            _source = new AndroidJavaObject("vn.slicevr.tracking.RoomPose", _activity,
                Screen.width, Screen.height, _prefer60);
            _buffer = _source.Call<AndroidJavaObject>("poseBuffer");
            string config = _source.Call<string>("configuration");
            Debug.Log("[Room] " + config);
            _trace?.Event(config);
            return true;
        }

        public void Poll(Quaternion imu)
        {
            if (_paused || UsingImu) return;
            float now = Time.unscaledTime;
            if (_grid)
            {
                if (now < _gridUntil) return;
                Destroy(_grid);
            }
            if (_display && _display.SingleScreen != _single)
            {
                _single = _display.SingleScreen;
                _views[1].gameObject.SetActive(!_single);
                _eyes[1].gameObject.SetActive(!_single);
                _views[0].rectTransform.anchorMin = _views[0].rectTransform.anchorMax =
                    new Vector2(_single ? .5f : .25f, .60f);
                _eyes[0].rectTransform.anchorMax = new Vector2(_single ? .965f : .465f, .19f);
            }
            if (_cover.activeSelf && CameraUnavailable)
            {
                float tilt = (imu * Vector3.forward).y;
                if (Quaternion.Dot(imu, imu) > .5f && Mathf.Abs(tilt) < .35f) _downArmed = true;
                bool down = _downArmed && tilt < -.76f && tilt > -.98f;
                if (!down) _downSince = -1;
                else if (_downSince < 0) _downSince = now;
                bool confirmed = (_downSince >= 0 && now - _downSince >= 2) ||
                    (_failed && Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true);
                _fallback = confirmed && (_failed || !Permission.HasUserAuthorizedPermission(Permission.Camera));
            }
            if (_failed || _fallback) return;
            try
            {
                if (!OpenCamera(now)) return;
                _timestamp = _source.Call<long>("read");
                if (_timestamp < 0)
                {
                    Fail("Mốc phòng đã hết hiệu lực. Mở lại Room để quét mới.");
                    return;
                }
                if (_timestamp > 0)
                {
                    var bytes = AndroidJNI.GetDirectByteBuffer(_buffer.GetRawObject());
                    bytes.Reinterpret<float>(1).CopyTo(_values);
                }
                _valid = _timestamp > 0 && RoomPoseSpace.TryConvert(_values, out _sample);
                bool preview = _session.State != RoomSession.Phase.Live;
                bool plane = preview && RefreshPreview(now);
                bool detected = _session.PlaneFound;
                if (_session.NeedsOrigin && now >= _nextDiagnostic)
                {
                    _nextDiagnostic = now + 1f;
                    string status = _valid ? "TRACKING" : _timestamp > 0 ? "INVALID_POSE" : _source.Call<string>("reason");
                    if (_lastDiagnostic != status) Debug.Log($"[Room] Scan {status}");
                    _lastDiagnostic = status;
                }
                _ready = _session.Step(now, _valid, _sample, plane);
                if (!detected && _session.PlaneFound) Debug.Log("[Room] Đã nhận mặt phẳng");
                var state = _session.State;
                if (state != _previous)
                {
                    string reason = _source.Call<string>("reason");
                    string message = $"{state} {reason} Δm={_session.JumpMeters:F3} Δ°={_session.JumpDegrees:F1}";
                    Debug.Log("[Room] " + message);
                    _trace?.Event(message);
                    _previous = state;
                }
                _trace?.Frame(now, _timestamp, state, _valid, _sample, _space, _activity);
                if (state == RoomSession.Phase.Live)
                {
                    if (_waitRelease)
                    {
                        var router = VRControlsRouter.Instance;
                        var frame = router ? router.Current : default;
                        if (frame.SelectHeld || frame.TabHeld || frame.RecenterHeld || frame.RotateRaw != Vector2.zero ||
                            (router && !router.Adapter.AreAllControllerButtonsReleased()) ||
                            Touchscreen.current?.primaryTouch.press.isPressed == true)
                            _releaseAt = now + .35f;
                        _waitRelease = now < _releaseAt;
                    }
                    return;
                }
                _waitRelease = true;
                _releaseAt = now + .35f;
                switch (state)
                {
                    case RoomSession.Phase.Scan:
                        Show(_session.PlaneFound ? FoundHint : _valid
                            ? "Đã có mốc 6DoF · Chưa thấy mặt phẳng\nNhìn ngang và giữ yên để vào."
                            : _lastDiagnostic == "INSUFFICIENT_LIGHT" ? "Thiếu sáng · Hướng máy về vùng sáng hơn."
                            : SearchHint);
                        break;
                    case RoomSession.Phase.Confirm:
                        Show("Đã tìm lại mốc · Dừng và ngẩng 15–35°\nGiữ 1,5 s để tiếp tục tại vị trí mới.");
                        break;
                    case RoomSession.Phase.Level:
                        Show("Nhìn ngang và giữ yên để tiếp tục.");
                        break;
                    default:
                        Show(_valid ? "Đã tìm lại mốc · Giữ yên" : LostHint);
                        break;
                }
            }
            catch (AndroidJavaException error)
            {
                Debug.LogException(error);
                Fail("Không mở được ARCore. Kiểm tra dịch vụ AR và camera.");
            }
        }

        private void OnSelected(SliceVR.Core.IGazeTarget target)
        {
            _selected = true;
            if (target is Component item) _trace?.Event($"select {item.name} blocked={Blocked}");
        }

        private void LateUpdate()
        {
            if (_trace == null || !_pointer || UsingImu) return;
            var router = VRControlsRouter.Instance;
            if (!router) return;
            var frame = router.Current;
            if (_controller != frame.IsControllerConnected)
            {
                _controller = frame.IsControllerConnected;
                _trace.Event(_controller ? "controller_connected" : "controller_disconnected");
            }
            if (frame.SelectDown || frame.TabDown || frame.RecenterDown)
                _trace.Event($"input select={frame.SelectDown} tab={frame.TabDown} center={frame.RecenterDown} blocked={Blocked}");
            if (_focus != null && _pointer.Focus != _focus && _progress > 0 && _progress < 1 && !_selected)
                _trace.Event("cancel_dwell");
            _selected = false;
            _focus = _pointer.Focus;
            _progress = _pointer.Progress;
        }

        public bool Center()
        {
            if (!CanCenter || !_space.Center(_sample)) return false;
            Debug.Log("[Room] Đã nhận lệnh căn lại gốc và hướng.");
            _trace?.Event("recenter");
            return true;
        }

        public bool Commit(out bool reset)
        {
            reset = false;
            if (_paused) return false;
            if (_fallback)
            {
                _fallback = false;
                bool unavailable = _failed || !Permission.HasUserAuthorizedPermission(Permission.Camera);
                if (!_session.TryFallback(unavailable, true)) return false;
                Debug.LogWarning("[Room] 3DoF · Không có camera hoặc dịch vụ AR, chỉ theo dõi góc.");
                _trace?.Event("fallback");
                CloseCamera();
                reset = true;
            }
            else
            {
                if (!_ready || !_valid) return false;
                // Java giữ nguyên anchor suốt phiên. Kể cả sau xác nhận, giữ nguyên gốc
                // để đồ thị không tự nhảy về trước mắt khi đang đi vòng.
                reset = _session.NeedsOrigin;
                if (reset && !_space.Center(_sample)) return false;
                _session.Commit(_sample);
                Debug.Log(reset ? "[Room] 6DoF · Đã đặt gốc" : "[Room] 6DoF · Giữ gốc sau tìm lại mốc");
                _trace?.Event(reset ? "origin" : "resume");
            }
            _ready = _fallback = false;
            _downArmed = false;
            _cover.SetActive(false);
            return true;
        }

        private void Fail(string message)
        {
            _failed = true;
            _ready = _valid = false;
            _session.Interrupt(Time.unscaledTime);
            _views[0].enabled = _views[1].enabled = false;
            Show(message + "\nChạm để dùng 3DoF." + ExitHint);
            _trace?.Event("failure");
            CloseCamera();
        }

        private void OnApplicationPause(bool paused)
        {
            if (_paused == paused || UsingImu) return;
            _paused = paused;
            _nextPermissionCheck = 0;
            _trace?.Event(paused ? "pause" : "foreground");
            if (paused)
            {
                _views[0].enabled = _views[1].enabled = false;
                _session.Interrupt(Time.unscaledTime);
                _ready = _valid = _downArmed = _fallback = false;
                _downSince = -1;
                if (!_failed) Show(LostHint + ExitHint);
            }
            if (_source == null) return;
            try { _source.Call(paused ? "pause" : "resume"); }
            catch (AndroidJavaException) { Fail("Phiên định vị đã dừng."); }
        }

        private void CloseCamera()
        {
            _buffer?.Dispose();
            _buffer = null;
            _pixels?.Dispose();
            _pixels = null;
            if (_source == null) return;
            try { _source.Call("close"); }
            catch (AndroidJavaException e) { Debug.LogException(e); }
            finally { _source.Dispose(); _source = null; }
        }

        private void OnDestroy()
        {
            if (_pointer) _pointer.Selected -= OnSelected;
            if (_texture) Destroy(_texture);
            CloseCamera();
            _trace?.Dispose();
            _activity?.Dispose();
        }
#endif
    }
}
