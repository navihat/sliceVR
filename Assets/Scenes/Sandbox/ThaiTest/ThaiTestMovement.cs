#if UNITY_EDITOR
using SliceVR.XR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SliceVR.Sandbox
{
    /// <summary>
    /// Giả lập đi lại trong phòng lab khi không có kính. Tự gắn vào Rig khi bấm Play ở scene ThaiTest,
    /// chỉ có trong Editor nên không vào APK.
    /// Giữ nút trên màn hình hoặc phím mũi tên để đi; giữ chuột phải để nhìn quanh (StereoHeadTracker).
    /// Không dùng W/A/S/D vì VRControlSampler đang dùng để giả lập cần gạt.
    /// </summary>
    public sealed class ThaiTestMovement : MonoBehaviour
    {
        private const string SceneName = "ThaiTest";
        private const float Speed = 1.5f; // m/s

        // Mặt trong tường của LabRoom (x = ±5; z = -6 và 5,6), chừa khoảng 0,5 m.
        private static readonly Vector2 MinXZ = new Vector2(-4.4f, -5.4f);
        private static readonly Vector2 MaxXZ = new Vector2(4.4f, 5f);

        private Vector3 _startPosition;
        private Vector2 _buttonInput;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (SceneManager.GetActiveScene().name != SceneName) return;
            var head = FindAnyObjectByType<StereoHeadTracker>();
            if (head) head.gameObject.AddComponent<ThaiTestMovement>();
            else Debug.LogError("[ThaiTest] Không tìm thấy Rig có StereoHeadTracker.");
        }

        private void Awake() => _startPosition = transform.position;

        private void Update()
        {
            var input = _buttonInput;
            var keys = Keyboard.current;
            if (keys != null)
            {
                input.x += keys.rightArrowKey.ReadValue() - keys.leftArrowKey.ReadValue();
                input.y += keys.upArrowKey.ReadValue() - keys.downArrowKey.ReadValue();
            }
            if (input == Vector2.zero) return;

            // Chỉ lấy hướng ngang để cúi hay ngẩng đầu không đổi độ cao mắt.
            var heading = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            var step = heading * Vector3.ClampMagnitude(new Vector3(input.x, 0f, input.y), 1f);
            var position = transform.position + step * (Speed * Time.deltaTime);
            position.x = Mathf.Clamp(position.x, MinXZ.x, MaxXZ.x);
            position.z = Mathf.Clamp(position.z, MinXZ.y, MaxXZ.y);
            transform.position = position;
        }

        private void OnGUI()
        {
            float h = Mathf.Max(28f, Screen.height * 0.06f);
            float w = h * 2f;
            float left = 10f;
            float top = Screen.height - 3f * h - 10f;

            bool forward = GUI.RepeatButton(new Rect(left + w, top, w, h), "Tiến");
            bool strafeLeft = GUI.RepeatButton(new Rect(left, top + h, w, h), "Trái");
            bool strafeRight = GUI.RepeatButton(new Rect(left + 2f * w, top + h, w, h), "Phải");
            bool back = GUI.RepeatButton(new Rect(left + w, top + h, w, h), "Lùi");
            if (GUI.Button(new Rect(left, top + 2f * h, 3f * w, h), "Về chỗ cũ")) transform.position = _startPosition;

            // RepeatButton chỉ báo trạng thái giữ ổn định ở lượt Repaint.
            if (Event.current.type != EventType.Repaint) return;
            _buttonInput = new Vector2((strafeRight ? 1f : 0f) - (strafeLeft ? 1f : 0f),
                (forward ? 1f : 0f) - (back ? 1f : 0f));
        }
    }
}
#endif
