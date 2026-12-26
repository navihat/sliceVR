namespace SliceVR.XR.Draft
{
    public interface IStereoControl
    {
        bool StereoEnabled { get; }
        bool IsSwitching { get; }
        void SetStereo(bool enabled);
    }
}
