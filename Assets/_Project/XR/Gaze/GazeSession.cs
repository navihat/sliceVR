using System;
using System.Collections.Generic;
using SliceVR.Core;
using UnityEngine;

namespace SliceVR.XR
{
    public enum InteractionMode { Combined, ControllerOnly, GazeOnly }

    /// <summary>Quản lý một lượt nhìn, bao gồm chuyển quyền giữa ánh nhìn và tay cầm.</summary>
    public sealed class GazeSession
    {
        public const float DefaultDwellSeconds = 1.5f;
        private readonly List<IGazeTarget> _targets = new List<IGazeTarget>();
        private IGazeTarget _previousHit;
        private IGazeTarget _lastExactHit;
        private Vector3 _lastDirection;
        private float _lastDistance;
        private GazeMode _mode;
        private float _held;
        private enum StickOwner { None, Panel, Graph, WaitForRelease }
        private StickOwner _stickOwner;
        private bool _choosing;
        private Vector2Int _direction;
        private float _repeatIn;

        public float DwellSeconds { get; }
        public float ToleranceDegrees { get; set; }
        public float Progress => Mathf.Clamp01(_held / DwellSeconds);
        public IGazeTarget Focus { get; private set; }
        public IGazeTarget TabTarget { get; private set; }
        public InteractionMode Mode { get; private set; }
        public event Action<IGazeTarget> Selected;

        public void SetMode(InteractionMode mode)
        {
            if (Mode == mode) return;
            Clear();
            Mode = mode;
        }

        public GazeSession(float dwellSeconds = DefaultDwellSeconds)
        {
            DwellSeconds = Mathf.Max(0.05f, dwellSeconds);
        }

        public void Register(IGazeTarget target)
        {
            if (target == null || _targets.Contains(target)) return;
            int index = _targets.Count;
            while (index > 0 && _targets[index - 1].TabOrder > target.TabOrder) index--;
            _targets.Insert(index, target);
        }

        public void Unregister(IGazeTarget target)
        {
            if (!_targets.Remove(target)) return;
            if (Focus == target) EndDwell();
            if (TabTarget == target) SetTab(null);
            if (_previousHit == target) _previousHit = null;
        }

        public IGazeTarget HitTest(Ray ray, float maxDistance, out float distance)
        {
            IGazeTarget nearest = null;
            distance = 0f;
            for (int i = 0; i < _targets.Count; i++)
            {
                var candidate = _targets[i];
                if (!candidate.IsAvailable || !candidate.TryHit(ray, maxDistance, out float d) ||
                    d <= 0f || d > maxDistance || (nearest != null && d >= distance)) continue;
                nearest = candidate;
                distance = d;
            }
            // Only retain an existing focus. A real hit on another target always wins.
            if (nearest != null)
            {
                _lastExactHit = nearest;
                _lastDirection = ray.direction;
                _lastDistance = distance;
            }
            else if (ToleranceDegrees > 0 && Focus != null && Focus == _lastExactHit &&
                Focus.IsAvailable && _lastDistance <= maxDistance &&
                Vector3.Angle(_lastDirection, ray.direction) <= ToleranceDegrees)
            {
                distance = _lastDistance;
                return Focus;
            }
            return nearest;
        }

        public void CancelDwell()
        {
            // Giữ chốt Select đã bấm cho đến khi ánh nhìn rời nút.
            if (_mode != GazeMode.Select || _held < DwellSeconds) EndDwell();
        }

        public void Clear()
        {
            _stickOwner = StickOwner.None;
            _direction = default;
            _choosing = false;
            _lastExactHit = null;
            _previousHit = null;
            EndDwell();
            SetTab(null);
        }

        // Giữ cùng nơi nhận từ khi bắt đầu gạt đến khi nhả. Trả true nếu bảng đã nhận cần.
        public bool StepInput(IGazeTarget hit, float seconds, VRControlFrame input, bool panelOnly = false)
        {
            if (Mode == InteractionMode.GazeOnly)
            {
                Step(hit, seconds);
                return true;
            }
            if (Mode == InteractionMode.ControllerOnly || hit?.IsAvailable != true) hit = null;
            var axis = input.RotateRaw;
            if (axis == Vector2.zero)
            {
                _stickOwner = StickOwner.None;
                _direction = default;
            }
            else if (input.TabDown || input.SelectDown)
                _stickOwner = StickOwner.WaitForRelease;
            else if (_stickOwner == StickOwner.WaitForRelease)
                return true;
            else if (panelOnly)
                _stickOwner = StickOwner.Panel;
            else if (_stickOwner == StickOwner.None)
                _stickOwner = _choosing || hit != null ? StickOwner.Panel : StickOwner.Graph;

            if (_stickOwner == StickOwner.Graph)
            {
                EndDwell();
                SetTab(null);
                _previousHit = null;
                return false;
            }

            if (_stickOwner == StickOwner.Panel)
            {
                _previousHit = hit;
                EndDwell();
                if (TabTarget != null && !TabTarget.IsAvailable) SetTab(null);
                var direction = ReadDirection(axis, seconds);
                if (direction != Vector2Int.zero)
                {
                    var start = TabTarget ?? hit;
                    SetTab(start == null ? NextTab() : Neighbour(start, direction));
                }
                return true;
            }

            Step(hit, seconds, input.TabDown, input.SelectDown);
            return panelOnly || input.TabDown || input.SelectDown;
        }

        private Vector2Int ReadDirection(Vector2 axis, float seconds)
        {
            float x = Mathf.Abs(axis.x), y = Mathf.Abs(axis.y);
            if (Mathf.Max(x, y) < .5f) return default;
            // Cần chéo dao động nhẹ không được đổi trục liên tục.
            if (_direction != Vector2Int.zero && Mathf.Abs(x - y) < .12f &&
                Vector2.Dot(axis, _direction) > 0f) return default;
            var step = x >= y ? new Vector2Int((int)Mathf.Sign(axis.x), 0) :
                new Vector2Int(0, (int)Mathf.Sign(axis.y));
            if (step != _direction)
            {
                _direction = step;
                _repeatIn = .45f;
                return step;
            }
            _repeatIn -= seconds;
            if (_repeatIn > 0) return default;
            _repeatIn = .22f;
            return step;
        }

        // Dùng trục của nút gốc để các hàng trên bảng nghiêng vẫn thẳng hàng.
        private IGazeTarget Neighbour(IGazeTarget start, Vector2Int step)
        {
            if (start is not Component source) return start;
            var basis = source.transform;
            var best = start;
            float bestScore = float.PositiveInfinity;
            for (int i = 0; i < _targets.Count; i++)
            {
                var target = _targets[i];
                if (target == start || !target.IsAvailable || target is not Component candidate) continue;
                var delta = basis.InverseTransformDirection(candidate.transform.position - basis.position);
                float forward = delta.x * step.x + delta.y * step.y;
                if (forward < .001f) continue;
                float side = Mathf.Abs(delta.y * step.x - delta.x * step.y);
                if (side > 3f * forward) continue;
                float score = forward + 2f * side + side * side / forward;
                if (score >= bestScore) continue;
                bestScore = score;
                best = target;
            }
            return best;
        }

        public void Step(IGazeTarget hit, float seconds, bool tabDown = false, bool selectDown = false,
            bool rotating = false)
        {
            if (Mode == InteractionMode.GazeOnly) tabDown = selectDown = rotating = false;
            if (Mode == InteractionMode.ControllerOnly) hit = null;
            if (rotating && !tabDown && !selectDown)
            {
                Clear();
                return;
            }

            if (hit != null && !hit.IsAvailable) hit = null;
            // A fresh gaze can take over. A stationary head must not steal a Tab selection.
            if (TabTarget != null && (!TabTarget.IsAvailable ||
                (hit != null && hit != _previousHit && (!_choosing || hit != TabTarget))))
                SetTab(null);
            _previousHit = hit;
            if (tabDown || selectDown)
            {
                EndDwell();
                if (tabDown) SetTab(NextTab());
                if (selectDown)
                {
                    // Suppress a second activation by dwell until the gaze leaves this button.
                    if (TabTarget == null) SetTab(hit);
                    if (TabTarget != null && TabTarget.IsAvailable) Select(TabTarget);
                }
                return;
            }

            if (TabTarget != null) return;
            if (hit != Focus || (hit != null && hit.Mode != _mode))
            {
                EndDwell();
                if (hit == null || !hit.IsAvailable) return;
                Focus = hit;
                _mode = hit.Mode;
                hit.OnGazeEnter();
            }
            if (Focus == null || seconds <= 0f) return;

            float remaining = DwellSeconds - _held;
            if (remaining > 0f)
            {
                _held = Mathf.Min(DwellSeconds, _held + seconds);
                Focus.OnGazeProgress(Progress);
                // A callback can deactivate or destroy its own target.
                if (Focus == null || _held < DwellSeconds) return;
                if (_mode == GazeMode.Select) Select(Focus);
            }

            // Count only the fraction of the crossing frame after the threshold.
            if (_mode == GazeMode.Run && Focus != null && seconds > remaining)
                Focus.OnGazeStay(seconds - remaining);
        }

        private void EndDwell()
        {
            var old = Focus;
            Focus = null;
            _held = 0f;
            if (old == null) return;
            old.OnGazeProgress(0f);
            old.OnGazeExit();
        }

        private IGazeTarget NextTab()
        {
            int start = _targets.IndexOf(TabTarget) + 1;
            for (int i = 0; i < _targets.Count; i++)
            {
                var candidate = _targets[(start + i) % _targets.Count];
                if (candidate.IsAvailable) return candidate;
            }
            return null;
        }

        private void SetTab(IGazeTarget target)
        {
            _choosing = target != null;
            if (TabTarget == target) return;
            var old = TabTarget;
            TabTarget = target;
            old?.OnTabFocus(false);
            TabTarget?.OnTabFocus(true);
        }

        private void Select(IGazeTarget target)
        {
            _choosing = false;
            target.OnGazeSelect();
            Selected?.Invoke(target);
        }
    }
}
