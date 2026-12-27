using System;
using System.Globalization;
using SliceVR.Core;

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
            string expression = preset.Expression;
            if (preset.HasParameterP)
                expression = expression.Replace("p", "(" + parameterP.ToString(CultureInfo.InvariantCulture) + ")");
            string error = _graph.Draw(expression, preset.Range, preset.ZLimit);
            if (error != null) return error;
            _preset = preset;
            _p = parameterP;
            UpdateSection();
            return null;
        }

        public void SetParameterP(float p)
        {
            if (_preset != null && _preset.HasParameterP && _p != p) SetFunction(_preset, p);
        }

        public void SetSliceAxis(SliceAxisType axis)
        {
            if (_plot.Axis == axis) return;
            _plot.Axis = axis;
            UpdateSection();
        }

        public void SetSliceValue(float c)
        {
            if (_plot.SliceValue == c) return;
            _plot.SliceValue = c;
            UpdateSection();
        }

        private void UpdateSection()
        {
            if (_preset == null) return;
            bool z = _plot.Axis == SliceAxisType.Z;
            _plot.HorizontalAxisLabel = _plot.Axis == SliceAxisType.X ? "y" : "x";
            _plot.VerticalAxisLabel = z ? "y" : "z";
            _plot.MaxHorizontal = _preset.Range;
            _plot.MinHorizontal = -_plot.MaxHorizontal;
            _plot.MaxVertical = z ? _preset.Range : _preset.ZLimit;
            _plot.MinVertical = -_plot.MaxVertical;
            _plot.FormulaText = SlicePlotData.BuildFormulaText(_preset, _plot.Axis, _plot.SliceValue, _p);
            _graph.Cut((SectionAxis)_plot.Axis, _plot.SliceValue, _plot.Segments);
            SlicePlotUpdated?.Invoke(_plot);
        }

        public SlicePlotData GetCurrentSlicePlot() => _plot;
        public void SetModelRotationYaw(float degrees) => _model.SetModelRotationYaw(degrees);
        public void RecenterView() => _view?.TryRecenter();
        public void SetStereoEnabled(bool enabled) => _stereo?.SetStereo(enabled);
        // Hai tùy chọn này được ẩn cho tới khi Graphing hỗ trợ vật liệu tương ứng.
        public void SetHideHalfSurface(bool hideHalf) { }
        public void SetHeightColoring(bool enabled) { }
    }
}
