using System;
using System.Collections.Generic;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Quản lý bộ 5 thử thách thao tác tự nhận diện gắn trực tiếp với các mặt của SliceVR.
    /// Thuần C# (không phụ thuộc MonoBehaviour) để kiểm thử dễ dàng trong EditMode.
    /// </summary>
    public sealed class DiscoveryChallengeTracker
    {
        private readonly List<DiscoveryChallenge> _challenges;
        private readonly bool[] _completed;

        public IReadOnlyList<DiscoveryChallenge> Challenges => _challenges;
        public int CurrentIndex { get; private set; }
        public DiscoveryChallenge CurrentChallenge => _challenges.Count > 0 ? _challenges[CurrentIndex] : null;
        public bool IsCurrentCompleted => _completed.Length > 0 && _completed[CurrentIndex];
        public int CompletedCount { get; private set; }
        public bool IsAllCompleted => _challenges.Count > 0 && CompletedCount >= _challenges.Count;

        public DiscoveryChallengeTracker(IReadOnlyList<DiscoveryChallenge> challenges = null)
        {
            _challenges = challenges != null && challenges.Count > 0
                ? new List<DiscoveryChallenge>(challenges)
                : CreateDefaultChallenges();
            _completed = new bool[_challenges.Count];
            CurrentIndex = 0;
        }

        public static List<DiscoveryChallenge> CreateDefaultChallenges()
        {
            return new List<DiscoveryChallenge>
            {
                new DiscoveryChallenge(
                    "saddle-cross",
                    "Hai đường thẳng cắt nhau",
                    "Chọn mặt Yên ngựa (z = x² − y²) rồi cắt để thấy thiết diện là 2 đường thẳng cắt nhau.",
                    "Chính xác! Khi cắt ngang tại z = 0, x² − y² = 0 cho hai đường y = ±x cắt nhau tại điểm yên ngựa.",
                    state => MatchesExpression(state, "x^2-y^2")
                             && state.SliceAxis == SliceAxisType.Z && !state.IsCustomPlane
                             && Mathf.Abs(state.SliceValue) <= 0.05f),

                new DiscoveryChallenge(
                    "paraboloid-point",
                    "Điểm cực tiểu duy nhất",
                    "Chọn mặt Paraboloid (z = x² + y²) rồi cắt ngang z = c để thiết diện thu gọn thành đúng 1 điểm.",
                    "Chuẩn rồi! Tại z = 0, phương trình x² + y² = 0 chỉ có nghiệm duy nhất (0, 0) — đáy cực tiểu của bát.",
                    state => MatchesExpression(state, "x^2+y^2")
                             && state.SliceAxis == SliceAxisType.Z && !state.IsCustomPlane
                             && Mathf.Abs(state.SliceValue) <= 0.05f),

                new DiscoveryChallenge(
                    "paraboloid-empty",
                    "Thiết diện rỗng",
                    "Trên Paraboloid (z = x² + y²), hãy dịch mặt cắt ngang z = c để mặt phẳng không giao mặt cong.",
                    "Đúng rồi! Vì z = x² + y² ≥ 0 nên với mọi c < 0, mặt phẳng ngang nằm hoàn toàn bên dưới mặt cong.",
                    state => MatchesExpression(state, "x^2+y^2")
                             && state.SliceAxis == SliceAxisType.Z && !state.IsCustomPlane
                             && state.SliceValue <= -0.2f),

                new DiscoveryChallenge(
                    "cone-v-shape",
                    "Hình chữ V qua đỉnh nón",
                    "Chọn Mặt nón (z = √(x² + y²)) rồi cắt thẳng đứng qua đỉnh để tạo thiết diện hình chữ V.",
                    "Tuyệt vời! Lát đứng x = 0 hoặc y = 0 đi qua đỉnh (0, 0) tạo đường z = |y| hoặc z = |x| dạng chữ V nhọn.",
                    state => MatchesExpression(state, "sqrt(x^2+y^2)")
                             && (state.SliceAxis == SliceAxisType.X || state.SliceAxis == SliceAxisType.Y)
                             && !state.IsCustomPlane
                             && Mathf.Abs(state.SliceValue) <= 0.05f),

                new DiscoveryChallenge(
                    "param-saddle",
                    "Biến bát thành yên ngựa",
                    "Chọn Họ tham số p (z = x² + p·y²) rồi kéo giảm p để biến chiếc bát cong thành mặt yên ngựa.",
                    "Xuất sắc! Khi p đổi dấu từ dương sang âm (p < 0), hai trục x và y cong ngược chiều nhau tạo mặt yên ngựa.",
                    state => (MatchesExpression(state, "x^2+p*y^2")
                              || (state.CurrentPreset != null && state.CurrentPreset.HasParameterP))
                             && state.ParameterP <= -0.45f)
            };
        }

        /// <summary>
        /// Kiểm tra trạng thái hiện tại với thử thách đang mở.
        /// Trả về true chỉ đúng lần đầu tiên thử thách đó được hoàn thành.
        /// </summary>
        public bool Evaluate(ControlPanelState state)
        {
            if (state == null || _challenges.Count == 0 || _completed[CurrentIndex])
            {
                return false;
            }

            if (!_challenges[CurrentIndex].IsSatisfied(state))
            {
                return false;
            }

            _completed[CurrentIndex] = true;
            CompletedCount++;
            return true;
        }

        public void Next()
        {
            if (_challenges.Count == 0)
            {
                return;
            }

            CurrentIndex = (CurrentIndex + 1) % _challenges.Count;
        }

        public void Previous()
        {
            if (_challenges.Count == 0)
            {
                return;
            }

            CurrentIndex = (CurrentIndex - 1 + _challenges.Count) % _challenges.Count;
        }

        public bool IsCompleted(int index)
        {
            if (index < 0 || index >= _completed.Length)
            {
                return false;
            }

            return _completed[index];
        }

        public void ResetProgress()
        {
            Array.Clear(_completed, 0, _completed.Length);
            CompletedCount = 0;
            CurrentIndex = 0;
        }

        private static bool MatchesExpression(ControlPanelState state, string normalizedTarget)
        {
            var expr = state.CurrentPreset?.Expression;
            if (string.IsNullOrEmpty(expr))
            {
                return false;
            }

            return string.Equals(Normalize(expr), normalizedTarget, StringComparison.OrdinalIgnoreCase);
        }

        private static string Normalize(string input)
        {
            return input.Replace(" ", string.Empty).Replace("\t", string.Empty);
        }
    }
}
