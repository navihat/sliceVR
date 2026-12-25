using TMPro;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Hộp thuyết minh chức năng xuất hiện khi người dùng đưa điểm nhìn vào nút.
    /// Hiệu ứng gõ chữ (typing) dùng maxVisibleCharacters của TextMeshPro (0 cấp phát bộ nhớ trong Update)
    /// và hiển thị đầy đủ nội dung trong đúng 1 giây.
    /// </summary>
    public class TooltipBoxController : MonoBehaviour
    {
        [SerializeField] private GameObject _boxRoot;
        [SerializeField] private TMP_Text _bodyText;
        [Tooltip("Tổng thời gian chạy hiệu ứng typing cho đến khi hiện đủ chữ (giây)")]
        [SerializeField] private float _typingDurationSeconds = 1.0f;

        private int _totalCharacters;
        private float _elapsed;
        private bool _isTyping;

        public bool IsVisible => _boxRoot != null ? _boxRoot.activeSelf : gameObject.activeSelf;

        private void Awake()
        {
            ClearAndHide();
        }

        public void Configure(GameObject boxRoot, TMP_Text bodyText, float typingDurationSeconds = 1.0f)
        {
            _boxRoot = boxRoot;
            _bodyText = bodyText;
            _typingDurationSeconds = Mathf.Max(0.05f, typingDurationSeconds);
        }

        public void ShowTyping(string message)
        {
            ClearAndHide();
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            if (_boxRoot != null)
            {
                _boxRoot.SetActive(true);
            }

            if (_bodyText == null)
            {
                return;
            }

            _bodyText.text = message;
            _bodyText.ForceMeshUpdate();
            _totalCharacters = _bodyText.textInfo.characterCount > 0
                ? _bodyText.textInfo.characterCount
                : message.Length;
            _bodyText.maxVisibleCharacters = 0;
            _elapsed = 0f;
            _isTyping = true;
        }

        public void ClearAndHide()
        {
            _isTyping = false;
            _elapsed = 0f;
            _totalCharacters = 0;

            if (_bodyText != null)
            {
                _bodyText.text = string.Empty;
                _bodyText.maxVisibleCharacters = 0;
            }

            if (_boxRoot != null)
            {
                _boxRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (!_isTyping || _bodyText == null)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            var visible = ComputeVisibleCharCount(_totalCharacters, _elapsed, _typingDurationSeconds);
            _bodyText.maxVisibleCharacters = visible;

            if (_elapsed >= _typingDurationSeconds || visible >= _totalCharacters)
            {
                _bodyText.maxVisibleCharacters = _totalCharacters;
                _isTyping = false;
            }
        }

        public static int ComputeVisibleCharCount(int totalChars, float elapsed, float duration)
        {
            if (totalChars <= 0)
            {
                return 0;
            }

            if (duration <= 1e-4f || elapsed >= duration)
            {
                return totalChars;
            }

            var progress = Mathf.Clamp01(elapsed / duration);
            return Mathf.Clamp(Mathf.CeilToInt(progress * totalChars), 0, totalChars);
        }
    }
}
