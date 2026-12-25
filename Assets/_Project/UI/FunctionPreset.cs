using System;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Mô tả một hàm mẫu z = f(x, y) hiển thị trong bảng chọn hàm.
    /// </summary>
    [Serializable]
    public class FunctionPreset
    {
        [Tooltip("Tên tiếng Việt hiển thị trên nút")]
        [SerializeField] private string _displayName = "Yên ngựa";

        [Tooltip("Biểu thức hiển thị đẹp cho người dùng")]
        [SerializeField] private string _displayFormula = "z = x² − y²";

        [Tooltip("Biểu thức truyền vào NCalc / SurfaceRenderer")]
        [SerializeField] private string _expression = "x^2 - y^2";

        [Tooltip("Ghi chú ngắn về ý nghĩa toán học")]
        [SerializeField] private string _learningNote = "Điểm yên ngựa tại (0, 0): cắt theo x úp xuống, cắt theo y ngửa lên";

        [SerializeField] private float _range = 2f;
        [SerializeField] private float _zLimit = 4f;
        [SerializeField] private bool _hasParameterP;
        [SerializeField] private float _pMin = -1f;
        [SerializeField] private float _pMax = 1f;
        [SerializeField] private float _pDefault = 1f;

        public string DisplayName => _displayName;
        public string DisplayFormula => _displayFormula;
        public string Expression => _expression;
        public string LearningNote => _learningNote;
        public float Range => _range;
        public float ZLimit => _zLimit;
        public bool HasParameterP => _hasParameterP;
        public float PMin => _pMin;
        public float PMax => _pMax;
        public float PDefault => _pDefault;

        public FunctionPreset()
        {
        }

        public FunctionPreset(
            string displayName,
            string displayFormula,
            string expression,
            string learningNote,
            float range = 2f,
            float zLimit = 4f,
            bool hasParameterP = false,
            float pMin = -1f,
            float pMax = 1f,
            float pDefault = 1f)
        {
            _displayName = displayName;
            _displayFormula = displayFormula;
            _expression = expression;
            _learningNote = learningNote;
            _range = range;
            _zLimit = zLimit;
            _hasParameterP = hasParameterP;
            _pMin = pMin;
            _pMax = pMax;
            _pDefault = pDefault;
        }
    }
}
