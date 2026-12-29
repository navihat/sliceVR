using SliceVR.Core;
using SliceVR.UI;
using SliceVR.XR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SliceVR.Sandbox
{
    /// <summary>Điểm lắp các bản thử riêng của Duy, không gắn tự động vào Main.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class DuySandbox : MonoBehaviour
    {
        private const string SandboxPath = "Assets/Scenes/Sandbox/Duy.unity";
        [SerializeField] private ControlPanelController _labPrefab;
        [SerializeField] private bool _toolsOnly;
        private Transform _graph;
        private TrackingRecorder _recorder;
        private StereoControl _stereo;
        private GazePointer _pointer;
        private GraphGazePanel _panel;
        private ExhibitControls _exhibit;
        private VRControlsRouter _router;
        private ControlPanelController _lab;
        private VRControlsSettingsUI _settings;
        private DuyCalibration _calibration;
        private GameObject _graphContainer;
        private Transform _uiOrigin;
        private TextMesh[] _axisLabels;
        private DuyRoomBox _roomBox;
        private DuyRoomStatusView _roomStatus;
        private Camera _roomLeft, _roomRight;
        private const string DistanceKey = "SliceVR.Duy.Room.BoxCm";
        private GraphBoxManipulator _box;
        private bool _measurementBusy;
        private StereoHeadTracker _tracker;
        private VRParkShortcutBridge _shortcuts;
        private float _centerAt;
        private float _centerErrorUntil;
        private readonly DoubleTapDetector _doubleTap = new DoubleTapDetector();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= Connect;
            SceneManager.sceneLoaded += Connect;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                Connect(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
        }

        private static void Connect(Scene scene, LoadSceneMode mode)
        {
            if (scene.path == "Assets/Scenes/Sandbox/VR_ControlsSettingsTest.unity")
            {
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent<VRControlsSettingsUI>(out var ui))
                        Ensure<DuyCalibration>(ui.gameObject);
                return;
            }
            if (scene.path != SandboxPath) return;
            GameObject rig = null;
            Transform graph = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Graph") graph = root.transform;
                if (root.name == "Rig") rig = root;
            }
            if (!graph || !rig)
            {
                Debug.LogError("Thiếu Graph hoặc Rig ở cấp gốc của sandbox Duy.");
                return;
            }
            Ensure<DuySandbox>(rig)._graph = graph;
        }

        private static T Ensure<T>(GameObject owner) where T : Component =>
            owner.TryGetComponent(out T component) ? component : owner.AddComponent<T>();

        private void Start()
        {
            if (!_graph) return;
            var left = transform.Find("LeftEye");
            var right = transform.Find("RightEye");
            if (!left || !right || !left.TryGetComponent(out Camera l) || !right.TryGetComponent(out Camera r))
            {
                Debug.LogError("Cần hai camera Rig/LeftEye và Rig/RightEye để chạy sandbox Duy.");
                return;
            }

            var router = VRControlsRouter.GetOrCreateForScene(gameObject.scene);
            _router = router;
            _stereo = Ensure<StereoControl>(gameObject);
            _stereo.Bind(l, r);
            _roomLeft = l;
            _roomRight = r;
            _pointer = Ensure<GazePointer>(gameObject);
            _pointer.BindInput(router);
            Ensure<GazeCursor>(gameObject);
            _recorder = Ensure<TrackingRecorder>(gameObject);

            var container = new GameObject("GraphBoxContainer");
            _graphContainer = container;
            SceneManager.MoveGameObjectToScene(container, gameObject.scene);
            container.transform.position = transform.position + new Vector3(0, .08f, 1.9f);
            _graph.SetParent(container.transform, false);
            _graph.localPosition = Vector3.zero;
            _graph.localScale = Vector3.one * .098f;
            container.AddComponent<GraphBoxWireframe>();
            var box = container.AddComponent<GraphBoxManipulator>();
            _box = box;
            box.BindEyes(left, right);
            _tracker = GetComponent<StereoHeadTracker>();
            _tracker.EnableNeutralPose();
            // Gốc riêng chỉ nhận dịch chuyển của tâm hai mắt. Nếu làm con của Rig,
            // bảng sẽ quay cùng tia nhìn và người dùng không thể nhìn tới các nút bên cạnh.
            var ui = new GameObject("Duy UI");
            SceneManager.MoveGameObjectToScene(ui, gameObject.scene);
            _uiOrigin = ui.transform;
            _uiOrigin.position = transform.position;
            if (!_toolsOnly) ConnectLab(box, _tracker);

            var panel = new GameObject("Graph Gaze Panel", typeof(RectTransform));
            panel.transform.SetParent(_uiOrigin, false);
            _panel = panel.AddComponent<GraphGazePanel>();
            _panel.Build(transform.position, _pointer, _lab != null);
            var menu = new GameObject("Exhibit Controls", typeof(RectTransform));
            menu.transform.SetParent(_uiOrigin, false);
            _exhibit = menu.AddComponent<ExhibitControls>();
            _exhibit.Build(_pointer, _router, _panel, _lab);
            if (_tracker.RoomEnabled) EnableRoomView();
            _panel.Calibration.Select.AddListener(OpenCalibration);
            _panel.TargetAt(0).Select.AddListener(() => box.StepYaw(-1));
            _panel.TargetAt(1).Select.AddListener(() => box.StepPitch(-1));
            _panel.TargetAt(2).Select.AddListener(box.ResetTransform);
            _panel.TargetAt(3).Select.AddListener(() => box.StepPitch(1));
            _panel.TargetAt(4).Select.AddListener(() => box.StepYaw(1));
            _panel.TargetAt(0).Run.AddListener(box.RunLeft);
            _panel.TargetAt(1).Run.AddListener(box.RunUp);
            _panel.TargetAt(3).Run.AddListener(box.RunDown);
            _panel.TargetAt(4).Run.AddListener(box.RunRight);
            _panel.TargetAt(10).Select.AddListener(() => box.AdjustScale(-.1f));
            _panel.TargetAt(11).Select.AddListener(() => box.AdjustScale(.1f));
            _panel.TargetAt(5).Select.AddListener(_recorder.ChangeTrial);
            _panel.TargetAt(6).Select.AddListener(_recorder.Toggle);
            _panel.TargetAt(7).Select.AddListener(() =>
            {
                if (_lab) _lab.OnStereoToggled();
                else _stereo.SetStereo(!_stereo.StereoEnabled);
            });
            _panel.TargetAt(8).Select.AddListener(() => _pointer.SmoothingEnabled = !_pointer.SmoothingEnabled);
            _panel.TargetAt(9).Select.AddListener(RequestCenter);
            _panel.Rescue.Select.AddListener(RequestCenter);

            var shortcuts = Ensure<VRParkShortcutBridge>(gameObject);
            _shortcuts = shortcuts;
            shortcuts.Bind(box);
            if (_lab)
            {
                shortcuts.OnSliceStep.AddListener(_lab.OnSliceStepped);
                shortcuts.OnModelRotateStep.AddListener(_lab.OnRotateStepped);
                shortcuts.OnC.AddListener(_lab.CycleAxis);
            }
            else shortcuts.BoxMode = true;
            shortcuts.OnD.AddListener(CenterNow);
        }

        public void EnableRoomView()
        {
            if (_axisLabels != null) return;
            _axisLabels = _graph.GetComponentsInChildren<TextMesh>(true);
            _roomBox = new DuyRoomBox(_box, _graph);
            _exhibit.RoomView = true;
            int cm = _tracker.RoomEnabled ? PlayerPrefs.GetInt(DistanceKey, RoomPoseSpace.DefaultBoxCm)
                : RoomPoseSpace.DefaultBoxCm;
            cm = RoomPoseSpace.ClampBoxCm(cm);
            ApplyPlacement(cm);
            _exhibit.BuildPlacement(cm, TryPlaceBox);
            _tracker.RoomCentered += CenterPanels;
            _roomStatus = new DuyRoomStatusView(transform, _graph, _roomLeft, _roomRight);
        }

        private bool TryPlaceBox(int cm)
        {
            if (!CanCenter || !_exhibit.RoomView || _centerAt > 0 || _exhibit.Hidden) return false;
            if (!_roomBox.CanPlace(cm, _roomLeft, _roomRight)) return false;
            ApplyPlacement(cm);
            if (_tracker.RoomEnabled)
            {
                PlayerPrefs.SetInt(DistanceKey, cm);
                PlayerPrefs.Save();
            }
            return true;
        }

        private void ApplyPlacement(int cm)
        {
            _roomBox.Place(cm);
            _tracker.RecordRoomPlacement(cm);
            _roomStatus?.Refresh();
        }

        private void CenterPanels()
        {
            _uiOrigin.rotation = Quaternion.identity;
            _exhibit.RoomView = _tracker.RoomEnabled;
            _roomBox.Refresh();
            _roomStatus.Reset();
            Physics.SyncTransforms();
        }

        private void OnDestroy()
        {
            if (_tracker) _tracker.RoomCentered -= CenterPanels;
        }

        private void ReadDoubleTap(float now)
        {
            var touch = Touchscreen.current?.primaryTouch;
            if (touch == null || !CanCenter || touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                _doubleTap.Reset();
                return;
            }
            if (_doubleTap.Sample(touch.press.isPressed, now)) CenterNow();
        }

        private bool CanCenter => !_recorder.Busy && !_router.SettingsModalOpen &&
            !_tracker.RoomBlocked && !_tracker.IsRecentering && !_stereo.IsSwitching && Time.timeScale > 0f;

        private void RequestCenter()
        {
            if (!CanCenter || _centerAt > 0f) return;
            // Tab/Chọn không buộc người dùng phải quay đầu về nút.
            if (_pointer.TabTarget != null) { CenterNow(); return; }
            _centerAt = Time.unscaledTime + 2f;
            _doubleTap.Reset();
            _pointer.enabled = false;
            _shortcuts.enabled = false;
        }

        private void CenterNow()
        {
            if (!CanCenter) return;
            _centerErrorUntil = _tracker.TryCenterNeutralPose() ? 0 : Time.unscaledTime + 2f;
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            _doubleTap.Reset();
            if (_centerAt <= 0f) return;
            _centerAt = 0;
            _pointer.enabled = true;
            _shortcuts.enabled = true;
        }

        private void UpdateCenter()
        {
            float now = Time.unscaledTime;
            if (_centerAt > 0f)
            {
                if (now >= _centerAt || !CanCenter)
                {
                    _centerAt = 0;
                    _pointer.enabled = true;
                    _shortcuts.enabled = true;
                    CenterNow();
                }
            }
            else if (_pointer.Mode == InteractionMode.Combined) ReadDoubleTap(now);
            else _doubleTap.Reset();
            string message = _centerAt > now ? (_centerAt - now > 1f ? "Nhìn thẳng · 2" : "Giữ yên · 1")
                : _centerErrorUntil > now ? "Dựng máy và thử lại"
                : _tracker.WaitingForNeutral ? "Giữ máy ngang, nhìn thẳng"
                : null;
            // Đứng phía sau hộp là tư thế hợp lệ. Tránh đưa nút cứu hộ vào giữa đồ thị.
            _panel.ShowCenterHint(transform, CanCenter && !_exhibit.RoomView, message, _pointer);
        }

        private void OpenCalibration()
        {
            if (_recorder.Busy || _router.SettingsModalOpen) return;
            if (!_settings)
            {
                // Lưu hoặc đóng chỉ kết thúc phiên hiệu chỉnh tại chỗ.
                var owner = new GameObject("Duy Controls Settings");
                owner.transform.SetParent(_uiOrigin, false);
                _settings = owner.AddComponent<VRControlsSettingsUI>();
                _calibration = owner.AddComponent<DuyCalibration>();
            }
            SetLabVisible(false);
            _doubleTap.Reset();
            _settings.gameObject.SetActive(true);
            _calibration.OpenInSandbox(_settings, _pointer);
        }

        private void SetLabVisible(bool visible)
        {
            _exhibit.gameObject.SetActive(visible);
            _panel.gameObject.SetActive(visible);
            _graphContainer.SetActive(visible);
            if (_lab) _lab.gameObject.SetActive(visible);
        }

        private void ConnectLab(GraphBoxManipulator box, IViewRecenter view)
        {
#if UNITY_EDITOR
            if (!_labPrefab)
                _labPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Project/UI/Prefabs/LabControlRig.prefab")?.GetComponent<ControlPanelController>();
#endif
            if (!_labPrefab) return;
            _lab = Instantiate(_labPrefab, transform.position, Quaternion.identity, _uiOrigin);
            _lab.RecenterRequest = RequestCenter;
            var follower = _lab.GetComponent<UIViewFollower>();
            if (follower)
            {
                follower.FollowEnabled = false;
                follower.enabled = false;
            }
            var backend = _graph.gameObject.AddComponent<DuyLabBackend>();
            backend.Bind(_graph, box, _stereo, view);
            _lab.BindBackend(backend);
            box.YawChanged += _lab.SyncModelYaw;
            _lab.SetSurfaceOptionsAvailable(false);
        }

        private void LateUpdate()
        {
            if (!_panel) return;
            // Khóa lệnh khi đang chờ nhả nút, nhưng bảng vẫn theo tâm mắt và nhãn vẫn đọc được.
            if (_axisLabels != null)
            {
                if (_roomBox.Observe(transform, _tracker.RoomLive))
                {
                    _roomStatus.SetViewed(_roomBox.Viewed);
                    _tracker.RecordRoomSides(_roomBox.Viewed);
                }
                _roomStatus.Show(_tracker, _stereo.SingleScreen, _roomBox);
                foreach (var label in _axisLabels)
                    if (label) label.transform.rotation = transform.rotation;
                if (_tracker.RoomBlocked) _uiOrigin.position = transform.position;
            }
            if (_tracker.RoomBlocked)
            {
                _doubleTap.Reset();
                if (_centerAt > 0f)
                {
                    _centerAt = 0;
                    _pointer.enabled = _shortcuts.enabled = true;
                }
                return;
            }
            // Sau Update của StereoHeadTracker, trước LateUpdate của GazePointer.
            // Cập nhật cả khi bảng ẩn hoặc đang gán nút để tránh nhảy vị trí khi mở lại.
            if (!_uiOrigin.position.Equals(transform.position))
            {
                _uiOrigin.position = transform.position;
                // GazeButton dùng Collider.Raycast ngay trong khung hình này.
                if (_lab && _lab.isActiveAndEnabled && _pointer.Mode != InteractionMode.ControllerOnly)
                    Physics.SyncTransforms();
            }
            if (_pointer.Mode == InteractionMode.ControllerOnly && !_exhibit.HasController)
                _exhibit.SelectMode(InteractionMode.Combined);
            if (_settings && _settings.gameObject.activeSelf)
            {
                if (_settings.IsOpen) return;
                _settings.gameObject.SetActive(false);
                SetLabVisible(true);
            }
            UpdateCenter();
            if (_measurementBusy != _recorder.Busy)
            {
                _measurementBusy = _recorder.Busy;
                _panel.TargetAt(9).enabled = !_measurementBusy;
                _panel.Calibration.enabled = !_measurementBusy;
                if (_lab) _lab.SetRecenterAvailable(!_measurementBusy);
            }
            _panel.SetRotationMode(_router.ActiveProfile.rotationMode == RotationMode.Smooth);
            _panel.ShowFocus(_pointer, _pointer.Mode != InteractionMode.GazeOnly && _router.Current.SelectHeld);
            _panel.ShowTools(_recorder.Mode == TrackingRecorder.Trial.Drift ? "Trôi 120 s" : "Rung 30 s",
                _recorder.Recording ? "Dừng" : "Ghi CSV", _stereo.StereoEnabled ? "Stereo bật" : "Stereo tắt",
                _pointer.SmoothingEnabled ? "Lọc bật" : "Lọc tắt", _recorder.Status);
        }
    }
}
