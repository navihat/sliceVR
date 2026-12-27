namespace SliceVR.XR
{
    public interface IVRControlsSource
    {
        VRControlFrame Current { get; }
        VRControlsProfile ActiveProfile { get; }
        bool IsCalibrated { get; }
        bool SettingsModalOpen { get; }
    }
}
