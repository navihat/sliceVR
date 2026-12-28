using System.Collections.Generic;

namespace SliceVR.UI
{
    /// <summary>
    /// Biểu thức đang nhập bằng bàn phím nhìn giữ. Mỗi phím thêm một cụm ("sin(", "x", "2"),
    /// nên xoá lùi bỏ cả cụm thay vì từng ký tự.
    /// </summary>
    public sealed class ExpressionInput
    {
        public const int MaxLength = 48;

        private readonly List<string> _tokens = new List<string>();

        public string Text => string.Concat(_tokens);

        public bool Append(string token)
        {
            if (Text.Length + token.Length > MaxLength) return false;
            _tokens.Add(token);
            return true;
        }

        public void Backspace()
        {
            if (_tokens.Count > 0) _tokens.RemoveAt(_tokens.Count - 1);
        }

        public void Clear() => _tokens.Clear();
    }
}
