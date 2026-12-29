#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("SliceVR.XR.Tests")]
#endif

namespace SliceVR.XR
{
    internal sealed class RoomDiagnostics
    {
        private RoomSession.Phase _previous;
        private float _nextCheck;
        public string Reason { get; private set; }

        public void Reset() => Reason = null;

        // Giới hạn truy vấn JNI khi mất mốc, nhưng báo ngay khi đổi trạng thái.
        public bool ShouldCheck(float now, RoomSession.Phase state, bool valid) =>
            state != _previous || Reason == null ||
            (valid ? Reason != "OK" : now >= _nextCheck || Reason == "OK");

        public bool Record(float now, RoomSession.Phase state, string reason)
        {
            bool changed = state != _previous || reason != Reason;
            _previous = state;
            Reason = reason;
            _nextCheck = now + .5f;
            return changed;
        }

        public static string LossHint(string reason) => reason switch
        {
            "INSUFFICIENT_LIGHT" => "Mất mốc · Thiếu sáng\nDừng lại, hướng máy về vùng sáng đã quét.",
            "INSUFFICIENT_FEATURES" => "Mất mốc · Ít chi tiết\nDừng lại, hướng về đồ vật đã quét.",
            "EXCESSIVE_MOTION" => "Mất mốc · Máy chuyển động nhanh\nDừng lại và giữ máy ổn định.",
            "STALE" or "OUT_OF_ORDER" => "Mất mốc · Gián đoạn ảnh camera\nDừng lại và giữ máy ổn định.",
            _ => "Mất định vị · Dừng lại\nHướng camera về vùng đã quét."
        };
    }
}
