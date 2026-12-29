using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SliceVR.UI
{
    /// <summary>
    /// Cho phép người dùng kéo và đặt lại cụm bảng UI trong phòng học chỉ bằng nhìn giữ (S3-32):
    /// - Bấm "Di chuyển" để cầm bảng đi theo hướng nhìn (camera giữ đứng yên theo quy tắc 9).
    /// - Giữ yên đầu 1,5 giây hoặc bấm Chọn để đặt bảng xuống vị trí mới.
    /// - Chỉnh khoảng cách Gần/Xa trong giới hạn [1,2 m; 3,5 m] (trong tầm nhìn giữ 4 m của GazePointer).
    /// - Nút "Về chỗ cũ" trả bảng về đúng vị trí và góc xoay ban đầu khi vào phòng.
    /// </summary>
    public class UIPanelMover : MonoBehaviour
    {
        public const float MinDistance = 1.2f;
        public const float MaxDistance = 3.5f;
        public const float DefaultDistance = 2.0f;
        public const float DefaultDistanceStep = 0.3f;

        [SerializeField, Min(0.5f)] private float _minDistance = MinDistance;
        [SerializeField, Min(1.0f)] private float _maxDistance = MaxDistance;
        [SerializeField, Min(0.5f)] private float _defaultDistance = DefaultDistance;
        [SerializeField, Min(0.05f)] private float _distanceStep = DefaultDistanceStep;
        [SerializeField, Min(0.3f)] private float _settleSeconds = 1.5f;
        [SerializeField, Range(0.5f, 10f)] private float _stillAngleThresholdDegrees = 2.5f;
        [SerializeField, Range(1f, 20f)] private float _followSpeed = 7.5f;
        [SerializeField] private float _minHeightOffset = -0.35f;
        [SerializeField] private float _maxHeightOffset = 0.75f;
        [SerializeField, Min(0f)] private float _inputGuardSeconds = 0.25f;

        private static UIPanelMover _activeMover;

        private Transform _headTransform;
        private Vector3 _initialPosition;
        private Quaternion _initialRotation;
        private bool _hasInitialPose;
        private bool _isMoving;
        private float _currentDistance = DefaultDistance;
        private float _heightOffset;
        private Vector3 _stillAnchorForward = Vector3.forward;
        private float _stillElapsed;
        private float _moveElapsed;

        public static bool IsAnyPanelMoving => _activeMover != null;

        public bool IsMoving => _isMoving;
        public float CurrentDistance => _currentDistance;
        public float SettleProgress => _isMoving && _settleSeconds > 1e-4f
            ? Mathf.Clamp01(_stillElapsed / _settleSeconds)
            : 0f;
        public bool CanMoveCloser => _currentDistance > _minDistance + 1e-3f;
        public bool CanMoveFarther => _currentDistance < _maxDistance - 1e-3f;

        public event Action<bool> MoveStateChanged;
        public event Action<float> SettleProgressChanged;
        public event Action<float> DistanceChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _activeMover = null;
        }

        public void SetHeadTransform(Transform head)
        {
            _headTransform = head;
        }

        public void CaptureInitialPose()
        {
            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            _hasInitialPose = true;
        }

        public static void ComputeTargetPose(
            Vector3 headPosition,
            Vector3 headForward,
            float distance,
            float defaultDistance,
            float minHeightOffset,
            float maxHeightOffset,
            Vector3 fallbackForward,
            out Vector3 targetPosition,
            out Quaternion targetRotation,
            out float clampedHeightOffset)
        {
            var flatForward = new Vector3(headForward.x, 0f, headForward.z);
            if (flatForward.sqrMagnitude < 1e-4f)
            {
                flatForward = new Vector3(fallbackForward.x, 0f, fallbackForward.z);
            }

            if (flatForward.sqrMagnitude < 1e-4f)
            {
                flatForward = Vector3.forward;
            }
            else
            {
                flatForward.Normalize();
            }

            targetRotation = Quaternion.LookRotation(flatForward, Vector3.up);
            var normalizedForward = headForward.sqrMagnitude > 1e-4f ? headForward.normalized : flatForward;
            clampedHeightOffset = Mathf.Clamp(normalizedForward.y * distance, minHeightOffset, maxHeightOffset);
            targetPosition = headPosition + flatForward * (distance - defaultDistance) + Vector3.up * clampedHeightOffset;
        }

        public void BeginMove()
        {
            if (!_hasInitialPose)
            {
                CaptureInitialPose();
            }

            if (_activeMover != null && !ReferenceEquals(_activeMover, this))
            {
                _activeMover.EndMove(playSound: false);
            }

            ResolveHeadTransform();
            _activeMover = this;
            _isMoving = true;
            _stillElapsed = 0f;
            _moveElapsed = 0f;
            _stillAnchorForward = _headTransform != null ? _headTransform.forward : transform.forward;
            MoveStateChanged?.Invoke(true);
            SettleProgressChanged?.Invoke(0f);
        }

        public void EndMove(bool playSound = true)
        {
            if (!_isMoving)
            {
                return;
            }

            _isMoving = false;
            _stillElapsed = 0f;
            _moveElapsed = 0f;
            if (ReferenceEquals(_activeMover, this))
            {
                _activeMover = null;
            }

            if (playSound)
            {
                ClassroomAudioController.PlayButtonClick();
            }

            SettleProgressChanged?.Invoke(0f);
            MoveStateChanged?.Invoke(false);
        }

        public bool StepDistance(int direction)
        {
            if (!_hasInitialPose)
            {
                CaptureInitialPose();
            }

            var next = Mathf.Clamp(_currentDistance + direction * _distanceStep, _minDistance, _maxDistance);
            next = Mathf.Round(next * 100f) * 0.01f;
            if (Mathf.Approximately(next, _currentDistance))
            {
                return false;
            }

            _currentDistance = next;
            ApplyPoseImmediate();
            DistanceChanged?.Invoke(_currentDistance);
            return true;
        }

        public void ResetToInitialPose()
        {
            if (!_hasInitialPose)
            {
                CaptureInitialPose();
            }

            if (_isMoving)
            {
                EndMove(playSound: false);
            }

            _currentDistance = Mathf.Clamp(_defaultDistance, _minDistance, _maxDistance);
            _heightOffset = 0f;
            transform.SetPositionAndRotation(_initialPosition, _initialRotation);
            DistanceChanged?.Invoke(_currentDistance);
        }

        /// <summary>Cập nhật một bước di chuyển bảng theo hướng nhìn (gọi từ LateUpdate và unit test).</summary>
        public void StepMove(Vector3 headPosition, Vector3 headForward, float deltaTime, bool selectPressed)
        {
            if (!_isMoving)
            {
                return;
            }

            _moveElapsed += Mathf.Max(0f, deltaTime);
            ComputeTargetPose(
                headPosition,
                headForward,
                _currentDistance,
                _defaultDistance,
                _minHeightOffset,
                _maxHeightOffset,
                transform.forward,
                out var targetPos,
                out var targetRot,
                out _heightOffset);

            var t = 1f - Mathf.Exp(-_followSpeed * Mathf.Max(0f, deltaTime));
            transform.position = Vector3.Lerp(transform.position, targetPos, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);

            if (selectPressed && _moveElapsed >= _inputGuardSeconds)
            {
                transform.SetPositionAndRotation(targetPos, targetRot);
                EndMove(playSound: true);
                return;
            }

            var angle = Vector3.Angle(headForward, _stillAnchorForward);
            if (angle > _stillAngleThresholdDegrees)
            {
                _stillAnchorForward = headForward;
                _stillElapsed = 0f;
            }
            else if (_moveElapsed >= _inputGuardSeconds)
            {
                _stillElapsed += Mathf.Max(0f, deltaTime);
            }

            SettleProgressChanged?.Invoke(SettleProgress);

            if (_stillElapsed >= _settleSeconds)
            {
                transform.SetPositionAndRotation(targetPos, targetRot);
                EndMove(playSound: true);
            }
        }

        private void Awake()
        {
            _currentDistance = Mathf.Clamp(_defaultDistance, _minDistance, _maxDistance);
            CaptureInitialPose();
            ResolveHeadTransform();
        }

        private void LateUpdate()
        {
            if (!_isMoving)
            {
                return;
            }

            ResolveHeadTransform();
            if (_headTransform == null)
            {
                return;
            }

            var selectPressed = IsPlaceInputPressedThisFrame();
            StepMove(_headTransform.position, _headTransform.forward, Time.deltaTime, selectPressed);
        }

        private void OnDisable()
        {
            if (_isMoving)
            {
                EndMove(playSound: false);
            }
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(_activeMover, this))
            {
                _activeMover = null;
            }
        }

        private void ApplyPoseImmediate()
        {
            ResolveHeadTransform();
            var origin = _headTransform != null ? _headTransform.position : _initialPosition;
            var flatForward = transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 1e-4f)
            {
                flatForward = Vector3.forward;
            }
            else
            {
                flatForward.Normalize();
            }

            transform.position = origin + flatForward * (_currentDistance - _defaultDistance) + Vector3.up * _heightOffset;
        }

        private void ResolveHeadTransform()
        {
            if (_headTransform != null)
            {
                return;
            }

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                _headTransform = mainCam.transform;
            }
        }

        private static bool IsPlaceInputPressedThisFrame()
        {
            if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
            {
                return true;
            }

            var keys = Keyboard.current;
            if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame))
            {
                return true;
            }

            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
        }
    }
}
