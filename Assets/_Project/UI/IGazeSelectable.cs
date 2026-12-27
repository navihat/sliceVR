namespace SliceVR.UI
{
    /// <summary>
    /// Giao diện chuẩn cho vật thể UI nhận tương tác nhìn giữ (gaze dwell).
    /// SandboxGazeTester dùng giao diện này. GazeButton nhận thêm IGazeTarget từ Core cho Rig XR.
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
