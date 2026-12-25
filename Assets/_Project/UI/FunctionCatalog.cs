using System.Collections.Generic;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Danh sách hàm mẫu z = f(x, y) lưu trong ScriptableObject theo quy ước dự án.
    /// </summary>
    [CreateAssetMenu(fileName = "FunctionCatalog", menuName = "SliceVR/Function Catalog")]
    public class FunctionCatalog : ScriptableObject
    {
        [SerializeField] private List<FunctionPreset> _presets = new List<FunctionPreset>();

        public IReadOnlyList<FunctionPreset> Presets => _presets;

        public static List<FunctionPreset> CreateDefaultPresets()
        {
            return new List<FunctionPreset>
            {
                new FunctionPreset(
                    "Yên ngựa",
                    "z = x² − y²",
                    "x^2 - y^2",
                    "Tại (0, 0): cắt x cho parabol úp xuống, cắt y cho parabol ngửa lên",
                    range: 2f,
                    zLimit: 4f),
                new FunctionPreset(
                    "Paraboloid",
                    "z = x² + y²",
                    "x^2 + y^2",
                    "Cực tiểu tại (0, 0); đường đồng mức z = c (c > 0) là đường tròn",
                    range: 2f,
                    zLimit: 4f),
                new FunctionPreset(
                    "Sóng sin–cos",
                    "z = sin(x)·cos(y)",
                    "sin(x)*cos(y)",
                    "Nhiều cực đại, cực tiểu và điểm yên ngựa xen kẽ",
                    range: 3f,
                    zLimit: 2f),
                new FunctionPreset(
                    "Mặt nón",
                    "z = √(x² + y²)",
                    "sqrt(x^2 + y^2)",
                    "Đỉnh nhọn tại (0, 0); lát x = 0 cho đường chữ V, lát z = c là đường tròn",
                    range: 2f,
                    zLimit: 4f),
                new FunctionPreset(
                    "Họ tham số p",
                    "z = x² + p·y²",
                    "x^2 + p*y^2",
                    "Đổi p từ +1 → 0 → −1: mặt đổi từ bát sang máng rồi sang yên ngựa",
                    range: 2f,
                    zLimit: 4f,
                    hasParameterP: true,
                    pMin: -1f,
                    pMax: 1f,
                    pDefault: 1f)
            };
        }

        private void Reset()
        {
            if (_presets == null || _presets.Count == 0)
            {
                _presets = CreateDefaultPresets();
            }
        }
    }
}
