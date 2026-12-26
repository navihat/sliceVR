using System;
using UnityEngine;
using UnityEngine.UI;

namespace SliceVR.XR
{
    /// <summary>Một lớp phủ chung cho hai mắt. Mỗi lần chỉ đổi hướng hoặc IPD.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]
    public sealed class ViewFade : MonoBehaviour
    {
        private const float HalfDuration = 0.15f;
        private Image _blackout;
        private Behaviour _owner;
        private Action _atBlack;
        private float _elapsed;

        public static ViewFade ForRig(GameObject rig) =>
            rig.TryGetComponent(out ViewFade fade) ? fade : rig.AddComponent<ViewFade>();

        public bool IsActiveFor(Behaviour owner) => _owner == owner;

        public bool TryBegin(Behaviour owner, Action atBlack)
        {
            if (_owner || !isActiveAndEnabled || !owner || !owner.isActiveAndEnabled || atBlack == null)
                return false;
            if (!_blackout) CreateOverlay();
            _blackout.color = Color.clear;
            _blackout.enabled = true;
            _elapsed = 0;
            _owner = owner;
            _atBlack = atBlack;
            return true;
        }

        private void CreateOverlay()
        {
            var overlay = new GameObject("View fade", typeof(RectTransform), typeof(Canvas));
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            _blackout = new GameObject("Blackout", typeof(RectTransform)).AddComponent<Image>();
            var rect = _blackout.rectTransform;
            rect.SetParent(overlay.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _blackout.raycastTarget = false;
        }

        private void Update()
        {
            if (!_blackout || !_blackout.enabled) return;
            if (!_owner || !_owner.isActiveAndEnabled)
            {
                Clear();
                return;
            }

            _elapsed += Time.unscaledDeltaTime;
            if (_atBlack != null && _elapsed >= HalfDuration)
            {
                // Kể cả khi rớt frame, luôn vẽ ít nhất một khung hình đen.
                _elapsed = HalfDuration;
                _blackout.color = Color.black;
                var apply = _atBlack;
                _atBlack = null;
                apply();
                return;
            }
            if (_elapsed >= 2 * HalfDuration) Clear();
            else _blackout.color = new Color(0, 0, 0, 1f - Mathf.Abs(_elapsed / HalfDuration - 1f));
        }

        public void Cancel(Behaviour owner)
        {
            if (IsActiveFor(owner)) Clear();
        }

        private void OnDisable() => Clear();

        private void Clear()
        {
            _owner = null;
            _atBlack = null;
            if (_blackout) _blackout.enabled = false;
        }

        private void OnDestroy()
        {
            if (_blackout) Destroy(_blackout.transform.parent.gameObject);
        }
    }
}
