using System;
using TMPro;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Đồng hồ treo tường 3D chạy theo thời gian thực tại Việt Nam (UTC+7).
    /// Dùng độ lệch cố định UTC+7 vì Việt Nam không áp dụng DST và tránh lỗi thiếu TimeZone DB trên Android/IL2CPP.
    /// </summary>
    public class ClassroomWallClock : MonoBehaviour
    {
        public static readonly TimeSpan VietnamUtcOffset = TimeSpan.FromHours(7);

        [SerializeField] private Transform _hourHandPivot;
        [SerializeField] private Transform _minuteHandPivot;
        [SerializeField] private Transform _secondHandPivot;
        [SerializeField] private TMP_Text _digitalTimeText;
        [SerializeField] private bool _smoothSeconds;

        private int _lastHour = -1;
        private int _lastMinute = -1;
        private int _lastSecond = -1;

        public void Configure(
            Transform hourHandPivot,
            Transform minuteHandPivot,
            Transform secondHandPivot,
            TMP_Text digitalTimeText = null,
            bool smoothSeconds = false)
        {
            _hourHandPivot = hourHandPivot;
            _minuteHandPivot = minuteHandPivot;
            _secondHandPivot = secondHandPivot;
            _digitalTimeText = digitalTimeText;
            _smoothSeconds = smoothSeconds;
        }

        public void ConfigureHands(
            Transform hourHandPivot,
            Transform minuteHandPivot,
            Transform secondHandPivot,
            bool smoothSeconds = false)
        {
            _hourHandPivot = hourHandPivot;
            _minuteHandPivot = minuteHandPivot;
            _secondHandPivot = secondHandPivot;
            _smoothSeconds = smoothSeconds;
        }

        public static DateTime GetVietnamTime(DateTime utcNow)
        {
            var utc = utcNow.Kind == DateTimeKind.Utc ? utcNow : utcNow.ToUniversalTime();
            return DateTime.SpecifyKind(utc + VietnamUtcOffset, DateTimeKind.Unspecified);
        }

        public static string FormatDigitalTime(DateTime vietnamTime)
        {
            return $"{vietnamTime.Hour:00}:{vietnamTime.Minute:00}:{vietnamTime.Second:00}";
        }

        public void ApplyTime(DateTime vietnamTime)
        {
            var seconds = _smoothSeconds
                ? vietnamTime.Second + vietnamTime.Millisecond / 1000f
                : vietnamTime.Second;
            var minutes = vietnamTime.Minute + seconds / 60f;
            var hours = (vietnamTime.Hour % 12) + minutes / 60f;

            // Mặt đồng hồ hướng local -Z về phía người xem nên góc âm quanh trục Z quay thuận chiều kim đồng hồ.
            if (_hourHandPivot != null)
            {
                _hourHandPivot.localRotation = Quaternion.Euler(0f, 0f, -hours * 30f);
            }

            if (_minuteHandPivot != null)
            {
                _minuteHandPivot.localRotation = Quaternion.Euler(0f, 0f, -minutes * 6f);
            }

            if (_secondHandPivot != null)
            {
                _secondHandPivot.localRotation = Quaternion.Euler(0f, 0f, -seconds * 6f);
            }

            var timeChanged = vietnamTime.Hour != _lastHour
                              || vietnamTime.Minute != _lastMinute
                              || vietnamTime.Second != _lastSecond;
            if (_digitalTimeText != null && timeChanged)
            {
                _digitalTimeText.text = FormatDigitalTime(vietnamTime);
            }

            _lastHour = vietnamTime.Hour;
            _lastMinute = vietnamTime.Minute;
            _lastSecond = vietnamTime.Second;
        }

        private void OnEnable()
        {
            _lastHour = -1;
            _lastMinute = -1;
            _lastSecond = -1;
            ApplyTime(GetVietnamTime(DateTime.UtcNow));
        }

        private void Update()
        {
            var nowVn = GetVietnamTime(DateTime.UtcNow);
            if (!_smoothSeconds
                && nowVn.Second == _lastSecond
                && nowVn.Minute == _lastMinute
                && nowVn.Hour == _lastHour)
            {
                return;
            }

            ApplyTime(nowVn);
        }
    }
}
