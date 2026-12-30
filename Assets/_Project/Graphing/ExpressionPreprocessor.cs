// Lấy từ 3d_grapher: Assets/_Project/Graphing/ExpressionPreprocessor.cs
// Phần mới của SliceVR: sinh dãy lệnh hậu tố thay cho chuỗi NCalc.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace SliceVR.Graphing
{
    internal enum OpCode : byte
    {
        Constant, Variable,
        Add, Subtract, Multiply, Divide, Power,
        Negate, Square, Cube,
        Sin, Cos, Tan, Cot, Sqrt, Ln, Log10, Exp, Abs
    }

    /// <summary>Một lệnh trên ngăn xếp: Value dùng cho Constant, Index (thứ tự biến) dùng cho Variable.</summary>
    internal readonly struct Instruction
    {
        public readonly OpCode Op;
        public readonly int Index;
        public readonly double Value;

        public Instruction(OpCode op, double value = 0, int index = 0)
        {
            Op = op;
            Value = value;
            Index = index;
        }
    }

    /// <summary>
    /// Chuyển biểu thức kiểu sách giáo khoa (2x, sin x, x², -2^2, |x|, √x, 0,5x) sang dãy lệnh hậu tố:
    /// toán hạng đứng trước phép tính, ví dụ x² + 1 thành x, Square, 1, Add.
    /// Lỗi cú pháp ném FormatException với thông báo tiếng Việt.
    /// </summary>
    /// <remarks>
    /// Thứ tự ưu tiên, từ thấp đến cao:
    ///   + -  →  * / và nhân ngầm (2x, x(x+1))  →  dấu âm  →  ^ (kết hợp phải)  →  ², ³  →  số, biến, hàm, ( ), | |
    /// Vì dấu âm thấp hơn ^ nên -2^2 = -(2^2) = -4.
    /// Hàm viết không có ngoặc nhận đối số là tích ngầm phía sau, dừng trước hàm kế tiếp:
    ///   sin 2x = sin(2x), sin x cos x = sin(x)·cos(x), sin x + 1 = sin(x) + 1, sin²x = (sin x)².
    /// </remarks>
    internal static class ExpressionPreprocessor
    {
        public const string Variable = "x";

        private const string SupportedNames = "biến x và các hàm sin, cos, tan, cot, sqrt, ln, log, exp, abs";

        private static readonly Dictionary<string, OpCode> Functions = new Dictionary<string, OpCode>
        {
            { "sin", OpCode.Sin },
            { "cos", OpCode.Cos },
            { "tan", OpCode.Tan },
            { "tg", OpCode.Tan },
            { "cot", OpCode.Cot },
            { "cotg", OpCode.Cot },
            { "sqrt", OpCode.Sqrt },
            { "ln", OpCode.Ln },
            { "log", OpCode.Log10 },
            { "exp", OpCode.Exp },
            { "abs", OpCode.Abs },
        };

        private static readonly Dictionary<string, double> Constants = new Dictionary<string, double>
        {
            { "pi", Math.PI },
            { "e", Math.E },
        };

        /// <summary>variables: tên các biến viết thường, theo đúng thứ tự Index trong lệnh Variable.</summary>
        public static Instruction[] Parse(string input, string[] variables)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                throw Error("Chưa nhập biểu thức.");
            }

            return new Parser(Tokenize(input, variables), variables).ParseAll();
        }

        private static FormatException Error(string message)
        {
            return new FormatException(message);
        }

        // ---------- Tách token ----------

        private enum TokenKind
        {
            Number,
            Name,
            Operator,
            LeftParen,
            RightParen,
            Pipe,
            Root,
            Superscript,
            End
        }

        private struct Token
        {
            public TokenKind Kind;
            public string Text;

            public Token(TokenKind kind, string text)
            {
                Kind = kind;
                Text = text;
            }
        }

        private static List<Token> Tokenize(string input, string[] variables)
        {
            var tokens = new List<Token>();
            var i = 0;
            while (i < input.Length)
            {
                var c = input[i];
                if (char.IsWhiteSpace(c))
                {
                    i++;
                }
                else if (char.IsDigit(c) || (c == '.' && i + 1 < input.Length && char.IsDigit(input[i + 1])))
                {
                    i = ReadNumber(input, i, tokens);
                }
                else if (c == 'π')
                {
                    tokens.Add(new Token(TokenKind.Name, "pi"));
                    i++;
                }
                else if (char.IsLetter(c))
                {
                    var start = i;
                    while (i < input.Length && char.IsLetter(input[i]) && input[i] != 'π')
                    {
                        i++;
                    }
                    SplitNames(input.Substring(start, i - start), variables, tokens);
                }
                else
                {
                    tokens.Add(SymbolToken(c));
                    i++;
                }
            }
            tokens.Add(new Token(TokenKind.End, ""));
            return tokens;
        }

        // Đọc số; dấu phẩy giữa hai chữ số là dấu thập phân kiểu Việt Nam (0,5 = 0.5).
        private static int ReadNumber(string input, int start, List<Token> tokens)
        {
            var i = start;
            while (i < input.Length)
            {
                var c = input[i];
                var isSeparator = (c == '.' || c == ',') && i + 1 < input.Length && char.IsDigit(input[i + 1]);
                if (!char.IsDigit(c) && !isSeparator)
                {
                    break;
                }
                i++;
            }

            var text = input.Substring(start, i - start);
            var normalized = text.Replace(',', '.');
            if (normalized.IndexOf('.') != normalized.LastIndexOf('.'))
            {
                throw Error("Số không hợp lệ: '" + text + "'.");
            }

            // Giữ nguyên chữ người dùng gõ để thông báo lỗi hiện đúng; đổi sang số khi sinh lệnh.
            tokens.Add(new Token(TokenKind.Number, text));
            return i;
        }

        // Tách chuỗi chữ liền nhau thành các tên đã biết, ưu tiên tên dài nhất: "sinx" → sin, x; "2xe" → x, e.
        private static void SplitNames(string run, string[] variables, List<Token> tokens)
        {
            var lower = run.ToLowerInvariant();
            var pos = 0;
            while (pos < lower.Length)
            {
                var matched = 0;
                for (var length = lower.Length - pos; length > 0; length--)
                {
                    var candidate = lower.Substring(pos, length);
                    if (Functions.ContainsKey(candidate) || Constants.ContainsKey(candidate)
                        || Array.IndexOf(variables, candidate) >= 0)
                    {
                        tokens.Add(new Token(TokenKind.Name, candidate));
                        matched = length;
                        break;
                    }
                }

                if (matched == 0)
                {
                    throw Error("Không nhận ra '" + run + "'. Chỉ dùng " + SupportedNames + ".");
                }
                pos += matched;
            }
        }

        private static Token SymbolToken(char c)
        {
            switch (c)
            {
                case '+':
                    return new Token(TokenKind.Operator, "+");
                case '-':
                case '−':
                case '–':
                    return new Token(TokenKind.Operator, "-");
                case '*':
                case '×':
                case '·':
                case '⋅':
                    return new Token(TokenKind.Operator, "*");
                case '/':
                case '÷':
                    return new Token(TokenKind.Operator, "/");
                case '^':
                    return new Token(TokenKind.Operator, "^");
                case '(':
                    return new Token(TokenKind.LeftParen, "(");
                case ')':
                    return new Token(TokenKind.RightParen, ")");
                case '|':
                    return new Token(TokenKind.Pipe, "|");
                case '√':
                    return new Token(TokenKind.Root, "√");
                case '²':
                    return new Token(TokenKind.Superscript, "2");
                case '³':
                    return new Token(TokenKind.Superscript, "3");
                case '=':
                    throw Error("Chỉ nhập vế phải của hàm số, ví dụ x^2 + 1 thay vì y = x^2 + 1.");
                default:
                    throw Error("Ký tự không hợp lệ: '" + c + "'.");
            }
        }

        // ---------- Phân tích cú pháp (đệ quy xuống) ----------

        private sealed class Parser
        {
            private readonly List<Token> _tokens;
            private readonly string[] _variables;
            private readonly List<Instruction> _code = new List<Instruction>();
            private int _pos;
            private int _absDepth;

            public Parser(List<Token> tokens, string[] variables)
            {
                _tokens = tokens;
                _variables = variables;
            }

            private Token Current => _tokens[_pos];

            public Instruction[] ParseAll()
            {
                ParseExpression();
                switch (Current.Kind)
                {
                    case TokenKind.End:
                        return _code.ToArray();
                    case TokenKind.RightParen:
                        throw Error("Thừa dấu ngoặc đóng ')'.");
                    case TokenKind.Pipe:
                        throw Error("Thừa dấu '|'.");
                    case TokenKind.Number:
                        throw Error("Thiếu phép toán trước số '" + Current.Text + "'.");
                    default:
                        throw Error("Không hiểu phần '" + Current.Text + "'.");
                }
            }

            // expression := term (('+' | '-') term)*
            private void ParseExpression()
            {
                ParseTerm();
                while (IsOperator("+") || IsOperator("-"))
                {
                    var op = Next().Text == "+" ? OpCode.Add : OpCode.Subtract;
                    ParseTerm();
                    Emit(op);
                }
            }

            // term := unary (('*' | '/') unary | power)*   — vế sau "power" là nhân ngầm: 2x, x(x+1), 2sin x
            private void ParseTerm()
            {
                ParseUnary();
                while (true)
                {
                    if (IsOperator("*") || IsOperator("/"))
                    {
                        var op = Next().Text == "*" ? OpCode.Multiply : OpCode.Divide;
                        ParseUnary();
                        Emit(op);
                    }
                    else if (StartsImplicitFactor())
                    {
                        ParsePower();
                        Emit(OpCode.Multiply);
                    }
                    else
                    {
                        return;
                    }
                }
            }

            // unary := ('-' | '+') unary | power
            private void ParseUnary()
            {
                if (IsOperator("-"))
                {
                    Next();
                    ParseUnary();
                    Emit(OpCode.Negate);
                    return;
                }
                if (IsOperator("+"))
                {
                    Next();
                    ParseUnary();
                    return;
                }
                ParsePower();
            }

            // power := postfix ('^' unary)?   — kết hợp phải: 2^3^2 = 2^(3^2); cho phép x^-1
            private void ParsePower()
            {
                ParsePostfix();
                if (IsOperator("^"))
                {
                    Next();
                    ParseUnary();
                    EmitPower();
                }
            }

            // postfix := primary ('²' | '³')*
            private void ParsePostfix()
            {
                ParsePrimary();
                while (Current.Kind == TokenKind.Superscript)
                {
                    Emit(Next().Text == "2" ? OpCode.Square : OpCode.Cube);
                }
            }

            private void ParsePrimary()
            {
                var token = Current;
                switch (token.Kind)
                {
                    case TokenKind.Number:
                        Next();
                        EmitConstant(double.Parse(token.Text.Replace(',', '.'), NumberStyles.Float,
                            CultureInfo.InvariantCulture));
                        return;

                    case TokenKind.LeftParen:
                        Next();
                        ParseExpression();
                        Expect(TokenKind.RightParen, "Thiếu dấu ngoặc đóng ')'.");
                        return;

                    case TokenKind.Pipe:
                        Next();
                        _absDepth++;
                        ParseExpression();
                        Expect(TokenKind.Pipe, "Thiếu dấu '|' đóng giá trị tuyệt đối.");
                        _absDepth--;
                        Emit(OpCode.Abs);
                        return;

                    case TokenKind.Root:
                        Next();
                        ParseFunction("sqrt");
                        return;

                    case TokenKind.Name:
                        Next();
                        var index = Array.IndexOf(_variables, token.Text);
                        if (index >= 0)
                        {
                            _code.Add(new Instruction(OpCode.Variable, index: index));
                        }
                        else if (Constants.TryGetValue(token.Text, out var constant))
                        {
                            EmitConstant(constant);
                        }
                        else
                        {
                            ParseFunction(token.Text);
                        }
                        return;

                    case TokenKind.End:
                        throw _pos > 0 && _tokens[_pos - 1].Kind == TokenKind.Operator
                            ? Error("Thiếu số hoặc biến sau '" + _tokens[_pos - 1].Text + "'.")
                            : Error("Biểu thức chưa hoàn chỉnh.");

                    case TokenKind.RightParen:
                        throw Error("Thiếu số hoặc biến trước dấu ')'.");

                    default:
                        throw Error("Thiếu số hoặc biến trước '" + token.Text + "'.");
                }
            }

            // Tên hàm đã được đọc. Có ngoặc: sin(x). Không ngoặc: sin 2x, sin x^2, sin -x. Có thể có mũ: sin²x.
            private void ParseFunction(string name)
            {
                var exponents = new List<OpCode>();
                while (Current.Kind == TokenKind.Superscript)
                {
                    exponents.Add(Next().Text == "2" ? OpCode.Square : OpCode.Cube);
                }

                if (Current.Kind == TokenKind.LeftParen)
                {
                    ParsePrimary();
                }
                else if (Current.Kind == TokenKind.End || Current.Kind == TokenKind.RightParen
                         || Current.Kind == TokenKind.Pipe && _absDepth > 0
                         || Current.Kind == TokenKind.Operator && Current.Text != "-")
                {
                    throw Error("Hàm " + name + " thiếu đối số.");
                }
                else
                {
                    ParseBareArgument();
                }

                Emit(Functions[name]);
                foreach (var exponent in exponents)
                {
                    Emit(exponent);
                }
            }

            private void ParseBareArgument()
            {
                if (IsOperator("-"))
                {
                    Next();
                    ParseBareArgument();
                    Emit(OpCode.Negate);
                    return;
                }

                ParsePower();
                while (StartsImplicitFactor() && !StartsFunction())
                {
                    ParsePower();
                    Emit(OpCode.Multiply);
                }
            }

            private void Emit(OpCode op)
            {
                _code.Add(new Instruction(op));
            }

            private void EmitConstant(double value)
            {
                _code.Add(new Instruction(OpCode.Constant, value));
            }

            // Số mũ vừa được sinh ra. Mũ 2 và 3 đổi thành phép nhân vì nhanh hơn Math.Pow nhiều lần.
            private void EmitPower()
            {
                var last = _code[_code.Count - 1];
                if (last.Op == OpCode.Constant && (last.Value == 2 || last.Value == 3))
                {
                    _code[_code.Count - 1] = new Instruction(last.Value == 2 ? OpCode.Square : OpCode.Cube);
                }
                else
                {
                    Emit(OpCode.Power);
                }
            }

            // Không nhân ngầm trước số ("x 2" là lỗi) và trước '|' khi đang ở trong | | (đó là dấu đóng).
            private bool StartsImplicitFactor()
            {
                switch (Current.Kind)
                {
                    case TokenKind.Name:
                    case TokenKind.LeftParen:
                    case TokenKind.Root:
                        return true;
                    case TokenKind.Pipe:
                        return _absDepth == 0;
                    default:
                        return false;
                }
            }

            private bool StartsFunction()
            {
                return Current.Kind == TokenKind.Root
                       || Current.Kind == TokenKind.Name && Functions.ContainsKey(Current.Text);
            }

            private bool IsOperator(string op)
            {
                return Current.Kind == TokenKind.Operator && Current.Text == op;
            }

            private Token Next()
            {
                return _tokens[_pos++];
            }

            private void Expect(TokenKind kind, string message)
            {
                if (Current.Kind != kind)
                {
                    throw Error(message);
                }
                Next();
            }
        }
    }
}
