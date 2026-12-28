using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Cho phép cụm bảng UI bám theo hướng nhìn ngang (yaw) của người dùng theo cơ chế "vùng chết" (lazy follow):
    /// - Trong góc quay đầu thoải mái (±DeadZoneDegrees): bảng ĐỨNG YÊN hoàn toàn để ngắm nút nhìn giữ chính xác
    ///   và không gây say VR (không khóa cứng vào camera, không nghiêng lên/xuống theo pitch).
    /// - Khi người dùng quay đầu vượt quá vùng chết: bảng xoay ngang êm về phía trước mặt.
    /// - Có thể gọi RecenterNow() để đưa bảng về ngay trước mặt (nút "Đặt lại hướng nhìn").
    /// </summary>
    public class UIViewFollower : MonoBehaviour
    {
        [SerializeField] private Transform _headTransform;
        [Tooltip("Bật/tắt tự động bám theo khi người dùng quay đầu quá góc vùng chết (mặc định tắt theo hướng dẫn Main.unity)")]
        [SerializeField] private bool _followEnabled = false;
        [Tooltip("Góc vùng chết theo phương ngang (độ). Trong góc này bảng đứng yên để chọn nút dễ dàng.")]
        [SerializeField] private float _deadZoneDegrees = 52f;
        [Tooltip("Tốc độ xoay ngang về phía trước mặt khi vượt vùng chết")]
        [SerializeField] private float _followSpeed = 3.5f;
        [Tooltip("Có bám theo vị trí đầu không (tắt với 3DoF Cardboard đứng tại chỗ)")]
        [SerializeField] private bool _followPosition;

        private Vector3 _initialPosition;
        private Quaternion _initialRotation;
        private float _initialYaw;
        private float _targetYaw;
        private bool _isCatchingUp;

        public bool FollowEnabled
        {
            get => _followEnabled;
            set => _followEnabled = value;
        }

        private void Awake()
        {
            ResolveHeadTransform();
            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            _initialYaw = transform.eulerAngles.y;
            _targetYaw = _initialYaw;
        }

        private void LateUpdate()
        {
            if (_headTransform == null)
            {
                ResolveHeadTransform();
                if (_headTransform == null)
                {
                    return;
                }
            }

            if (_followPosition)
            {
                transform.position = _headTransform.position;
            }

            if (!_followEnabled)
            {
                return;
            }

            var headYaw = _headTransform.eulerAngles.y;
            var currentYaw = transform.eulerAngles.y;
            var angleDiff = Mathf.Abs(Mathf.DeltaAngle(currentYaw, headYaw));

            if (!_isCatchingUp && angleDiff > _deadZoneDegrees)
            {
                _isCatchingUp = true;
                _targetYaw = headYaw;
            }

            if (_isCatchingUp)
            {
                _targetYaw = headYaw;
                var nextYaw = Mathf.LerpAngle(currentYaw, _targetYaw, 1f - Mathf.Exp(-_followSpeed * Time.deltaTime));
                transform.rotation = Quaternion.Euler(0f, nextYaw, 0f);

                if (Mathf.Abs(Mathf.DeltaAngle(nextYaw, _targetYaw)) < 1.0f)
                {
                    transform.rotation = Quaternion.Euler(0f, _targetYaw, 0f);
                    _isCatchingUp = false;
                }
            }
        }

        /// <summary>Đưa cụm bảng UI về đúng vị trí và góc xoay ban đầu khi mới vào scene.</summary>
        public void ResetToInitialPose()
        {
            _targetYaw = _initialYaw;
            _isCatchingUp = false;
            transform.position = _initialPosition;
            transform.rotation = _initialRotation;
        }

        /// <summary>Đưa cụm bảng UI về ngay trước hướng nhìn ngang hiện tại.</summary>
        public void RecenterNow()
        {
            if (_headTransform == null)
            {
                ResolveHeadTransform();
            }

            if (_headTransform == null)
            {
                return;
            }

            _targetYaw = _headTransform.eulerAngles.y;
            _isCatchingUp = false;
            transform.rotation = Quaternion.Euler(0f, _targetYaw, 0f);
            if (_followPosition)
            {
                transform.position = _headTransform.position;
            }
        }

        private void ResolveHeadTransform()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                _headTransform = cam.transform;
            }
        }
    }
}
