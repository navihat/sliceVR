using UnityEngine;
using UnityEngine.UI;

namespace SliceVR.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GazeRing : Graphic
    {
        private const int Segments = 48;
        private int _filled;

        public void SetProgress(float progress)
        {
            int filled = Mathf.RoundToInt(progress * Segments);
            if (filled == _filled) return;
            _filled = filled;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Arc(mesh, 0, 10, Segments, new Color32(10, 25, 42, 255));
            Arc(mesh, 0, 6, Segments, Color.white);
            if (_filled == 0) return;
            Arc(mesh, 51, 67, Segments, new Color32(6, 22, 36, 190));
            Arc(mesh, 54, 64, _filled, new Color32(104, 255, 210, 255));
        }

        private static void Arc(VertexHelper mesh, float inner, float outer, int count, Color32 color)
        {
            for (int i = 0; i <= count; i++)
            {
                float angle = i * (2f * Mathf.PI / Segments);
                var point = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle));
                int n = mesh.currentVertCount;
                mesh.AddVert(point * inner, color, Vector2.zero);
                mesh.AddVert(point * outer, color, Vector2.zero);
                if (i == 0) continue;
                mesh.AddTriangle(n - 2, n - 1, n);
                mesh.AddTriangle(n, n - 1, n + 1);
            }
        }
    }
}
