using UnityEngine;
using UnityEngine.UI;
using VRControls;

namespace SliceVR.Sandbox
{
    // A single mesh per plot, even for a long history of raw joystick samples.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CalibrationPlot : Graphic
    {
        private JoystickTravel _history;
        private Vector2 _raw;
        private Vector2 _smooth;
        private int _count = -1;

        public void Show(Vector2 raw, Vector2 smooth, JoystickTravel history = null)
        {
            int count = history?.Positions.Count ?? 0;
            if (_history == history && _count == count && _raw == raw && _smooth == smooth) return;
            _history = history;
            _raw = raw;
            _smooth = smooth;
            _count = count;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float r = rectTransform.rect.width * .5f - 12;
            Rect(mesh, Vector2.zero, r + 12, r + 12, new Color32(7, 19, 34, 255));
            for (int i = -2; i <= 2; i++)
            {
                var line = i == 0 ? new Color32(86, 133, 169, 255) : new Color32(37, 64, 93, 255);
                Rect(mesh, Vector2.right * (i * r / 2), 2.5f, r, line);
                Rect(mesh, Vector2.up * (i * r / 2), r, 2.5f, line);
            }
            Color32 green = new Color32(78, 231, 177, 255);
            if (_history == null)
                Rect(mesh, _smooth * r, 14, 14, green);
            else
                for (int i = 0; i < _history.Positions.Count; i++)
                    Rect(mesh, _history.Positions[i] * r, 4, 4, green);
            Rect(mesh, _raw * r, 7, 7, Color.white);
        }

        private static void Rect(VertexHelper mesh, Vector2 center, float x, float y, Color32 color)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(center + new Vector2(-x, -y), color, Vector2.zero);
            mesh.AddVert(center + new Vector2(-x, y), color, Vector2.zero);
            mesh.AddVert(center + new Vector2(x, y), color, Vector2.zero);
            mesh.AddVert(center + new Vector2(x, -y), color, Vector2.zero);
            mesh.AddTriangle(n, n + 1, n + 2);
            mesh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
