using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Backend dữ liệu giả cho phép Hùng kiểm thử toàn bộ bảng điều khiển và bảng 2D thiết diện
    /// (kể cả đường đồng mức z = c) trong scene Sandbox khi chưa merge SliceVR.Core (S3-06).
    /// </summary>
    public sealed class MockLabBackend : ILabBackend
    {
        private const int CurveSamples = 129;
        private const int ContourGrid = 32;

        private FunctionPreset _preset = FunctionCatalog.CreateDefaultPresets()[0];
        private float _parameterP = 1f;
        private SliceAxisType _axis = SliceAxisType.X;
        private float _sliceValue;
        private SlicePlotData _latestPlot;

        public float LastYawDegrees { get; private set; }
        public bool HideHalfSurface { get; private set; }
        public bool HeightColoring { get; private set; } = true;
        public bool StereoEnabled { get; private set; } = true;
        public int RecenterCount { get; private set; }

        public event Action<SlicePlotData> SlicePlotUpdated;

        public string SetFunction(FunctionPreset preset, float parameterP)
        {
            if (preset == null)
            {
                return "Chưa chọn hàm số hợp lệ.";
            }

            _preset = preset;
            _parameterP = parameterP;
            RebuildPlot();
            return null;
        }

        public void SetParameterP(float parameterP)
        {
            _parameterP = parameterP;
            RebuildPlot();
        }

        public void SetSliceAxis(SliceAxisType axis)
        {
            _axis = axis;
            RebuildPlot();
        }

        public void SetSliceValue(float c)
        {
            _sliceValue = c;
            RebuildPlot();
        }

        public void SetModelRotationYaw(float yawDegrees)
        {
            LastYawDegrees = yawDegrees;
        }

        public void SetHideHalfSurface(bool hideHalf)
        {
            HideHalfSurface = hideHalf;
        }

        public void SetHeightColoring(bool enabled)
        {
            HeightColoring = enabled;
        }

        public void SetStereoEnabled(bool enabled)
        {
            StereoEnabled = enabled;
        }

        public void RecenterView()
        {
            RecenterCount++;
        }

        public SlicePlotData GetCurrentSlicePlot()
        {
            if (_latestPlot == null)
            {
                RebuildPlot();
            }

            return _latestPlot;
        }

        private void RebuildPlot()
        {
            var range = _preset.Range;
            var zLimit = _preset.ZLimit;
            var data = new SlicePlotData
            {
                Axis = _axis,
                SliceValue = _sliceValue,
                FormulaText = BuildFormulaText(_preset, _axis, _sliceValue, _parameterP)
            };

            if (_axis == SliceAxisType.X)
            {
                data.HorizontalAxisLabel = "y";
                data.VerticalAxisLabel = "z";
                data.MinHorizontal = -range;
                data.MaxHorizontal = range;
                data.MinVertical = -zLimit;
                data.MaxVertical = zLimit;
                Sample1DSlice(data, range, zLimit, isXFixed: true);
            }
            else if (_axis == SliceAxisType.Y)
            {
                data.HorizontalAxisLabel = "x";
                data.VerticalAxisLabel = "z";
                data.MinHorizontal = -range;
                data.MaxHorizontal = range;
                data.MinVertical = -zLimit;
                data.MaxVertical = zLimit;
                Sample1DSlice(data, range, zLimit, isXFixed: false);
            }
            else
            {
                data.HorizontalAxisLabel = "x";
                data.VerticalAxisLabel = "y";
                data.MinHorizontal = -range;
                data.MaxHorizontal = range;
                data.MinVertical = -range;
                data.MaxVertical = range;
                SampleContourMarchingSquares(data, range, _sliceValue);
            }

            _latestPlot = data;
            SlicePlotUpdated?.Invoke(data);
        }

        private void Sample1DSlice(SlicePlotData data, float range, float zLimit, bool isXFixed)
        {
            var current = new List<Vector2>(CurveSamples);
            for (var i = 0; i < CurveSamples; i++)
            {
                var t = -range + 2f * range * i / (CurveSamples - 1);
                var x = isXFixed ? _sliceValue : t;
                var y = isXFixed ? t : _sliceValue;
                var z = Evaluate(x, y);

                if (!float.IsNaN(z) && !float.IsInfinity(z) && Mathf.Abs(z) <= zLimit)
                {
                    current.Add(new Vector2(t, z));
                }
                else if (current.Count >= 2)
                {
                    data.Segments.Add(current.ToArray());
                    current.Clear();
                }
                else
                {
                    current.Clear();
                }
            }

            if (current.Count >= 2)
            {
                data.Segments.Add(current.ToArray());
            }
        }

        private void SampleContourMarchingSquares(SlicePlotData data, float range, float isoLevel)
        {
            var n = ContourGrid;
            var values = new float[n + 1, n + 1];
            for (var j = 0; j <= n; j++)
            {
                var y = -range + 2f * range * j / n;
                for (var i = 0; i <= n; i++)
                {
                    var x = -range + 2f * range * i / n;
                    values[i, j] = Evaluate(x, y) - isoLevel;
                }
            }

            var crossings = new Vector2[4];
            for (var j = 0; j < n; j++)
            {
                var y0 = -range + 2f * range * j / n;
                var y1 = -range + 2f * range * (j + 1) / n;
                for (var i = 0; i < n; i++)
                {
                    var x0 = -range + 2f * range * i / n;
                    var x1 = -range + 2f * range * (i + 1) / n;

                    var v00 = values[i, j];
                    var v10 = values[i + 1, j];
                    var v11 = values[i + 1, j + 1];
                    var v01 = values[i, j + 1];

                    if (float.IsNaN(v00) || float.IsNaN(v10) || float.IsNaN(v11) || float.IsNaN(v01))
                    {
                        continue;
                    }

                    var count = 0;
                    if (TryInterpolateEdge(x0, y0, v00, x1, y0, v10, out var p)) crossings[count++] = p;
                    if (TryInterpolateEdge(x1, y0, v10, x1, y1, v11, out p)) crossings[count++] = p;
                    if (TryInterpolateEdge(x1, y1, v11, x0, y1, v01, out p)) crossings[count++] = p;
                    if (TryInterpolateEdge(x0, y1, v01, x0, y0, v00, out p)) crossings[count++] = p;

                    if (count == 2)
                    {
                        data.Segments.Add(new[] { crossings[0], crossings[1] });
                    }
                    else if (count == 4)
                    {
                        data.Segments.Add(new[] { crossings[0], crossings[1] });
                        data.Segments.Add(new[] { crossings[2], crossings[3] });
                    }
                }
            }
        }

        private static bool TryInterpolateEdge(
            float x0, float y0, float v0,
            float x1, float y1, float v1,
            out Vector2 point)
        {
            if ((v0 > 0f && v1 > 0f) || (v0 < 0f && v1 < 0f))
            {
                point = default;
                return false;
            }

            var diff = v1 - v0;
            var t = Mathf.Abs(diff) > 1e-6f ? Mathf.Clamp01(-v0 / diff) : 0.5f;
            point = new Vector2(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t));
            return true;
        }

        private float Evaluate(float x, float y)
        {
            var expr = _preset.Expression;
            if (string.Equals(expr, "x^2 - y^2", StringComparison.OrdinalIgnoreCase))
            {
                return x * x - y * y;
            }

            if (string.Equals(expr, "x^2 + y^2", StringComparison.OrdinalIgnoreCase))
            {
                return x * x + y * y;
            }

            if (string.Equals(expr, "sin(x)*cos(y)", StringComparison.OrdinalIgnoreCase))
            {
                return Mathf.Sin(x) * Mathf.Cos(y);
            }

            if (string.Equals(expr, "sqrt(x^2 + y^2)", StringComparison.OrdinalIgnoreCase))
            {
                return Mathf.Sqrt(x * x + y * y);
            }

            if (string.Equals(expr, "x^2 + p*y^2", StringComparison.OrdinalIgnoreCase))
            {
                return x * x + _parameterP * y * y;
            }

            return x * x - y * y;
        }

        public static string BuildFormulaText(FunctionPreset preset, SliceAxisType axis, float c, float p)
        {
            var cStr = c.ToString("0.00", CultureInfo.InvariantCulture);
            var expr = preset != null ? preset.Expression : "x^2 - y^2";

            if (axis == SliceAxisType.Z)
            {
                var rhs = preset != null ? preset.DisplayFormula.Replace("z = ", string.Empty) : expr;
                if (preset != null && preset.HasParameterP)
                {
                    rhs = rhs.Replace("p", p.ToString("0.##", CultureInfo.InvariantCulture));
                }

                return "z = " + cStr + "  →  " + rhs + " = " + cStr;
            }

            var fixedAxis = axis == SliceAxisType.X ? "x" : "y";
            var cSqStr = (c * c).ToString("0.00", CultureInfo.InvariantCulture);

            if (string.Equals(expr, "x^2 - y^2", StringComparison.OrdinalIgnoreCase))
            {
                return axis == SliceAxisType.X
                    ? "x = " + cStr + "  →  z = " + cSqStr + " − y²"
                    : "y = " + cStr + "  →  z = x² − " + cSqStr;
            }

            if (string.Equals(expr, "x^2 + y^2", StringComparison.OrdinalIgnoreCase))
            {
                return axis == SliceAxisType.X
                    ? "x = " + cStr + "  →  z = " + cSqStr + " + y²"
                    : "y = " + cStr + "  →  z = x² + " + cSqStr;
            }

            if (string.Equals(expr, "sin(x)*cos(y)", StringComparison.OrdinalIgnoreCase))
            {
                return axis == SliceAxisType.X
                    ? "x = " + cStr + "  →  z = sin(" + cStr + ")·cos(y)"
                    : "y = " + cStr + "  →  z = sin(x)·cos(" + cStr + ")";
            }

            if (string.Equals(expr, "sqrt(x^2 + y^2)", StringComparison.OrdinalIgnoreCase))
            {
                return axis == SliceAxisType.X
                    ? "x = " + cStr + "  →  z = √(" + cSqStr + " + y²)"
                    : "y = " + cStr + "  →  z = √(x² + " + cSqStr + ")";
            }

            if (string.Equals(expr, "x^2 + p*y^2", StringComparison.OrdinalIgnoreCase))
            {
                var pStr = p.ToString("0.##", CultureInfo.InvariantCulture);
                return axis == SliceAxisType.X
                    ? "x = " + cStr + "  →  z = " + cSqStr + " + (" + pStr + ")·y²"
                    : "y = " + cStr + "  →  z = x² + (" + pStr + ")·" + cSqStr;
            }

            return fixedAxis + " = " + cStr + "  →  " + (preset != null ? preset.DisplayFormula : expr);
        }
    }
}
