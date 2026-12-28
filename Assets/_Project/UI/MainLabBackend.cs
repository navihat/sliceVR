using System;
using System.Diagnostics;
using System.Globalization;
using SliceVR.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SliceVR.UI
{
    /// <summary>Bảng điều khiển dùng mặt và giao tuyến thực qua hợp đồng Core.</summary>
    public sealed class MainLabBackend : ILabBackend
    {
        private readonly IGraphSection _graph;
        private readonly IModelYaw _model;
        private readonly IStereoControl _stereo;
        private readonly IViewRecenter _view;
        private readonly SlicePlotData _plot = new SlicePlotData();
        private FunctionPreset _preset;
        private float _p;
        public event Action<SlicePlotData> SlicePlotUpdated;

        public DrawTiming LastDraw => _graph.LastDraw;

        /// <summary>Tổng thời gian đổi hàm gần nhất: tính mặt, cắt lại và cập nhật bảng 2D.</summary>
        public double LastFunctionMs { get; private set; }

        public MainLabBackend(IGraphSection graph, IModelYaw model, IStereoControl stereo, IViewRecenter view)
        {
            _graph = graph;
            _model = model;
            _stereo = stereo;
            _view = view;
        }

        public string SetFunction(FunctionPreset preset, float parameterP)
        {
            if (preset == null) return "Chưa chọn hàm số.";
            var clock = Stopwatch.StartNew();
            string expression = preset.Expression;
            if (preset.HasParameterP)
                expression = expression.Replace("p", "(" + parameterP.ToString(CultureInfo.InvariantCulture) + ")");
            string error = _graph.Draw(expression, preset.Range, preset.ZLimit);
            if (error != null) return error;
            _preset = preset;
            _p = parameterP;
            UpdateSection();
            LastFunctionMs = clock.Elapsed.TotalMilliseconds;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[Graph] z = {0} | {1} điểm | biên dịch {2:0.00} ms | tính điểm {3:0.00} ms | dựng lưới {4:0.00} ms | tổng {5:0.00} ms",
                expression, LastDraw.PointCount, LastDraw.CompileMs, LastDraw.EvaluateMs, LastDraw.MeshMs, LastFunctionMs));
            return null;
        }

        public void SetParameterP(float p)
        {
            if (_preset != null && _preset.HasParameterP && _p != p) SetFunction(_preset, p);
        }

        public void SetSliceAxis(SliceAxisType axis)
        {
            if (_plot.Axis == axis && _plot.PlaneNormal == null) return;
            _plot.Axis = axis;
            _plot.PlaneNormal = null;
            UpdateSection();
        }

        public void SetSliceValue(float c)
        {
            if (_plot.SliceValue == c) return;
            _plot.SliceValue = c;
            UpdateSection();
        }

        /// <summary>Đọc phương trình mặt phẳng. Trả về lỗi tiếng Việt hoặc null nếu thành công.</summary>
        public string ParsePlane(string equation, out Vector3 normal, out float value) =>
            _graph.ParsePlane(equation, out normal, out value);

        /// <summary>Cắt bằng mặt phẳng tự nhập đến khi gọi SetSliceAxis.</summary>
        public void SetSlicePlane(Vector3 normal, float value)
        {
            _plot.PlaneNormal = normal;
            _plot.SliceValue = value;
            UpdateSection();
        }

        private void UpdateSection()
        {
            if (_preset == null) return;
            var normal = _plot.PlaneNormal ?? SectionFrame.AxisNormal((SectionAxis)_plot.Axis);
            var frame = new SectionFrame(normal);
            _plot.HorizontalAxisLabel = AxisLabel(frame.U, "u");
            _plot.VerticalAxisLabel = AxisLabel(frame.V, "v");
            _plot.MaxHorizontal = SectionFrame.Extent(frame.U, _preset.Range, _preset.ZLimit);
            _plot.MinHorizontal = -_plot.MaxHorizontal;
            _plot.MaxVertical = SectionFrame.Extent(frame.V, _preset.Range, _preset.ZLimit);
            _plot.MinVertical = -_plot.MaxVertical;
            _plot.FormulaText = _plot.PlaneNormal != null
                ? SlicePlotData.BuildPlaneText(normal, _plot.SliceValue)
                : SlicePlotData.BuildFormulaText(_preset, _plot.Axis, _plot.SliceValue, _p);
            _graph.Cut(normal, _plot.SliceValue, _plot.Segments);
            SlicePlotUpdated?.Invoke(_plot);
        }

        // Trục 2D trùng trục tọa độ thì dùng tên x, y, z; nếu không thì là trục riêng u, v của mặt cắt.
        private static string AxisLabel(Vector3 direction, string other) =>
            direction.x > 0.9999f ? "x" : direction.y > 0.9999f ? "y" : direction.z > 0.9999f ? "z" : other;

        public SlicePlotData GetCurrentSlicePlot() => _plot;
        public void SetModelRotationYaw(float degrees) => _model.SetModelRotationYaw(degrees);
        public void RecenterView() => _view?.TryRecenter();
        public void SetStereoEnabled(bool enabled) => _stereo?.SetStereo(enabled);
        public void SetHiddenHalf(HiddenHalf hidden) => _graph.SetHiddenHalf(hidden);
        public void SetHeightColoring(bool enabled) => _graph.SetHeightColoring(enabled);
    }
}
