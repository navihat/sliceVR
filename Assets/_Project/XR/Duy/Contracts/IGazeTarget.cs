using UnityEngine;

namespace SliceVR.XR.Draft
{
    public enum GazeMode { Select, Run }

    /// <summary>Vùng tương tác trong thế giới. Tab chỉ đổi tiêu điểm, không khởi động bộ đếm.</summary>
    public interface IGazeTarget
    {
        bool IsAvailable { get; }
        int TabOrder { get; }
        GazeMode Mode { get; }
        bool TryHit(Ray ray, float maxDistance, out float distance);
        void OnGazeEnter();
        void OnGazeExit();
        void OnGazeProgress(float progress);
        void OnGazeSelect();
        void OnGazeStay(float seconds);
        void OnTabFocus(bool focused);
    }
}
