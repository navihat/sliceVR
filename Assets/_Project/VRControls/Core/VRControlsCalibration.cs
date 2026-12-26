using UnityEngine;

namespace VRControls
{
    public sealed class VRControlsCalibration
    {
        public enum Stage { Idle, ReleaseButtons, Listen, Up, Center, Right }

        public Stage Step { get; private set; }
        public VRControlActionId Target { get; private set; }
        public string Message { get; private set; } = "";
        public bool Binding => Step == Stage.ReleaseButtons || Step == Stage.Listen;
        public bool DetectingAxes => Step == Stage.Up || Step == Stage.Center || Step == Stage.Right;
        private float _deadline;
        private float _quietSince;
        private bool _swap;
        private bool _invertV;

        public void BeginBinding(VRControlActionId action, float now)
        {
            Target = action;
            _deadline = now + 5f;
            _quietSince = now;
            Step = Stage.ReleaseButtons;
            Message = "Thả các nút trên tay cầm.";
        }

        public float SecondsLeft(float now) => Mathf.Max(0, _deadline - now);

        public void BeginAxes()
        {
            Step = Stage.Up;
            Message = "Bước 1/2 · Đẩy cần joystick LÊN hết cỡ.";
        }

        public void Cancel(string message = "")
        {
            Step = Stage.Idle;
            Message = message;
        }

        // The first direction is provisional. Cancelling before Right leaves all three flags intact.
        public bool Update(VRControlsProfile draft, float now, bool allReleased, string pressed, Vector2 axis)
        {
            if (Binding)
            {
                if (now >= _deadline)
                {
                    Cancel("Đã hết 5 giây. Kiểm tra chế độ @ + C rồi thử gán lại.");
                    return false;
                }
                if (Step == Stage.ReleaseButtons)
                {
                    if (now < _quietSince + 0.35f)
                    {
                        if (!allReleased) _quietSince = now;
                        return false;
                    }
                    Step = Stage.Listen;
                    Message = $"Nhấn nút muốn gán cho {VRControlsProfile.Label(Target)}.";
                }
                if (string.IsNullOrEmpty(pressed)) return false;
                Cancel(draft.AssignBindingWithAutoSwap(Target, pressed));
                return true;
            }

            switch (Step)
            {
                case Stage.Up:
                    if (Mathf.Max(Mathf.Abs(axis.x), Mathf.Abs(axis.y)) < 0.8f ||
                        Mathf.Abs(Mathf.Abs(axis.x) - Mathf.Abs(axis.y)) < 0.2f) return false;
                    _swap = Mathf.Abs(axis.x) > Mathf.Abs(axis.y);
                    _invertV = (_swap ? axis.x : axis.y) < 0;
                    Step = Stage.Center;
                    Message = "Thả cần về giữa trước khi dò hướng phải.";
                    break;
                case Stage.Center:
                    if (axis.magnitude >= 0.25f) return false;
                    Step = Stage.Right;
                    Message = "Bước 2/2 · Đẩy cần joystick sang PHẢI hết cỡ.";
                    break;
                case Stage.Right:
                    float horizontal = _swap ? axis.y : axis.x;
                    float vertical = _swap ? axis.x : axis.y;
                    if (Mathf.Abs(horizontal) < 0.8f || Mathf.Abs(vertical) > 0.6f) return false;
                    draft.swapXY = _swap;
                    draft.invertV = _invertV;
                    draft.invertH = horizontal < 0;
                    Cancel("Đã dò xong. Kiểm tra bốn hướng ở ô bên phải rồi lưu.");
                    return true;
            }
            return false;
        }
    }
}
