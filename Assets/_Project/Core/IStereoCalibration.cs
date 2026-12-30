#if UNITY_EDITOR
// Công cụ thử quang học cũ, chỉ dùng trong Editor. Bản Main không tạo bảng căn kính.
using UnityEngine;

namespace SliceVR.Core
{
    public interface IStereoCalibration
    {
        OpticalProfile DefaultProfile { get; }
        OpticalProfile CurrentProfile { get; }
        bool TryPreview(OpticalProfile profile);
        void SaveProfile();
        // Tọa độ chuẩn hóa theo toàn cửa sổ, gốc trái dưới.
        Vector2 OpticalCenter(bool rightEye);
    }
}
#endif
