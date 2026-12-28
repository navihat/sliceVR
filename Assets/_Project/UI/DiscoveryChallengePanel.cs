using TMPro;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Thẻ hiển thị thử thách thao tác khám phá mặt cong ở dạng gọn phía trên tầm nhìn mô hình.
    /// Đổi sang viền và nền xanh ngọc khi người dùng hoàn thành thử thách đang mở.
    /// </summary>
    public class DiscoveryChallengePanel : MonoBehaviour
    {
        private static readonly Color PendingCardColor = new Color(0.04f, 0.11f, 0.21f, 0.88f);
        private static readonly Color CompletedCardColor = new Color(0.04f, 0.18f, 0.16f, 0.90f);
        private static readonly Color PendingAccentColor = new Color(0.24f, 0.82f, 1.00f, 1.00f);
        private static readonly Color CompletedAccentColor = new Color(0.22f, 0.90f, 0.54f, 1.00f);
        private static readonly Color PendingProgressColor = new Color(0.68f, 0.82f, 0.94f, 1.00f);
        private static readonly Color CompletedProgressColor = new Color(0.45f, 0.96f, 0.68f, 1.00f);

        [SerializeField] private GameObject _cardRoot;
        [SerializeField] private UnityEngine.UI.Image _cardBackground;
        [SerializeField] private UnityEngine.UI.Image _accentBar;
        [SerializeField] private TMP_Text _headerText;
        [SerializeField] private TMP_Text _progressText;
        [SerializeField] private TMP_Text _bodyText;
        [SerializeField] private GazeButton _prevButton;
        [SerializeField] private GazeButton _nextButton;

        public GazeButton PrevButton => _prevButton;
        public GazeButton NextButton => _nextButton;
        public bool IsVisible => _cardRoot != null && _cardRoot.activeSelf;

        public void Configure(
            GameObject cardRoot,
            UnityEngine.UI.Image cardBackground,
            UnityEngine.UI.Image accentBar,
            TMP_Text headerText,
            TMP_Text progressText,
            TMP_Text bodyText,
            GazeButton prevButton,
            GazeButton nextButton)
        {
            _cardRoot = cardRoot;
            _cardBackground = cardBackground;
            _accentBar = accentBar;
            _headerText = headerText;
            _progressText = progressText;
            _bodyText = bodyText;
            _prevButton = prevButton;
            _nextButton = nextButton;
        }

        public void SetVisible(bool visible)
        {
            if (_cardRoot != null)
            {
                _cardRoot.SetActive(visible);
            }
        }

        public void Render(DiscoveryChallengeTracker tracker)
        {
            if (tracker == null || tracker.CurrentChallenge == null)
            {
                return;
            }

            var challenge = tracker.CurrentChallenge;
            var done = tracker.IsCurrentCompleted;
            var number = tracker.CurrentIndex + 1;
            var total = tracker.Challenges.Count;

            if (_cardBackground != null)
            {
                _cardBackground.color = done ? CompletedCardColor : PendingCardColor;
            }

            if (_accentBar != null)
            {
                _accentBar.color = done ? CompletedAccentColor : PendingAccentColor;
            }

            if (_headerText != null)
            {
                var prefix = done ? "HOÀN THÀNH " : "THỬ THÁCH ";
                _headerText.text = prefix + number + "/" + total + "  ·  " + challenge.Title;
                _headerText.color = done ? CompletedAccentColor : PendingAccentColor;
            }

            if (_progressText != null)
            {
                _progressText.text = "Đã khám phá: " + tracker.CompletedCount + "/" + total;
                _progressText.color = done ? CompletedProgressColor : PendingProgressColor;
            }

            if (_bodyText != null)
            {
                _bodyText.text = done ? challenge.Insight : challenge.Prompt;
            }
        }
    }
}
