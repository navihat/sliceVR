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
        public void Cut_PlaneBelowSurface_ClearsPreviousSegments()
        {
            var segments = new List<Vector2[]>();
            Assert.IsNull(_section.Draw("x^2 + y^2", 2f, 4f));
            _section.Cut(SectionAxis.Z, 1f, segments);
            _section.Cut(SectionAxis.Z, -1f, segments);
            Assert.IsEmpty(segments);
        }

        [Test]
        public void HeightColoring_MapsZLimitsToRampEnds()
        {
            // z = 2x chạm đúng ±zLimit ở hai biên x = ±2.
            Assert.IsNull(_section.Draw("2*x", 2f, 4f));
            var mesh = _graph.GetComponent<MeshFilter>().sharedMesh;
            var vertices = mesh.vertices;
            var uv = mesh.uv;
            const float halfTexel = 0.5f / 11f;
            for (var i = 0; i < vertices.Length; i++)
            {
                var expected = Mathf.Lerp(halfTexel, 1f - halfTexel, (vertices[i].y + 4f) / 8f);
                Assert.AreEqual(expected, uv[i].x, 1e-5f);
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
    }
}
