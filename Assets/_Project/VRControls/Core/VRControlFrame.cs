using UnityEngine;

namespace VRControls
{
    public struct VRControlFrame
    {
        public Vector2 RotateRaw;
        public Vector2 RotateSmooth;
        public float SnapTurnDeltaDegrees;
        public bool TabDown;
        public bool TabHeld;
        public bool TabUp;
        public bool SelectDown;
        public bool SelectHeld;
        public bool SelectUp;
        public bool RecenterDown;
        public bool RecenterHeld;
        public bool IsControllerConnected;
    }
}
