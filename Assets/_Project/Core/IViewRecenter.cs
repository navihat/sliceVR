using System;

namespace SliceVR.Core
{
    /// <summary>Đặt lại hướng ngang của Rig. Không thay đổi vị trí, pitch, roll hoặc góc xoay mô hình.</summary>
    public interface IViewRecenter
    {
        bool IsRecentering { get; }

        // Khi nhận yêu cầu, XR gọi onCentered một lần lúc màn hình tối để UI đặt lại bảng.
        // Trả về false nếu đang chuyển cảnh hoặc chưa xác định được hướng ngang.
        bool TryRecenter(Action onCentered = null);
    }
}
