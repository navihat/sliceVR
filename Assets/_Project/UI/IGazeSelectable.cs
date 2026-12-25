namespace SliceVR.UI
{
    /// <summary>
    /// Giao diện chuẩn cho vật thể UI nhận tương tác nhìn giữ (gaze dwell).
    /// Khi SliceVR.Core (S3-06) và GazePointer (S3-01) được merge, chỉ cần nối trực tiếp sang IGazeTarget của Core.
    /// </summary>
    public interface IGazeSelectable
    {
        bool IsInteractable { get; }
        void OnGazeEnter();
        void OnGazeProgress(float normalizedProgress);
        void OnGazeSelect();
        void OnGazeExit();
    }
}
