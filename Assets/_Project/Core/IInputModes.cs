using System;

namespace SliceVR.Core
{
    public interface IInputModes
    {
        bool GazeEnabled { get; }
        bool ControllerEnabled { get; }
        bool TrySetSources(bool gaze, bool controller);
        event Action SourcesChanged;
    }
}
