using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Quay nhẹ cụm cánh quạt trần (hiệu ứng môi trường thụ động tạo cảm giác phòng học thật).
    /// Tốc độ chậm và không ảnh hưởng camera nên an toàn cho người đeo kính VR.
    /// </summary>
    public class CeilingFanSpinner : MonoBehaviour
    {
        [SerializeField] private Transform _bladesPivot;
        [Tooltip("Tốc độ quay quanh trục Y (độ/giây)")]
        [SerializeField] private float _degreesPerSecond = 28f;
        [SerializeField] private bool _spinEnabled = true;

        public void Configure(Transform bladesPivot, float degreesPerSecond = 28f)
        {
            _bladesPivot = bladesPivot;
            _degreesPerSecond = degreesPerSecond;
        }

        private void Update()
        {
            if (!_spinEnabled || _bladesPivot == null)
            {
                return;
            }

            _bladesPivot.Rotate(0f, _degreesPerSecond * Time.deltaTime, 0f, Space.Self);
        }
    }
}
