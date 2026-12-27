using System;
using UnityEngine;

namespace SliceVR.Core
{
    public interface IGazePointer
    {
        Ray CurrentRay { get; }
        float HitDistance { get; }
        float DwellSeconds { get; }
        float Progress { get; }
        IGazeTarget Focus { get; }
        IGazeTarget TabTarget { get; }
        bool SmoothingEnabled { get; set; }
        event Action<IGazeTarget> Selected;
        void Register(IGazeTarget target);
        void Unregister(IGazeTarget target);
    }
}
