using System;
using System.Collections.Generic;
using UnityEngine;

namespace VRControls
{
    /// <summary>Giữ các vị trí đã đo cho đến khi đo lại. Không nội suy giữa hai mẫu.</summary>
    public sealed class JoystickTravel
    {
        // 5% per cell. Repeated stationary samples take no additional memory.
        private const int Steps = 20;
        private readonly bool[,] _visited = new bool[2 * Steps + 1, 2 * Steps + 1];
        private readonly bool[] _levels = new bool[Steps + 1];
        private readonly List<Vector2> _positions = new List<Vector2>();
        public IReadOnlyList<Vector2> Positions => _positions;
        public Vector2 Current { get; private set; }
        public bool ReachedEdge => _levels[Steps];
        public int IntermediateLevels { get; private set; }

        public void Record(Vector2 sample)
        {
            Current = sample;
            int x = Mathf.RoundToInt(Mathf.Clamp(sample.x, -1, 1) * Steps);
            int y = Mathf.RoundToInt(Mathf.Clamp(sample.y, -1, 1) * Steps);
            if (_visited[x + Steps, y + Steps]) return;
            _visited[x + Steps, y + Steps] = true;
            _positions.Add(new Vector2(x, y) / Steps);

            int level = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            if (level > 0 && level < Steps && !_levels[level]) IntermediateLevels++;
            _levels[level] = true;
        }

        public void Clear()
        {
            Current = Vector2.zero;
            IntermediateLevels = 0;
            _positions.Clear();
            Array.Clear(_visited, 0, _visited.Length);
            Array.Clear(_levels, 0, _levels.Length);
        }
    }
}
