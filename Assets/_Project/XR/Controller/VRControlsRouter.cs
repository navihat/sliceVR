using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.SceneManagement;

namespace SliceVR.XR
{
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    [MovedFrom(true, "VRControls", "VRControls.Runtime", "VRControlsRouter")]
    public sealed class VRControlsRouter : MonoBehaviour, IVRControlsSource
    {
        [FormerlySerializedAs("dontDestroyOnLoad")]
        [SerializeField] private bool _dontDestroyOnLoad = true;
        [FormerlySerializedAs("enableEditorKeyboardFallback")]
        [SerializeField] private bool _enableEditorKeyboardFallback = true;
        [FormerlySerializedAs("inputLockDuration")]
        [SerializeField, Min(0)] private float _inputLockDuration = 0.35f;

        public static VRControlsRouter Instance { get; private set; }
        public VRControlFrame Current { get; private set; }
        public VRControlsProfile ActiveProfile { get; private set; }
        public bool IsCalibrated { get; private set; }
        public bool SettingsModalOpen { get; private set; }
        public bool InputLocked => SettingsModalOpen || Time.unscaledTime < _unlockAt;
        public VRParkDeviceAdapter Adapter { get; private set; }
        public WrongModeGuard ModeGuard { get; } = new WrongModeGuard();
        public Vector2 RawAxis { get; private set; }

        private readonly VRControlSampler _sampler = new VRControlSampler();
        private float _unlockAt;
#if ENABLE_LEGACY_INPUT_MANAGER
        private bool _previousBackSetting;
#endif

        // Reuse settings when entering from calibration, but keep a standalone router local to its scene.
        public static VRControlsRouter GetOrCreateForScene(Scene scene)
        {
            if (Instance) return Instance;
            var root = new GameObject("VR Controls Router");
            root.SetActive(false);
            SceneManager.MoveGameObjectToScene(root, scene);
            var router = root.AddComponent<VRControlsRouter>();
            router._dontDestroyOnLoad = false;
            root.SetActive(true);
            return router;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                enabled = false;
                Destroy(this);
                return;
            }

            Instance = this;
            if (_dontDestroyOnLoad) DontDestroyOnLoad(gameObject);
#if ENABLE_LEGACY_INPUT_MANAGER
            _previousBackSetting = Input.backButtonLeavesApp;
            Input.backButtonLeavesApp = false;
#endif
            ReloadSavedProfile();
        }

        private void OnEnable()
        {
            Adapter = new VRParkDeviceAdapter();
            SceneManager.sceneLoaded += SceneLoaded;
            LockInput();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            Adapter?.Dispose();
            ModeGuard.Dispose();
            Current = default;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
#if ENABLE_LEGACY_INPUT_MANAGER
            Input.backButtonLeavesApp = _previousBackSetting;
#endif
            Instance = null;
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode) => LockInput();

        private void LockInput()
        {
            _sampler.Reset();
            Current = default;
            _unlockAt = Time.unscaledTime + _inputLockDuration;
        }

        public void ApplyProfile(VRControlsProfile profile, bool saveToDisk)
        {
            var copy = profile.Copy();
            if (!copy.Validate()) throw new ArgumentException("Cấu hình điều khiển không hợp lệ.");
            if (saveToDisk) VRControlsPersistence.Save(copy);
            ActiveProfile = copy;
            IsCalibrated = true;
            LockInput();
        }

        public void ReloadSavedProfile()
        {
            IsCalibrated = VRControlsPersistence.TryLoad(out var saved);
            ActiveProfile = saved ?? VRControlsProfile.CreatePlatformDefault();
            LockInput();
        }

        public void SetSettingsModalOpen(bool isOpen)
        {
            SettingsModalOpen = isOpen;
            LockInput();
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            RawAxis = Adapter.ReadRotation();
            ModeGuard.Poll(now, RawAxis != Vector2.zero || !Adapter.AreAllControllerButtonsReleased());
            if (InputLocked)
            {
                Current = default;
                return;
            }

            Current = _sampler.Sample(Adapter, ActiveProfile, RawAxis, now,
                Time.unscaledDeltaTime, _enableEditorKeyboardFallback);
        }
    }
}
