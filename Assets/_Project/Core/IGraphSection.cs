using System.Collections.Generic;
using UnityEngine;

namespace SliceVR.Core
{
    /// <summary>Giao của mặt đang vẽ với một mặt phẳng tọa độ, theo trục toán học.</summary>
    public interface IGraphSection
    {
        string Draw(string expression, float range, float zLimit);
        void Cut(SectionAxis axis, float value, List<Vector2[]> segments);
    }

    public enum SectionAxis { X, Y, Z }
}
