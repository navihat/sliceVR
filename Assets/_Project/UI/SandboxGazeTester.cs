using UnityEngine;
using UnityEngine.InputSystem;

namespace SliceVR.UI
{
    /// <summary>
    /// Bộ bắn tia nhìn giữ + xoay camera bằng chuột phải + tâm ngắm giữa màn hình
    /// để Hùng kiểm thử UI ngay trong scene Sandbox/HungTest.unity trước khi Duy tích hợp GazePointer (S3-01).
    /// Giữ chuột phải và kéo để nhìn quanh; đưa tâm ngắm vào nút 1,5 giây để chọn.
    /// </summary>
    public class SandboxGazeTester : MonoBehaviour
    {
        [SerializeField] private Camera _rayCamera;
        [SerializeField] private UIConfig _config;
        [SerializeField] private float _maxDistance = 10f;
        [SerializeField] private LayerMask _uiLayerMask = ~0;
        [SerializeField] private float _mouseSensitivity = 0.22f;
        [SerializeField] private bool _showReticle = true;

        private Collider _lastCollider;
        private IGazeSelectable _currentTarget;
        private float _dwellElapsed;
        private float _currentProgress;
        private bool _triggeredForCurrentHover;
        private Vector2 _mouseAngles;
        private Vector2 _initialMouseAngles;
        private Quaternion _initialCameraRotation;
        private Texture2D _pixelTexture;
        private Texture2D _eyeTexture;

        private void Awake()
        {
            if (_rayCamera == null)
            {
                _rayCamera = Camera.main;
            }

            if (_rayCamera != null)
            {
                _initialCameraRotation = _rayCamera.transform.localRotation;
                var euler = _rayCamera.transform.localEulerAngles;
                _mouseAngles = new Vector2(
                    euler.x > 180f ? euler.x - 360f : euler.x,
                    euler.y);
                _initialMouseAngles = _mouseAngles;
            }

            _pixelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _pixelTexture.SetPixel(0, 0, Color.white);
            _pixelTexture.Apply();

            _eyeTexture = CreateEyeReticleTexture(64);
        }

        /// <summary>Đưa góc nhìn camera về đúng hướng ban đầu khi mới vào scene.</summary>
        public void ResetViewToInitial()
        {
            _mouseAngles = _initialMouseAngles;
            if (_rayCamera != null)
            {
                _rayCamera.transform.localRotation = _initialCameraRotation;
            }
        }

        private void OnDestroy()
        {
            if (_pixelTexture != null)
            {
                Destroy(_pixelTexture);
                _pixelTexture = null;
            }

            if (_eyeTexture != null)
            {
                Destroy(_eyeTexture);
                _eyeTexture = null;
            }
        }

        private void Update()
        {
            if (_rayCamera == null)
            {
                return;
            }

            UpdateMouseLook();
            UpdateGazeRaycast();
        }

        private void UpdateMouseLook()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.isPressed)
            {
                return;
            }

            var delta = mouse.delta.ReadValue() * _mouseSensitivity;
            _mouseAngles.x = Mathf.Clamp(_mouseAngles.x - delta.y, -80f, 80f);
            _mouseAngles.y += delta.x;
            _rayCamera.transform.localRotation = Quaternion.Euler(_mouseAngles.x, _mouseAngles.y, 0f);
        }

        private void UpdateGazeRaycast()
        {
            var ray = new Ray(_rayCamera.transform.position, _rayCamera.transform.forward);
            Collider hitCollider = null;

            if (Physics.Raycast(ray, out var hit, _maxDistance, _uiLayerMask))
            {
                hitCollider = hit.collider;
            }

            if (hitCollider != _lastCollider)
            {
                _lastCollider = hitCollider;
                IGazeSelectable nextTarget = null;
                if (hitCollider != null && !hitCollider.TryGetComponent(out nextTarget))
                {
                    nextTarget = hitCollider.GetComponentInParent<IGazeSelectable>();
                }

                if (nextTarget != null && !nextTarget.IsInteractable)
                {
                    nextTarget = null;
                }

                if (!ReferenceEquals(nextTarget, _currentTarget))
                {
                    _currentTarget?.OnGazeExit();
                    _currentTarget = nextTarget;
                    _dwellElapsed = 0f;
                    _currentProgress = 0f;
                    _triggeredForCurrentHover = false;
                    _currentTarget?.OnGazeEnter();
                }
            }

            if (_currentTarget == null || !_currentTarget.IsInteractable || _triggeredForCurrentHover)
            {
                return;
            }

            var dwellDuration = _config != null ? _config.DwellTimeSeconds : 1.5f;
            _dwellElapsed += Time.deltaTime;
            _currentProgress = Mathf.Clamp01(_dwellElapsed / dwellDuration);
            _currentTarget.OnGazeProgress(_currentProgress);

            if (_dwellElapsed >= dwellDuration)
            {
                _triggeredForCurrentHover = true;
                _currentProgress = 0f;
                _currentTarget.OnGazeSelect();
            }
        }

        private void OnGUI()
        {
            if (!_showReticle || _pixelTexture == null || _eyeTexture == null)
            {
                return;
            }

            var cx = Screen.width * 0.5f;
            var cy = Screen.height * 0.5f;
            var isHovering = _currentTarget != null;
            var iconSize = isHovering ? 34f : 28f;

            var prevColor = GUI.color;
            GUI.color = isHovering ? new Color(1.00f, 0.84f, 0.28f, 0.98f) : new Color(0.95f, 0.98f, 1.00f, 0.92f);
            GUI.DrawTexture(new Rect(cx - iconSize * 0.5f, cy - iconSize * 0.5f, iconSize, iconSize), _eyeTexture);

            if (isHovering && _currentProgress > 0f)
            {
                DrawRadialRing(cx, cy, 26f, 4.5f, _currentProgress);
            }

            GUI.color = prevColor;
        }

        private static Texture2D CreateEyeReticleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            var half = (size - 1) * 0.5f;
            var rArc = size * 0.56f;
            var arcOffsetY = size * 0.31f;
            var outlineWidth = size * 0.065f;
            var irisOuter = size * 0.175f;
            var irisInner = size * 0.085f;
            var glintCenter = new Vector2(size * 0.055f, size * 0.055f);
            var glintRadius = size * 0.038f;

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = x - half;
                    var dy = y - half;

                    // Hai cung tròn giao nhau tạo hình mí mắt quả hạnh
                    var dTop = Mathf.Sqrt(dx * dx + (dy + arcOffsetY) * (dy + arcOffsetY)) - rArc;
                    var dBot = Mathf.Sqrt(dx * dx + (dy - arcOffsetY) * (dy - arcOffsetY)) - rArc;
                    var eyeSdf = Mathf.Max(dTop, dBot); // âm = bên trong mắt

                    // Viền mí mắt
                    var lidAlpha = Mathf.Clamp01(1f - Mathf.Abs(eyeSdf) / outlineWidth);

                    // Nền trong mờ nhẹ bên trong mắt để nổi trên nền sáng
                    var insideAlpha = Mathf.Clamp01(0.5f - eyeSdf) * 0.18f;

                    // Tròng mắt (vòng tròn giữa) + đồng tử + chấm phản sáng nhỏ
                    var distCenter = Mathf.Sqrt(dx * dx + dy * dy);
                    var irisAlpha = Mathf.Clamp01(1f - Mathf.Max(distCenter - irisOuter, irisInner - distCenter) / 1.8f);
                    var pupilAlpha = Mathf.Clamp01(1f - (distCenter - irisInner * 0.85f) / 1.5f) * 0.45f;
                    var glintDist = (new Vector2(dx, dy) - glintCenter).magnitude;
                    var glintAlpha = Mathf.Clamp01(1f - (glintDist - glintRadius) / 1.2f);

                    var alpha = Mathf.Clamp01(Mathf.Max(lidAlpha, Mathf.Max(irisAlpha, Mathf.Max(pupilAlpha, Mathf.Max(insideAlpha, glintAlpha)))));
                    if (eyeSdf > outlineWidth)
                    {
                        alpha = 0f;
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return tex;
        }

        private void DrawRadialRing(float cx, float cy, float radius, float thickness, float progress)
        {
            const int totalSegments = 36;
            var filledSegments = Mathf.CeilToInt(totalSegments * Mathf.Clamp01(progress));
            var stepDeg = 360f / totalSegments;
            var segLength = 2f * Mathf.PI * radius / totalSegments + 1.5f;
            var prevMatrix = GUI.matrix;

            for (var i = 0; i < totalSegments; i++)
            {
                var angleDeg = i * stepDeg;
                var rad = (angleDeg - 90f) * Mathf.Deg2Rad;
                var px = cx + Mathf.Cos(rad) * radius;
                var py = cy + Mathf.Sin(rad) * radius;

                GUI.matrix = prevMatrix;
                GUIUtility.RotateAroundPivot(angleDeg, new Vector2(px, py));
                GUI.color = i < filledSegments
                    ? new Color(0.98f, 0.78f, 0.25f, 1f)
                    : new Color(0f, 0f, 0f, 0.45f);
                GUI.DrawTexture(new Rect(px - segLength * 0.5f, py - thickness * 0.5f, segLength, thickness), _pixelTexture);
            }

            GUI.matrix = prevMatrix;
        }

        private void OnDisable()
        {
            _currentTarget?.OnGazeExit();
            _currentTarget = null;
            _lastCollider = null;
            _currentProgress = 0f;
        }
    }
}
