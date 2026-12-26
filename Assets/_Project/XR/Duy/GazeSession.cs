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
            _lastExactHit = null;
            _previousHit = null;
            EndDwell();
            SetTab(null);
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
            if (TabTarget != null && (!TabTarget.IsAvailable || (hit != null && hit != _previousHit)))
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
            if (TabTarget == target) return;
            var old = TabTarget;
            TabTarget = target;
            old?.OnTabFocus(false);
            TabTarget?.OnTabFocus(true);
        }

        private void Select(IGazeTarget target)
        {
            target.OnGazeSelect();
            Selected?.Invoke(target);
        }
    }
}
