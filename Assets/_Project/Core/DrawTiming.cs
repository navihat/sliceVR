namespace SliceVR.Core
{
    /// <summary>Thời gian của lần vẽ mặt gần nhất, tính bằng mili giây.</summary>
    public readonly struct DrawTiming
    {
        public int PointCount { get; }

        /// <summary>Phân tích biểu thức.</summary>
        public double CompileMs { get; }

        /// <summary>Tính z tại mọi điểm lưới.</summary>
        public double EvaluateMs { get; }

        /// <summary>Nối tam giác, tính pháp tuyến và nạp Mesh.</summary>
        public double MeshMs { get; }

        public DrawTiming(int pointCount, double compileMs, double evaluateMs, double meshMs)
        {
            PointCount = pointCount;
            CompileMs = compileMs;
            EvaluateMs = evaluateMs;
            MeshMs = meshMs;
        }
    }
}
