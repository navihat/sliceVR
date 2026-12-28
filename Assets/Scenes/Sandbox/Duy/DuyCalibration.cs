using SliceVR.UI;
using SliceVR.XR;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SliceVR.Sandbox
{
    // The settings scene has a single 2D camera. Keep it intact and switch views locally.
    [DefaultExecutionOrder(20)]
    [DisallowMultipleComponent]
    public sealed class DuyCalibration : MonoBehaviour
    {
        private VRControlsSettingsUI _settings;
        private CalibrationPanel _panel;
        private GazePointer _sandboxPointer;
        private Transform _head;
        private Camera _phone;
        private bool _cameraEnabled;
        private bool _sensorWasEnabled;
        private bool _compensate;
        private AttitudeSensor _sensor;
        private Quaternion _home;
        private bool _centered;
        private Vector2 _look;
        private float _ignoreUntil;
        private int _previousRate;
        private int _previousSleep;

        private void Start()
        {
            if (_sandboxPointer) return;
            _settings = GetComponent<VRControlsSettingsUI>();
            _phone = Camera.main;
            _settings.VrAvailable = true;
            _settings.ShowVr(true);
        }

        // Trong Duy, dùng luôn Rig đang theo dõi đầu, không tạo thêm camera hoặc đổi mốc nhìn.
        public void OpenInSandbox(VRControlsSettingsUI settings, GazePointer pointer)
        {
            _settings = settings;
            _sandboxPointer = pointer;
            _settings.Open();
            _settings.VrAvailable = true;
            _settings.ShowVr(true);
            if (!_panel) CreatePanel(pointer);
            _panel.transform.position = pointer.transform.position + transform.forward * 1.65f;
            _panel.ShowBindings();
            SetSandboxView(true);
        }

        private void SetSandboxView(bool show)
        {
            _panel.gameObject.SetActive(show);
            _sandboxPointer.CalibrationInput = show ? ReadShortcuts : null;
            _ignoreUntil = Time.unscaledTime + .4f;
        }

        private void CreateViews()
        {
            _head = new GameObject("Calibration Rig").transform;
            _head.SetParent(transform, false);
            _head.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            CreateEye("LeftEye", 0, -.032f);
            CreateEye("RightEye", .5f, .032f);
            var pointer = _head.gameObject.AddComponent<GazePointer>();
            pointer.CalibrationInput = ReadShortcuts;
            _head.gameObject.AddComponent<GazeCursor>();
            CreatePanel(pointer);
        }

        private void CreatePanel(GazePointer pointer)
        {
            _panel = new GameObject("Calibration Panel", typeof(RectTransform)).AddComponent<CalibrationPanel>();
            _panel.transform.SetParent(transform, false);
            _panel.Build(_settings, pointer);
        }

        private void CreateEye(string name, float x, float offset)
        {
            var eye = new GameObject(name).AddComponent<Camera>();
            eye.transform.SetParent(_head, false);
            eye.transform.localPosition = new Vector3(offset, 0, 0);
            eye.rect = new Rect(x, 0, .5f, 1);
            eye.fieldOfView = 76;
            eye.nearClipPlane = .05f;
            eye.farClipPlane = 10;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color32(8, 16, 29, 255);
        }

        private void Enter()
        {
            if (!_head) CreateViews();
            _cameraEnabled = _phone && _phone.enabled;
            if (_phone) _phone.enabled = false;
            _previousRate = Application.targetFrameRate;
            _previousSleep = Screen.sleepTimeout;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            _head.gameObject.SetActive(true);
            _panel.gameObject.SetActive(true);
            _head.rotation = Quaternion.identity;
            _centered = false;
            _look = Vector2.zero;
            _ignoreUntil = Time.unscaledTime + .4f;
            _sensor = AttitudeSensor.current;
            if (_sensor == null) return;
            _sensorWasEnabled = _sensor.enabled;
            _compensate = InputSystem.settings.compensateForScreenOrientation;
            InputSystem.settings.compensateForScreenOrientation = false;
            if (!_sensorWasEnabled) InputSystem.EnableDevice(_sensor);
        }

        private void Exit()
        {
            if (!_head || !_head.gameObject.activeSelf) return;
            _panel.gameObject.SetActive(false);
            _head.gameObject.SetActive(false);
            if (_phone) _phone.enabled = _cameraEnabled;
            Application.targetFrameRate = _previousRate;
            Screen.sleepTimeout = _previousSleep;
            if (_sensor == null) return;
            if (!_sensorWasEnabled && _sensor.added) InputSystem.DisableDevice(_sensor);
            InputSystem.settings.compensateForScreenOrientation = _compensate;
            _sensor = null;
        }

        private void Update()
        {
            if (!_settings) return;
#if UNITY_EDITOR
            if (Keyboard.current?.f2Key.wasPressedThisFrame == true)
                _settings.ShowVr(!_settings.InVr);
#endif
            // A touch also works if the phone has no orientation sensor or the panel is out of sight.
            if (_settings.InVr && Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true)
                _settings.ShowVr(false);
            if (_settings.Setup.Step != VRControlsCalibration.Stage.Idle)
                _ignoreUntil = Time.unscaledTime + .45f;
            if (_sandboxPointer)
            {
                if (_panel.gameObject.activeSelf != _settings.InVr) SetSandboxView(_settings.InVr);
                return;
            }
            if (!_settings.InVr)
            {
                Exit();
                return;
            }
            if (!_head || !_head.gameObject.activeSelf) Enter();
            UpdatePose();
        }

        private VRControlFrame ReadShortcuts()
        {
            if (!_settings.InVr || Time.unscaledTime < _ignoreUntil) return default;
            var input = _settings.Preview;
#if UNITY_EDITOR
            input.TabDown |= Keyboard.current?.tabKey.wasPressedThisFrame == true;
            input.SelectDown |= Keyboard.current?.spaceKey.wasPressedThisFrame == true;
            var keys = Keyboard.current;
            if (keys != null && input.RotateRaw == Vector2.zero)
                input.RotateRaw = new Vector2(keys.dKey.ReadValue() - keys.aKey.ReadValue(),
                    keys.wKey.ReadValue() - keys.sKey.ReadValue());
#endif
            return input;
        }

        private void UpdatePose()
        {
            if (_sensor != null && _sensor.added && _sensor.enabled)
            {
                var q = _sensor.attitude.ReadValue();
                if (Quaternion.Dot(q, q) < .5f) return;
                // Match StereoHeadTracker's Landscape Left coordinates. Use the initial view as origin.
                var pose = Quaternion.Euler(90, 0, 0) * new Quaternion(q.x, q.y, -q.z, -q.w);
                if (!_centered)
                {
                    _home = Quaternion.Inverse(pose);
                    _centered = true;
                }
                _head.rotation = _home * pose;
                return;
            }
#if UNITY_EDITOR
            var mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.isPressed) return;
            var delta = mouse.delta.ReadValue() * .2f;
            _look.x = Mathf.Clamp(_look.x - delta.y, -85, 85);
            _look.y += delta.x;
            _head.rotation = Quaternion.Euler(_look.x, _look.y, 0);
#endif
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause) _centered = false;
        }

        private void OnDisable()
        {
            if (_sandboxPointer) _sandboxPointer.CalibrationInput = null;
            if (_settings)
            {
                _settings.ShowVr(false);
                _settings.VrAvailable = false;
            }
            Exit();
        }
    }
}
