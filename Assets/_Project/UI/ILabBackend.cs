using System;
using SliceVR.Core;

namespace SliceVR.UI
{
    /// <summary>
    /// Cầu nối trừu tượng giữa UI và lõi Graphing / XR.
    /// Trong lúc chờ S3-06 (Core) và S3-01/S3-02 (XR), UI dùng MockLabBackend;
    /// khi tích hợp chỉ cần viết một lớp adapter implement ILabBackend gọi thẳng interface trong SliceVR.Core.
    /// </summary>
    public interface ILabBackend
    {
        event Action<SlicePlotData> SlicePlotUpdated;

        /// <summary>Đổi hàm đang hiển thị. Trả về chuỗi lỗi tiếng Việt hoặc null nếu thành công.</summary>
        string SetFunction(FunctionPreset preset, float parameterP);

        void SetParameterP(float parameterP);
        void SetSliceAxis(SliceAxisType axis);
        void SetSliceValue(float c);
        void SetModelRotationYaw(float yawDegrees);
        void SetHiddenHalf(HiddenHalf hidden);
        void SetHeightColoring(bool enabled);
        void SetStereoEnabled(bool enabled);
        void RecenterView();
        SlicePlotData GetCurrentSlicePlot();
    }
}
