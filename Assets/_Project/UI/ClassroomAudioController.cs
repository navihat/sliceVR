using System;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Quản lý âm nền phòng học (phát lặp liên tục) và trạng thái bật/tắt âm thanh dùng chung
    /// giữa LabRoom (âm nền), bảng 5 điều Bác Hồ dạy (giọng đọc pop-up) và nút Âm thanh trên LabControlRig.
    /// </summary>
    public class ClassroomAudioController : MonoBehaviour
    {
        private static ClassroomAudioController _instance;
        private static bool _isSoundEnabled = true;
        private static bool _isPopupVoiceActive;

        [SerializeField] private AudioSource _ambienceSource;
        [SerializeField] private AudioClip _ambienceClip;
        [Tooltip("Âm lượng nền phòng học khi bình thường")]
        [SerializeField, Range(0f, 1f)] private float _ambienceVolume = 0.24f;
        [Tooltip("Âm lượng nền phòng học khi pop-up 5 điều Bác Hồ dạy đang phát giọng đọc")]
        [SerializeField, Range(0f, 1f)] private float _duckedVolume = 0.02f;
        [Tooltip("Tốc độ giảm/tăng mượt âm lượng nền khi chuyển trạng thái giọng đọc")]
        [SerializeField, Range(0.1f, 5f)] private float _fadeSpeed = 1.2f;
        [Tooltip("Âm lượng tiếng click phản hồi ngắn khi kích hoạt nút")]
        [SerializeField, Range(0f, 1f)] private float _clickVolume = 0.35f;

        private AudioSource _sfxSource;
        private AudioClip _clickClip;
        private AudioClip _successClip;
        private float _targetVolume;

        public static bool IsSoundEnabled => _isSoundEnabled;
        public static bool IsPopupVoiceActive => _isPopupVoiceActive;

        public static event Action<bool> SoundEnabledChanged;
        public static event Action<bool> PopupVoiceStateChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
            _isSoundEnabled = true;
            _isPopupVoiceActive = false;
            SoundEnabledChanged = null;
            PopupVoiceStateChanged = null;
        }

        /// <summary>Phát âm click phản hồi ngắn (~65 ms) khi người dùng kích hoạt nút hoặc mở bảng.</summary>
        public static void PlayButtonClick()
        {
            if (!_isSoundEnabled || _instance == null || _instance._sfxSource == null || _instance._clickClip == null)
            {
                return;
            }

            _instance._sfxSource.PlayOneShot(_instance._clickClip, _instance._clickVolume);
        }

        /// <summary>Phát chuông nhẹ hai nốt đi lên (~220 ms) khi người dùng hoàn thành thử thách khám phá.</summary>
        public static void PlayChallengeSuccess()
        {
            if (!_isSoundEnabled || _instance == null || _instance._sfxSource == null || _instance._successClip == null)
            {
                return;
            }

            _instance._sfxSource.PlayOneShot(_instance._successClip, Mathf.Clamp01(_instance._clickVolume * 1.15f));
        }

        public static bool ToggleSound()
        {
            SetSoundEnabled(!_isSoundEnabled);
            return _isSoundEnabled;
        }

        public static void SetSoundEnabled(bool enabled)
        {
            if (_isSoundEnabled == enabled)
            {
                return;
            }

            _isSoundEnabled = enabled;
            SoundEnabledChanged?.Invoke(_isSoundEnabled);
        }

        public static void SetPopupVoiceActive(bool active)
        {
            if (_isPopupVoiceActive == active)
            {
                return;
            }

            _isPopupVoiceActive = active;
            PopupVoiceStateChanged?.Invoke(_isPopupVoiceActive);
        }

        public void Configure(AudioSource ambienceSource, AudioClip ambienceClip, float ambienceVolume = 0.24f)
        {
            _ambienceSource = ambienceSource;
            _ambienceClip = ambienceClip;
            _ambienceVolume = Mathf.Clamp01(ambienceVolume);
        }

        private void Awake()
        {
            if (_ambienceSource == null)
            {
                _ambienceSource = GetComponent<AudioSource>();
            }

            EnsureAudioListenerExists();

            if (_ambienceSource != null)
            {
                _ambienceSource.clip = _ambienceClip;
                _ambienceSource.loop = true;
                _ambienceSource.playOnAwake = false;
                _ambienceSource.spatialBlend = 0f;
            }

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;
            _sfxSource.spatialBlend = 0f;
            _clickClip = CreateSoftClickClip();
            _successClip = CreateSuccessChimeClip();
        }

        private void OnEnable()
        {
            _instance = this;
            SoundEnabledChanged += HandleSoundEnabledChanged;
            PopupVoiceStateChanged += HandlePopupVoiceStateChanged;
            ApplyPlaybackState();
        }

        private void OnDisable()
        {
            if (ReferenceEquals(_instance, this))
            {
                _instance = null;
            }

            SoundEnabledChanged -= HandleSoundEnabledChanged;
            PopupVoiceStateChanged -= HandlePopupVoiceStateChanged;
            if (_ambienceSource != null && _ambienceSource.isPlaying)
            {
                _ambienceSource.Pause();
            }
        }

        private void OnDestroy()
        {
            if (_clickClip != null)
            {
                Destroy(_clickClip);
                _clickClip = null;
            }

            if (_successClip != null)
            {
                Destroy(_successClip);
                _successClip = null;
            }
        }

        private void Update()
        {
            if (_ambienceSource == null || !_isSoundEnabled)
            {
                return;
            }

            if (!Mathf.Approximately(_ambienceSource.volume, _targetVolume))
            {
                _ambienceSource.volume = Mathf.MoveTowards(
                    _ambienceSource.volume,
                    _targetVolume,
                    _fadeSpeed * Time.deltaTime);
            }
        }

        private static AudioClip CreateSoftClickClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.065f;
            var sampleCount = Mathf.RoundToInt(sampleRate * duration);
            var samples = new float[sampleCount];
            var phase = 0f;

            for (var i = 0; i < sampleCount; i++)
            {
                var t = (float)i / sampleRate;
                var freq = Mathf.Lerp(880f, 1180f, t / duration);
                phase += 2f * Mathf.PI * freq / sampleRate;
                var env = Mathf.Exp(-t * 42f) * Mathf.Clamp01(t / 0.004f);
                samples[i] = Mathf.Sin(phase) * env * 0.55f;
            }

            var clip = AudioClip.Create("UIClickChime", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateSuccessChimeClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.22f;
            var sampleCount = Mathf.RoundToInt(sampleRate * duration);
            var samples = new float[sampleCount];

            for (var i = 0; i < sampleCount; i++)
            {
                var t = (float)i / sampleRate;
                var tone1 = Mathf.Sin(2f * Mathf.PI * 659.25f * t) * Mathf.Exp(-t * 14f) * Mathf.Clamp01(t / 0.008f);
                var t2 = t - 0.085f;
                var tone2 = t2 >= 0f
                    ? Mathf.Sin(2f * Mathf.PI * 880f * t2) * Mathf.Exp(-t2 * 13f) * Mathf.Clamp01(t2 / 0.008f)
                    : 0f;
                samples[i] = (tone1 * 0.42f + tone2 * 0.50f);
            }

            var clip = AudioClip.Create("ChallengeSuccessChime", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void HandleSoundEnabledChanged(bool enabled)
        {
            ApplyPlaybackState();
        }

        private void HandlePopupVoiceStateChanged(bool voiceActive)
        {
            _targetVolume = voiceActive ? _duckedVolume : _ambienceVolume;
        }

        private void ApplyPlaybackState()
        {
            if (_ambienceSource == null || _ambienceClip == null)
            {
                return;
            }

            _ambienceSource.clip = _ambienceClip;
            _ambienceSource.loop = true;
            _targetVolume = _isPopupVoiceActive ? _duckedVolume : _ambienceVolume;
            _ambienceSource.volume = _targetVolume;
            _ambienceSource.mute = !_isSoundEnabled;

            if (_isSoundEnabled)
            {
                if (!_ambienceSource.isPlaying)
                {
                    _ambienceSource.Play();
                }
                else
                {
                    _ambienceSource.UnPause();
                }
            }
            else if (_ambienceSource.isPlaying)
            {
                _ambienceSource.Pause();
            }
        }

        private static void EnsureAudioListenerExists()
        {
            if (FindFirstObjectByType<AudioListener>() != null)
            {
                return;
            }

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.gameObject.AddComponent<AudioListener>();
            }
        }
    }
}
