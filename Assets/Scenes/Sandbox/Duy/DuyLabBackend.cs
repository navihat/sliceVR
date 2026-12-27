using System;
using System.Collections.Generic;
using System.Globalization;
using SliceVR.Core;
using SliceVR.Graphing;
using SliceVR.UI;
using SliceVR.XR;
using UnityEngine;

namespace SliceVR.Sandbox
{
    // Chỉ dùng ở sandbox. Dùng cùng các đoạn của bảng 2D cho đường cắt 3D
    // trong khi chờ bộ tạo thiết diện chính thức của Graphing.
    public sealed class DuyLabBackend : MonoBehaviour, ILabBackend
    {
        private readonly MockLabBackend _plot = new MockLabBackend();
        private readonly List<Vector3> _points = new List<Vector3>(256);
        private readonly List<int> _indices = new List<int>(512);
        private SurfaceRenderer _surface;
        private Transform _plane;
        private Mesh _curve;
        private GraphBoxManipulator _box;
        private IStereoControl _stereo;
        private IViewRecenter _view;
        private FunctionPreset _preset;
        private float _parameter;
        private SliceAxisType _axis;
        private float _value;

        public event Action<SlicePlotData> SlicePlotUpdated;
        public SlicePlotData GetCurrentSlicePlot() => _plot.GetCurrentSlicePlot();

        public void Bind(Transform graph, GraphBoxManipulator box, IStereoControl stereo, IViewRecenter view)
        {
            _box = box;
            _stereo = stereo;
            _view = view;
            _surface = graph.GetComponent<SurfaceRenderer>();
            _plane = graph.Find("SlicePlane");
            var original = graph.GetComponentInChildren<SliceRenderer>();
            original.enabled = false;
            var line = original.GetComponent<LineRenderer>();
            line.enabled = false;
            var curve = new GameObject("Lab slice", typeof(MeshFilter), typeof(MeshRenderer));
            curve.transform.SetParent(graph, false);
            curve.GetComponent<MeshRenderer>().sharedMaterial = line.sharedMaterial;
            _curve = new Mesh { name = "Lab slice segments" };
            _curve.MarkDynamic();
            curve.GetComponent<MeshFilter>().sharedMesh = _curve;
            _plot.SlicePlotUpdated += DrawSlice;
        }

        public string SetFunction(FunctionPreset preset, float parameterP)
        {
            if (preset == null) return "Chưa chọn hàm mẫu.";
            var expression = preset.Expression;
            if (preset.HasParameterP)
                expression = expression.Replace("p", "(" + parameterP.ToString(CultureInfo.InvariantCulture) + ")");
            var error = _surface.Draw(expression, preset.Range, preset.ZLimit);
            if (error != null) return error;
            _preset = preset;
            _parameter = parameterP;
            return _plot.SetFunction(preset, parameterP);
        }

        public void SetParameterP(float p)
        {
            if (_preset != null && _preset.HasParameterP && p != _parameter) SetFunction(_preset, p);
        }

        public void SetSliceAxis(SliceAxisType axis)
        {
            if (_axis == axis) return;
            _axis = axis;
            _plot.SetSliceAxis(axis);
        }

        public void SetSliceValue(float c)
        {
            if (_value == c) return;
            _value = c;
            _plot.SetSliceValue(c);
        }

        public void SetModelRotationYaw(float yawDegrees)
        {
            float delta = Mathf.DeltaAngle(_box.Yaw, yawDegrees);
            if (delta != 0) _box.RotateContinuous(delta, 0);
        }

        public void RecenterView() => _view?.TryRecenter();
        public void SetStereoEnabled(bool enabled) => _stereo.SetStereo(enabled);
        // Hai nút vật liệu bị vô hiệu hoá ở bản thử, chờ shader của Graphing.
        public void SetHideHalfSurface(bool hideHalf) { }
        public void SetHeightColoring(bool enabled) { }

        private void DrawSlice(SlicePlotData data)
        {
            float c = data.SliceValue;
            bool x = data.Axis == SliceAxisType.X;
            bool z = data.Axis == SliceAxisType.Z;
            _plane.localPosition = z ? Vector3.up * c : x ? Vector3.right * c : Vector3.forward * c;
            _plane.localRotation = z ? Quaternion.Euler(90, 0, 0) :
                x ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
            _plane.localScale = new Vector3(2 * _surface.Range, 2 * (z ? _surface.Range : _surface.ZLimit), 1);
            _points.Clear();
            _indices.Clear();
            foreach (var segment in data.Segments)
            {
                for (int i = 0; i < segment.Length; i++)
                {
                    var p = segment[i];
                    if (i > 0)
                    {
                        _indices.Add(_points.Count - 1);
                        _indices.Add(_points.Count);
                    }
                    _points.Add(z ? new Vector3(p.x, c, p.y) :
                        x ? new Vector3(c, p.y, p.x) : new Vector3(p.x, p.y, c));
                }
            }
            _curve.Clear();
            _curve.SetVertices(_points);
            _curve.SetIndices(_indices, MeshTopology.Lines, 0);
            SlicePlotUpdated?.Invoke(data);
        }

        private void OnDestroy()
        {
            _plot.SlicePlotUpdated -= DrawSlice;
            if (_curve) Destroy(_curve);
        }
    }
}
