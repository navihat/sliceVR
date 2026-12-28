using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Điều khiển chế độ ánh sáng phòng học (đèn trần, rèm cửa sổ, chế độ trình chiếu)
    /// thông qua 3 công tắc tường 3D, chuyển mượt cường độ đèn, phát sáng và độ buông rèm
    /// mà không dùng shadow realtime để giữ 60 FPS Android.
    /// </summary>
    public class ClassroomLightingController : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private static readonly Color LightsOnLed = new Color(0.26f, 0.92f, 0.48f, 1f);
        private static readonly Color LightsOffLed = new Color(0.88f, 0.45f, 0.24f, 1f);
        private static readonly Color CurtainsOpenLed = new Color(0.28f, 0.78f, 0.98f, 1f);
        private static readonly Color CurtainsClosedLed = new Color(0.96f, 0.76f, 0.24f, 1f);

        private static readonly Color TubeOffBaseColor = new Color(0.30f, 0.33f, 0.36f, 1f);
        private static readonly Color TubeOnBaseColor = Color.white;
        private static readonly Color TubeOnEmission = new Color(1.00f, 1.00f, 1.00f, 1f) * 1.65f;

        private static readonly Color TableAccentNormalEmission = new Color(0.10f, 0.62f, 0.92f, 1f) * 0.85f;
        private static readonly Color TableAccentFocusEmission = new Color(0.12f, 0.72f, 1.00f, 1f) * 1.50f;

        [Header("Công tắc tường 3D")]
        [SerializeField] private ClassroomWallSwitch _lightsSwitch;
        [SerializeField] private ClassroomWallSwitch _curtainsSwitch;

        [Header("Đèn phòng học")]
        [SerializeField] private Light _sunLight;
        [SerializeField] private Light _windowBounceLight;
        [SerializeField] private Light[] _ceilingLights;
        [SerializeField] private float[] _ceilingLightMaxIntensities;
        [SerializeField] private Light _tableFocusLight;

        [Header("Bề mặt phát sáng & rèm cửa sổ")]
        [SerializeField] private Renderer[] _fluorescentTubeRenderers;
        [SerializeField] private Renderer _tableAccentRenderer;
        [SerializeField] private Transform[] _curtainDrapePivots;

        [Header("Cấu hình trạng thái")]
        [SerializeField] private bool _ceilingLightsOn = true;
        [SerializeField] private bool _curtainsClosed;
        [SerializeField, Range(0.5f, 6f)] private float _transitionSpeed = 2.6f;
        [SerializeField] private float _curtainOpenScaleY = 1.0f;
        [SerializeField] private float _curtainClosedScaleY = 3.20f;

        private float _lightLevel = 1f;
        private float _curtainClosedLevel;
        private float _initialAmbientIntensity = 1f;
        private bool _capturedAmbient;
        private MaterialPropertyBlock _mpb;

        public bool AreCeilingLightsOn => _ceilingLightsOn;
        public bool AreCurtainsClosed => _curtainsClosed;
        public float CurrentLightLevel => _lightLevel;
        public float CurrentCurtainClosedLevel => _curtainClosedLevel;

        public void Configure(
            ClassroomWallSwitch lightsSwitch,
            ClassroomWallSwitch curtainsSwitch,
            Light sunLight,
            Light windowBounceLight,
            Light[] ceilingLights,
            float[] ceilingLightMaxIntensities,
            Light tableFocusLight,
            Renderer[] fluorescentTubeRenderers,
            Renderer tableAccentRenderer,
            Transform[] curtainDrapePivots)
        {
            _lightsSwitch = lightsSwitch;
            _curtainsSwitch = curtainsSwitch;
            _sunLight = sunLight;
            _windowBounceLight = windowBounceLight;
            _ceilingLights = ceilingLights;
            _ceilingLightMaxIntensities = ceilingLightMaxIntensities;
            _tableFocusLight = tableFocusLight;
            _fluorescentTubeRenderers = fluorescentTubeRenderers;
            _tableAccentRenderer = tableAccentRenderer;
            _curtainDrapePivots = curtainDrapePivots;
        }

        public void ToggleCeilingLights()
        {
            SetLightingState(!_ceilingLightsOn, _curtainsClosed, immediate: false);
        }

        public void ToggleCurtains()
        {
            SetLightingState(_ceilingLightsOn, !_curtainsClosed, immediate: false);
        }

        public void SetLightingState(bool ceilingLightsOn, bool curtainsClosed, bool immediate = false)
        {
            _ceilingLightsOn = ceilingLightsOn;
            _curtainsClosed = curtainsClosed;
            RefreshSwitchVisuals(immediate);

            if (immediate)
            {
                _lightLevel = _ceilingLightsOn ? 1f : 0f;
                _curtainClosedLevel = _curtainsClosed ? 1f : 0f;
                ApplyEnvironmentVisuals();
            }
        }

        private void Awake()
        {
            _mpb ??= new MaterialPropertyBlock();
            if (Application.isPlaying)
            {
                _initialAmbientIntensity = RenderSettings.ambientIntensity;
                _capturedAmbient = true;
            }

            _lightLevel = _ceilingLightsOn ? 1f : 0f;
            _curtainClosedLevel = _curtainsClosed ? 1f : 0f;
        }

        private void OnEnable()
        {
            if (_lightsSwitch != null) _lightsSwitch.Activated += ToggleCeilingLights;
            if (_curtainsSwitch != null) _curtainsSwitch.Activated += ToggleCurtains;

            RefreshSwitchVisuals(immediate: true);
            ApplyEnvironmentVisuals();
        }

        private void OnDisable()
        {
            UnsubscribeSwitches();
            if (Application.isPlaying && _capturedAmbient)
            {
                RenderSettings.ambientIntensity = _initialAmbientIntensity;
            }
        }

        private void OnDestroy()
        {
            UnsubscribeSwitches();
            if (Application.isPlaying && _capturedAmbient)
            {
                RenderSettings.ambientIntensity = _initialAmbientIntensity;
            }
        }

        private void Update()
        {
            var targetLight = _ceilingLightsOn ? 1f : 0f;
            var targetCurtain = _curtainsClosed ? 1f : 0f;

            var changed = false;
            if (!Mathf.Approximately(_lightLevel, targetLight))
            {
                _lightLevel = Mathf.MoveTowards(_lightLevel, targetLight, _transitionSpeed * Time.deltaTime);
                changed = true;
            }

            if (!Mathf.Approximately(_curtainClosedLevel, targetCurtain))
            {
                _curtainClosedLevel = Mathf.MoveTowards(_curtainClosedLevel, targetCurtain, _transitionSpeed * Time.deltaTime);
                changed = true;
            }

            if (changed)
            {
                ApplyEnvironmentVisuals();
            }
        }

        private void UnsubscribeSwitches()
        {
            if (_lightsSwitch != null) _lightsSwitch.Activated -= ToggleCeilingLights;
            if (_curtainsSwitch != null) _curtainsSwitch.Activated -= ToggleCurtains;
        }

        private void RefreshSwitchVisuals(bool immediate)
        {
            if (_lightsSwitch != null)
            {
                _lightsSwitch.SetVisualState(
                    _ceilingLightsOn ? "SÁNG" : "TẮT",
                    _ceilingLightsOn ? LightsOnLed : LightsOffLed,
                    _ceilingLightsOn,
                    immediate);
            }

            if (_curtainsSwitch != null)
            {
                _curtainsSwitch.SetVisualState(
                    _curtainsClosed ? "ĐÓNG" : "MỞ",
                    _curtainsClosed ? CurtainsClosedLed : CurtainsOpenLed,
                    !_curtainsClosed,
                    immediate);
            }
        }

        private void ApplyEnvironmentVisuals()
        {
            _mpb ??= new MaterialPropertyBlock();

            if (_ceilingLights != null)
            {
                for (var i = 0; i < _ceilingLights.Length; i++)
                {
                    var ceilingLight = _ceilingLights[i];
                    if (ceilingLight == null) continue;
                    var maxInt = (_ceilingLightMaxIntensities != null && i < _ceilingLightMaxIntensities.Length)
                        ? _ceilingLightMaxIntensities[i]
                        : 3.0f;
                    var intensity = maxInt * _lightLevel;
                    ceilingLight.intensity = intensity;
                    ceilingLight.enabled = intensity > 0.005f;
                }
            }

            if (_sunLight != null)
            {
                _sunLight.intensity = Mathf.Lerp(0.85f, 0.06f, _curtainClosedLevel);
            }

            if (_windowBounceLight != null)
            {
                var bounceIntensity = Mathf.Lerp(1.80f, 0.10f, _curtainClosedLevel);
                _windowBounceLight.intensity = bounceIntensity;
                _windowBounceLight.enabled = bounceIntensity > 0.005f;
            }

            var dimFactor = (1f - _lightLevel) * 0.65f + _curtainClosedLevel * 0.35f;
            if (_tableFocusLight != null)
            {
                var focusIntensity = Mathf.Lerp(0.0f, 1.45f, dimFactor);
                _tableFocusLight.intensity = focusIntensity;
                _tableFocusLight.enabled = focusIntensity > 0.005f;
            }

            if (Application.isPlaying && _capturedAmbient)
            {
                var brightFactor = 0.60f * _lightLevel + 0.40f * (1f - _curtainClosedLevel);
                RenderSettings.ambientIntensity = _initialAmbientIntensity * Mathf.Lerp(0.36f, 1.0f, brightFactor);
            }

            if (_fluorescentTubeRenderers != null)
            {
                var tubeBase = Color.Lerp(TubeOffBaseColor, TubeOnBaseColor, _lightLevel);
                var tubeEmission = Color.Lerp(Color.black, TubeOnEmission, _lightLevel);
                for (var i = 0; i < _fluorescentTubeRenderers.Length; i++)
                {
                    var rend = _fluorescentTubeRenderers[i];
                    if (rend == null) continue;
                    rend.GetPropertyBlock(_mpb);
                    _mpb.SetColor(BaseColorId, tubeBase);
                    _mpb.SetColor(EmissionColorId, tubeEmission);
                    rend.SetPropertyBlock(_mpb);
                }
            }

            if (_tableAccentRenderer != null)
            {
                _tableAccentRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorId, Color.Lerp(TableAccentNormalEmission, TableAccentFocusEmission, dimFactor));
                _tableAccentRenderer.SetPropertyBlock(_mpb);
            }

            if (_curtainDrapePivots != null)
            {
                var smoothCurtain = Mathf.SmoothStep(0f, 1f, _curtainClosedLevel);
                var scaleY = Mathf.Lerp(_curtainOpenScaleY, _curtainClosedScaleY, smoothCurtain);
                for (var i = 0; i < _curtainDrapePivots.Length; i++)
                {
                    var pivot = _curtainDrapePivots[i];
                    if (pivot == null) continue;
                    pivot.localScale = new Vector3(1f, scaleY, 1f);
                }
            }
        }
    }
}
