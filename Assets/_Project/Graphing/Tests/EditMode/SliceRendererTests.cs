using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SliceVR.Core;
using UnityEditor;
using UnityEngine;

namespace SliceVR.Graphing.Tests
{
    /// <summary>S3-07: lát z = c trên lưới do SurfaceRenderer dựng, qua IGraphSection như UI gọi.</summary>
    public sealed class SliceRendererTests
    {
        private GameObject _graph;
        private IGraphSection _section;

        [SetUp]
        public void CreateGraph()
        {
            _graph = new GameObject("Graph");
            var surface = _graph.AddComponent<SurfaceRenderer>();
            var plane = new GameObject("Plane").transform;
            plane.SetParent(_graph.transform);
            var slice = new GameObject("Slice").AddComponent<SliceRenderer>();
            slice.transform.SetParent(_graph.transform);
            var settings = new SerializedObject(slice);
            settings.FindProperty("_surface").objectReferenceValue = surface;
            settings.FindProperty("_plane").objectReferenceValue = plane;
            settings.ApplyModifiedPropertiesWithoutUndo();
            // EditMode không tự gọi Awake.
            CallAwake(surface);
            CallAwake(slice);
            _section = slice;
        }

        [TearDown]
        public void DestroyGraph()
        {
            foreach (var filter in _graph.GetComponentsInChildren<MeshFilter>())
            {
                Object.DestroyImmediate(filter.sharedMesh);
            }
            Object.DestroyImmediate(_graph);
        }

        private static void CallAwake(MonoBehaviour target) =>
            target.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

        [Test]
        public void Cut_ParaboloidAtZ1_IsClosedCircleOfRadius1()
        {
            var segments = new List<Vector2[]>();
            Assert.IsNull(_section.Draw("x^2 + y^2", 2f, 4f));
            _section.Cut(SectionAxis.Z, 1f, segments);

            Assert.IsNotEmpty(segments);
            var points = segments.SelectMany(segment => segment).ToArray();
            foreach (var point in points)
            {
                Assert.AreEqual(1f, point.magnitude, 0.05f);
                // Đường kín: mỗi đầu đoạn trùng với đúng một đầu của đoạn kế bên.
                Assert.AreEqual(2, points.Count(other => (other - point).sqrMagnitude < 1e-10f),
                    "Đường đồng mức bị hở hoặc chồng tại " + point.ToString("F4"));
            }
        }

        [Test]
        public void TiltedCut_OfParaboloid_IsClosedEllipse()
        {
            // x + z = 1. Thế z = x² + y²: (x + ½)² + y² = 5/4.
            var segments = new List<Vector2[]>();
            Assert.IsNull(_section.Draw("x^2 + y^2", 2f, 4f));
            Assert.IsNull(_section.ParsePlane("x + z = 1", out var normal, out var value));
            _section.Cut(normal, value, segments);

            Assert.IsNotEmpty(segments);
            var frame = new SectionFrame(normal);
            var points = segments.SelectMany(segment => segment).ToArray();
            foreach (var point in points)
            {
                var p = frame.Normal * (value / normal.magnitude) + frame.U * point.x + frame.V * point.y;
                Assert.AreEqual(1f, p.x + p.z, 1e-4f);
                Assert.AreEqual(1.25f, (p.x + .5f) * (p.x + .5f) + p.y * p.y, 0.01f);
                Assert.AreEqual(2, points.Count(other => (other - point).sqrMagnitude < 1e-10f));
            }

            var plane = _graph.transform.Find("Plane");
            var localNormal = new Vector3(frame.Normal.x, frame.Normal.z, frame.Normal.y);
            Assert.Less(Vector3.Angle(localNormal, plane.localRotation * Vector3.forward), 0.1f);
        }

        [Test]
        public void TiltedHide_KeepsOnlyRequestedSide()
        {
            Assert.IsNull(_section.Draw("x^2 - y^2", 2f, 4f));
            _section.SetHiddenHalf(HiddenHalf.Above);
            _section.Cut(new Vector3(1f, 2f, 3f), 0.3f, new List<Vector2[]>());
            var normal = new Vector3(1f, 3f, 2f); // (x, y, z) toán → (x, z, y) Unity
            var half = _graph.GetComponent<MeshFilter>().sharedMesh;
            var vertices = half.vertices;
            Assert.IsNotEmpty(half.triangles);
            foreach (var index in half.triangles)
            {
                Assert.LessOrEqual(Vector3.Dot(normal, vertices[index]), 0.3f + 1e-4f);
            }
        }

        [TestCase("sqrt(x^2 + y^2 - 9)")] // chỉ xác định ngoài miền vẽ
        [TestCase("x^2 + y^2 + 5")] // vượt giới hạn z
        [TestCase("sin(")] // sai cú pháp
        public void Draw_NothingToShow_ReturnsErrorAndKeepsOldSurface(string expression)
        {
            Assert.IsNull(_section.Draw("x^2 + y^2", 2f, 4f));
            var surface = _graph.GetComponent<SurfaceRenderer>();
            var mesh = _graph.GetComponent<MeshFilter>().sharedMesh;
            var vertices = mesh.vertices;
            Assert.IsNotEmpty(_section.Draw(expression, 1f, 3f));
            CollectionAssert.AreEqual(vertices, mesh.vertices);
            Assert.AreEqual(2f, surface.Range);
            Assert.AreEqual(4f, surface.ZLimit);
            Assert.AreEqual(1f, surface.Height(1f, 0f), 1e-5f);
        }

        [Test]
        public void Draw_RecordsTimingForAllGridPoints()
        {
            Assert.IsNull(_section.Draw("sin(x)cos(y)", 2f, 4f));
            Assert.AreEqual(65 * 65, _section.LastDraw.PointCount);
            Assert.Greater(_section.LastDraw.EvaluateMs, 0d);
        }

        [Test]
        public void Cut_PlaneBelowSurface_ClearsPreviousSegments()
        {
            var segments = new List<Vector2[]>();
            Assert.IsNull(_section.Draw("x^2 + y^2", 2f, 4f));
            _section.Cut(SectionAxis.Z, 1f, segments);
            _section.Cut(SectionAxis.Z, -1f, segments);
            Assert.IsEmpty(segments);
        }

        // Mặt không chạm ±zLimit vẫn dùng hết dải màu.
        [TestCase("2*x", -4f, 4f)]
        [TestCase("x^2 + y^2", 0f, 4f)]
        [TestCase("x/2", -1f, 1f)]
        public void HeightColoring_MapsSurfaceExtremesToRampEnds(string expression, float min, float max)
        {
            Assert.IsNull(_section.Draw(expression, 2f, 4f));
            var mesh = _graph.GetComponent<MeshFilter>().sharedMesh;
            var vertices = mesh.vertices;
            var uv = mesh.uv;
            const float halfTexel = 0.5f / 11f;
            for (var i = 0; i < vertices.Length; i++)
            {
                var expected = Mathf.Lerp(halfTexel, 1f - halfTexel, (vertices[i].y - min) / (max - min));
                Assert.AreEqual(expected, uv[i].x, 1e-5f);
            }
        }

        [TestCase("1")]
        [TestCase("sin(x)^2 + cos(x)^2")]
        public void HeightColoring_FlatSurface_UsesMiddleColor(string expression)
        {
            Assert.IsNull(_section.Draw(expression, 2f, 4f));
            foreach (var uv in _graph.GetComponent<MeshFilter>().sharedMesh.uv)
            {
                Assert.AreEqual(0.5f, uv.x, 1e-5f);
            }
        }

        [Test]
        public void HeightColoring_OutsideDomain_HasFiniteUv()
        {
            Assert.IsNull(_section.Draw("sqrt(x)", 2f, 4f));
            foreach (var uv in _graph.GetComponent<MeshFilter>().sharedMesh.uv)
            {
                Assert.That(uv.x, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void HeightColoring_TogglesMaterialOverride()
        {
            var renderer = _graph.GetComponent<MeshRenderer>();
            Assert.IsFalse(renderer.HasPropertyBlock());

            _section.SetHeightColoring(true);
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            var ramp = block.GetTexture("_BaseMap");
            Assert.IsNotNull(ramp);
            Assert.AreEqual(Color.white, block.GetColor("_BaseColor"));

            _section.SetHeightColoring(false);
            Assert.IsFalse(renderer.HasPropertyBlock());
            Object.DestroyImmediate(ramp);
        }

        // c = 0,3 cắt ngang tam giác; c = 0,5 đi đúng qua đỉnh lưới (bước lưới 1/16).
        [TestCase(SectionAxis.X, 0.3f, HiddenHalf.Above)]
        [TestCase(SectionAxis.Y, 0.3f, HiddenHalf.Above)]
        [TestCase(SectionAxis.Z, 0.3f, HiddenHalf.Above)]
        [TestCase(SectionAxis.X, 0.5f, HiddenHalf.Above)]
        [TestCase(SectionAxis.Y, 0.5f, HiddenHalf.Above)]
        [TestCase(SectionAxis.Z, 0.5f, HiddenHalf.Above)]
        [TestCase(SectionAxis.X, 0.3f, HiddenHalf.Below)]
        [TestCase(SectionAxis.Y, 0.3f, HiddenHalf.Below)]
        [TestCase(SectionAxis.Z, 0.3f, HiddenHalf.Below)]
        [TestCase(SectionAxis.X, 0.5f, HiddenHalf.Below)]
        [TestCase(SectionAxis.Y, 0.5f, HiddenHalf.Below)]
        [TestCase(SectionAxis.Z, 0.5f, HiddenHalf.Below)]
        public void HideHalf_KeepsOneSideAndEdgeMatchesSection(SectionAxis axis, float c, HiddenHalf hidden)
        {
            var segments = new List<Vector2[]>();
            Assert.IsNull(_section.Draw("x^2 - y^2", 2f, 4f));
            var filter = _graph.GetComponent<MeshFilter>();
            var full = filter.sharedMesh;
            var fullArea = Area(full);
            _section.SetHiddenHalf(hidden);
            _section.Cut(axis, c, segments);

            var half = filter.sharedMesh;
            Assert.AreNotSame(full, half);
            var component = axis == SectionAxis.X ? 0 : axis == SectionAxis.Z ? 1 : 2;
            var normal = Vector3.zero;
            normal[component] = 1f;
            var keptSign = hidden == HiddenHalf.Below ? 1 : -1;
            var vertices = half.vertices;
            var onPlane = new List<Vector3>();
            foreach (var index in half.triangles)
            {
                var distance = (vertices[index][component] - c) * keptSign;
                Assert.GreaterOrEqual(distance, -1e-5f);
                if (distance < 1e-5f) onPlane.Add(vertices[index]);
            }

            // Mọi đầu mút của thiết diện đều nằm trên mép cắt.
            Assert.IsNotEmpty(segments);
            foreach (var point in segments.SelectMany(segment => segment))
            {
                var expected = axis == SectionAxis.X ? new Vector3(c, point.y, point.x)
                    : axis == SectionAxis.Y ? new Vector3(point.x, point.y, c)
                    : new Vector3(point.x, c, point.y);
                Assert.IsTrue(onPlane.Any(v => (v - expected).sqrMagnitude < 1e-10f), "Hở mép tại " + expected);
            }

            // Hai nửa ghép lại đủ diện tích: không hở, không chồng tam giác.
            var other = new List<int>();
            var v3 = new List<Vector3>(full.vertices);
            SectionGeometry.Clip(new List<int>(full.triangles), v3, new List<Vector3>(full.normals),
                new List<Vector2>(full.uv), normal, c, keptSign > 0, other);
            var otherArea = Area(v3, other);
            Assert.AreEqual(fullArea, Area(half) + otherArea, fullArea * 1e-4f);
        }

        [Test]
        public void HideHalf_Off_RestoresFullSurface()
        {
            var segments = new List<Vector2[]>();
            Assert.IsNull(_section.Draw("x^2 + y^2", 2f, 4f));
            var filter = _graph.GetComponent<MeshFilter>();
            var full = filter.sharedMesh;
            var triangleCount = full.triangles.Length;
            _section.Cut(SectionAxis.X, 0.3f, segments);
            _section.SetHiddenHalf(HiddenHalf.Above);
            Assert.Less(filter.sharedMesh.triangles.Length, triangleCount);
            _section.Cut(SectionAxis.Y, -0.3f, segments);
            _section.SetHiddenHalf(HiddenHalf.None);

            Assert.AreSame(full, filter.sharedMesh);
            Assert.AreEqual(triangleCount, full.triangles.Length);
        }

        private static float Area(Mesh mesh) => Area(mesh.vertices, mesh.triangles);

        private static float Area(IReadOnlyList<Vector3> vertices, IReadOnlyList<int> triangles)
        {
            var area = 0f;
            for (var i = 0; i < triangles.Count; i += 3)
            {
                var a = vertices[triangles[i]];
                area += Vector3.Cross(vertices[triangles[i + 1]] - a, vertices[triangles[i + 2]] - a).magnitude / 2f;
            }
            return area;
        }
    }
}
