// Lấy từ 3d_grapher: Assets/_Project/Graphing/CompiledFunction.cs
// Phần mới của SliceVR: tự chạy dãy lệnh bằng số double thay cho NCalc.
using System;

namespace SliceVR.Graphing
{
    /// <summary>
    /// Hàm y = f(x) đã biên dịch từ biểu thức kiểu sách giáo khoa. Biên dịch một lần, gọi Evaluate nhiều lần.
    /// Evaluate không cấp phát bộ nhớ.
    /// </summary>
    public sealed class CompiledFunction
    {
        private readonly Instruction[] _code;
        private readonly string[] _names;   // _names[0] là x, sau đó là các hệ số
        private readonly double[] _values;  // cùng thứ tự với _names
        private readonly double[] _stack;

        private CompiledFunction(string source, Instruction[] code, string[] names)
        {
            Source = source;
            _code = code;
            _names = names;
            _values = new double[names.Length];
            for (var i = 1; i < _values.Length; i++) _values[i] = 1.0;
            _stack = new double[code.Length];
        }

        /// <summary>Biểu thức gốc người dùng nhập.</summary>
        public string Source { get; }

        /// <summary>
        /// Biên dịch biểu thức. Trả về false và thông báo lỗi tiếng Việt nếu sai cú pháp.
        /// parameterNames là các hệ số được phép dùng (ví dụ "k" trong "k*sqrt(x)"), mặc định bằng 1.
        /// </summary>
        public static bool TryCompile(string input, out CompiledFunction function, out string error,
            params string[] parameterNames)
        {
            var names = new string[parameterNames.Length + 1];
            names[0] = ExpressionPreprocessor.Variable;
            for (var i = 0; i < parameterNames.Length; i++) names[i + 1] = parameterNames[i].ToLowerInvariant();

            try
            {
                function = new CompiledFunction(input, ExpressionPreprocessor.Parse(input, names), names);
            }
            catch (FormatException ex)
            {
                function = null;
                error = ex.Message;
                return false;
            }

            error = null;
            return true;
        }

        /// <summary>Đổi giá trị một hệ số đã khai báo khi biên dịch.</summary>
        public void SetParameter(string name, double value)
        {
            for (var i = 1; i < _names.Length; i++)
            {
                if (string.Equals(_names[i], name, StringComparison.OrdinalIgnoreCase)) _values[i] = value;
            }
        }

        /// <summary>
        /// Tính f(x). Ngoài tập xác định trả về NaN hoặc vô cực (ví dụ sqrt(-1), 1/0); nơi gọi tự bỏ các điểm đó.
        /// </summary>
        public double Evaluate(double x)
        {
            _values[0] = x;
            var s = _stack;
            var top = -1;
            foreach (var instruction in _code)
            {
                switch (instruction.Op)
                {
                    case OpCode.Constant: s[++top] = instruction.Value; break;
                    case OpCode.Variable: s[++top] = _values[instruction.Index]; break;

                    // Phép hai ngôi: lấy hai số trên cùng, cất lại kết quả.
                    case OpCode.Add: top--; s[top] += s[top + 1]; break;
                    case OpCode.Subtract: top--; s[top] -= s[top + 1]; break;
                    case OpCode.Multiply: top--; s[top] *= s[top + 1]; break;
                    case OpCode.Divide: top--; s[top] /= s[top + 1]; break;
                    case OpCode.Power: top--; s[top] = Math.Pow(s[top], s[top + 1]); break;

                    // Phép một ngôi: thay số trên cùng.
                    case OpCode.Negate: s[top] = -s[top]; break;
                    case OpCode.Square: s[top] *= s[top]; break;
                    case OpCode.Cube: s[top] = s[top] * s[top] * s[top]; break;
                    case OpCode.Sin: s[top] = Math.Sin(s[top]); break;
                    case OpCode.Cos: s[top] = Math.Cos(s[top]); break;
                    case OpCode.Tan: s[top] = Math.Tan(s[top]); break;
                    case OpCode.Cot: s[top] = 1.0 / Math.Tan(s[top]); break;
                    case OpCode.Sqrt: s[top] = Math.Sqrt(s[top]); break;
                    case OpCode.Ln: s[top] = Math.Log(s[top]); break;
                    case OpCode.Log10: s[top] = Math.Log10(s[top]); break;
                    case OpCode.Exp: s[top] = Math.Exp(s[top]); break;
                    case OpCode.Abs: s[top] = Math.Abs(s[top]); break;
                }
            }
            return s[0];
        }
    }
}
