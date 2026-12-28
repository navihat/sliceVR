using System.Globalization;
using TMPro;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Điều phối bảng 2D thiết diện (S3-13): hiển thị đồ thị 2D, nhãn hai trục và chuỗi công thức lát cắt.
    /// </summary>
    public class SlicePlot2DPanel : MonoBehaviour
    {
        [SerializeField] private SlicePlot2DGraphic _plotGraphic;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _formulaText;
        [SerializeField] private TMP_Text _horizontalAxisText;
        [SerializeField] private TMP_Text _verticalAxisText;
        [SerializeField] private TMP_Text _boundsText;
        [SerializeField] private TMP_Text _emptyStateText;

        public void Configure(
            SlicePlot2DGraphic plotGraphic,
            TMP_Text titleText,
            TMP_Text formulaText,
            TMP_Text horizontalAxisText,
            TMP_Text verticalAxisText,
            TMP_Text boundsText,
            TMP_Text emptyStateText)
        {
            _plotGraphic = plotGraphic;
            _titleText = titleText;
            _formulaText = formulaText;
            _horizontalAxisText = horizontalAxisText;
            _verticalAxisText = verticalAxisText;
            _boundsText = boundsText;
            _emptyStateText = emptyStateText;
        }

        public void Render(SlicePlotData data)
        {
            if (data == null)
            {
                return;
            }

            if (_plotGraphic != null)
            {
                _plotGraphic.SetData(data);
            }

            if (_titleText != null)
            {
                _titleText.text = data.Axis == SliceAxisType.Z && data.PlaneNormal == null
                    ? "Đường đồng mức 2D"
                    : "Thiết diện 2D";
            }

            if (_formulaText != null)
            {
                _formulaText.text = string.IsNullOrEmpty(data.FormulaText)
                    ? "Chưa có công thức lát cắt"
                    : data.FormulaText;
            }

            if (_horizontalAxisText != null)
            {
                _horizontalAxisText.text = data.HorizontalAxisLabel;
            }

            if (_verticalAxisText != null)
            {
                _verticalAxisText.text = data.VerticalAxisLabel;
            }

            if (_boundsText != null)
            {
                _boundsText.text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} [{1:0.#}, {2:0.#}]  |  {3} [{4:0.#}, {5:0.#}]",
                    data.HorizontalAxisLabel,
                    data.MinHorizontal,
                    data.MaxHorizontal,
                    data.VerticalAxisLabel,
                    data.MinVertical,
                    data.MaxVertical);
            }

            if (_emptyStateText != null)
            {
                var isEmpty = data.Segments == null || data.Segments.Count == 0;
                _emptyStateText.gameObject.SetActive(isEmpty);
                if (isEmpty)
                {
                    _emptyStateText.text = "Mặt phẳng cắt không giao mặt cong trong miền vẽ.";
                }
            }
        }
    }
}
