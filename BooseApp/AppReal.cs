using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BOOSE;

namespace BooseApp
{
    /// <summary>
    /// Simple real-number interpreter for a small BOOSE-like script.
    /// </summary>
    /// <remarks>
    /// Supports:
    /// - <c>real</c> variable declarations/assignments (e.g. <c>real pi = 3.14</c>),
    /// - arithmetic with <c>+ - * /</c> and parentheses,
    /// - commands: <c>pen r,g,b</c>, <c>moveto x,y</c>, <c>circle radius</c>, <c>write expr</c>.
    /// Variables and numeric literals are parsed as <see cref="double"/>.
    /// </remarks>
    public class AppReal : IInterpreter
    {
        readonly ICanvas _canvas;
        readonly Dictionary<string, double> _vars = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of <see cref="AppReal"/>.
        /// </summary>
        /// <param name="canvas">Canvas used for drawing and text output. Must not be <c>null</c>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> is <c>null</c>.</exception>
        public AppReal(ICanvas canvas)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));                
        }

        /// <summary>
        /// Execute a multi-line program.
        /// </summary>
        /// <param name="program">Program text. Lines are normalized to LF and split. Null is ignored.</param>
        /// <remarks>
        /// Each non-empty, non-comment line is passed to <see cref="ProcessLine"/>.
        /// Comments start with <c>//</c> or <c>*</c>.
        /// </remarks>
        public void Run(string program)
        {
            if (program == null) return;
            var lines = program.Replace("\r\n", "\n").Split('\n');
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (string.IsNullOrEmpty(line)) continue;
                if (line.StartsWith("//") || line.StartsWith("*")) continue;
                ProcessLine(line);
            }
        }

        /// <summary>
        /// Process a single program line (declaration, assignment or command).
        /// </summary>
        /// <param name="line">A trimmed program line.</param>
        /// <exception cref="FormatException">Thrown for malformed statements or wrong argument counts.</exception>
        void ProcessLine(string line)
        {
            // normalize commas into tokens
            line = line.Replace(",", " , ");
            var parts = SplitTokens(line);
            if (parts.Count == 0) return;

            // real declaration: real name [= expr]
            if (parts[0].Equals("real", StringComparison.OrdinalIgnoreCase))
            {
                if (parts.Count < 2) throw new FormatException("Missing variable name in real declaration");
                var name = parts[1];
                if (parts.Count >= 4 && parts[2] == "=")
                {
                    var expr = JoinTokens(parts, 3, parts.Count - 3);
                    var value = Eval(expr);
                    _vars[name] = value;
                }
                else
                {
                    _vars[name] = 0.0;
                }
                return;
            }

            // assignment: name = expr
            if (parts.Count >= 3 && parts[1] == "=")
            {
                var name = parts[0];
                var expr = JoinTokens(parts, 2, parts.Count - 2);
                var value = Eval(expr);
                _vars[name] = value;
                return;
            }

            var cmd = parts[0].ToLowerInvariant();
            if (cmd == "pen")
            {
                var argText = JoinTokens(parts, 1, parts.Count - 1);
                var args = ParseCommaSeparated(argText);
                if (args.Count != 3) throw new FormatException("pen requires 3 arguments");
                var r = (int)ClampToByte(Eval(args[0]));
                var g = (int)ClampToByte(Eval(args[1]));
                var b = (int)ClampToByte(Eval(args[2]));
                _canvas.SetColour(r, g, b);
                return;
            }

            if (cmd == "moveto")
            {
                var argText = JoinTokens(parts, 1, parts.Count - 1);
                var args = ParseCommaSeparated(argText);
                if (args.Count != 2) throw new FormatException("moveto requires 2 arguments");
                var x = (int)Math.Round(Eval(args[0]));
                var y = (int)Math.Round(Eval(args[1]));
                _canvas.MoveTo(x, y);
                return;
            }

            if (cmd == "circle")
            {
                if (parts.Count < 2) throw new FormatException("circle requires 1 argument");
                var expr = JoinTokens(parts, 1, parts.Count - 1);
                var r = Eval(expr);
                var ir = (int)Math.Round(r);
                _canvas.Circle(ir, false);
                return;
            }

            if (cmd == "write")
            {
                if (parts.Count < 2) throw new FormatException("write requires an expression");
                var expr = JoinTokens(parts, 1, parts.Count - 1);
                var v = Eval(expr);
                // draw text at current pen position using canvas WriteText
                _canvas.WriteText(v.ToString(CultureInfo.InvariantCulture));
                return;
            }

            throw new InvalidOperationException($"Unknown command or statement: {line}");
        }

        /// <summary>
        /// Parse a comma-separated tokenized expression into argument strings.
        /// </summary>
        /// <param name="tokenized">A tokenized string (commas preserved).</param>
        /// <returns>List of trimmed argument expressions.</returns>
        List<string> ParseCommaSeparated(string tokenized)
        {
            var tokens = SplitTokens(tokenized);
            var list = new List<string>();
            var sb = new StringBuilder();
            foreach (var t in tokens)
            {
                if (t == ",")
                {
                    list.Add(sb.ToString().Trim());
                    sb.Clear();
                }
                else
                {
                    if (sb.Length > 0) sb.Append(' ');
                    sb.Append(t);
                }
            }
            if (sb.Length > 0) list.Add(sb.ToString().Trim());
            return list;
        }

        /// <summary>
        /// Split a line into tokens. Operators and parentheses are returned as separate tokens.
        /// </summary>
        /// <param name="line">Input text to split.</param>
        /// <returns>List of tokens.</returns>
        static List<string> SplitTokens(string line)
        {
            var res = new List<string>();
            var sb = new StringBuilder();
            for (int i = 0; i < line.Length; ++i)
            {
                var c = line[i];
                if (char.IsWhiteSpace(c))
                {
                    if (sb.Length > 0) { res.Add(sb.ToString()); sb.Clear(); }
                }
                else if (c == ',' || c == '(' || c == ')' || c == '+' || c == '-' || c == '*' || c == '/')
                {
                    if (sb.Length > 0) { res.Add(sb.ToString()); sb.Clear(); }
                    res.Add(c.ToString());
                }
                else
                {
                    sb.Append(c);
                }
            }
            if (sb.Length > 0) res.Add(sb.ToString());
            return res;
        }

        /// <summary>
        /// Join a contiguous range of tokens into a single expression string.
        /// </summary>
        /// <param name="tokens">Token list.</param>
        /// <param name="start">Start index.</param>
        /// <param name="count">Number of tokens.</param>
        /// <returns>Joined string (tokens separated by single spaces).</returns>
        static string JoinTokens(List<string> tokens, int start, int count)
        {
            if (count <= 0) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < count; ++i)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(tokens[start + i]);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Evaluate an arithmetic expression (double) using the shunting-yard algorithm.
        /// </summary>
        /// <param name="expr">Expression string (tokenized by <see cref="SplitTokens"/>).</param>
        /// <returns>Evaluated <see cref="double"/> result.</returns>
        /// <exception cref="FormatException">Thrown for malformed expressions.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when a referenced variable is undefined.</exception>
        double Eval(string expr)
        {
            var tokens = SplitTokens(expr);
            var output = new List<string>();
            var ops = new Stack<string>();
            int i = 0;
            while (i < tokens.Count)
            {
                var t = tokens[i];
                if (double.TryParse(t, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _))
                {
                    output.Add(t);
                }
                else if (IsIdentifier(t))
                {
                    if (!_vars.TryGetValue(t, out var v))
                        throw new KeyNotFoundException($"Undefined variable '{t}' in expression");
                    output.Add(v.ToString(CultureInfo.InvariantCulture));
                }
                else if (IsOperator(t))
                {
                    while (ops.Count > 0 && IsOperator(ops.Peek()) && Precedence(ops.Peek()) >= Precedence(t))
                        output.Add(ops.Pop());
                    ops.Push(t);
                }
                else if (t == "(")
                {
                    ops.Push(t);
                }
                else if (t == ")")
                {
                    while (ops.Count > 0 && ops.Peek() != "(")
                        output.Add(ops.Pop());
                    if (ops.Count == 0) throw new FormatException("Mismatched parenthesis");
                    ops.Pop();
                }
                else
                {
                    throw new FormatException($"Unexpected token '{t}' in expression");
                }
                i++;
            }
            while (ops.Count > 0)
            {
                var op = ops.Pop();
                if (op == "(" || op == ")") throw new FormatException("Mismatched parenthesis");
                output.Add(op);
            }

            var stack = new Stack<double>();
            foreach (var tk in output)
            {
                if (double.TryParse(tk, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var n))
                {
                    stack.Push(n);
                }
                else if (IsOperator(tk))
                {
                    if (stack.Count < 2) throw new FormatException("Invalid expression");
                    var b = stack.Pop();
                    var a = stack.Pop();
                    stack.Push(ApplyOp(a, b, tk));
                }
                else
                {
                    throw new FormatException($"Invalid RPN token '{tk}'");
                }
            }
            if (stack.Count != 1) throw new FormatException("Invalid expression evaluation");
            return stack.Pop();
        }

        /// <summary>
        /// Return true when <paramref name="s"/> is a valid identifier (letter or underscore first).
        /// </summary>
        static bool IsIdentifier(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            return char.IsLetter(s[0]) || s[0] == '_';
        }

        /// <summary>
        /// Return true if the token is an arithmetic operator (<c>+</c>, <c>-</c>, <c>*</c>, <c>/</c>).
        /// </summary>
        static bool IsOperator(string s) => s == "+" || s == "-" || s == "*" || s == "/";

        /// <summary>
        /// Return precedence value for arithmetic operators.
        /// </summary>
        static int Precedence(string op) => op switch
        {
            "+" => 1,
            "-" => 1,
            "*" => 2,
            "/" => 2,
            _ => 0
        };

        /// <summary>
        /// Apply binary arithmetic operator to two double operands.
        /// </summary>
        static double ApplyOp(double a, double b, string op) => op switch
        {
            "+" => a + b,
            "-" => a - b,
            "*" => a * b,
            "/" => b == 0.0 ? throw new DivideByZeroException() : a / b,
            _ => throw new InvalidOperationException($"Unsupported operator {op}")
        };

        /// <summary>
        /// Clamp a double value to the 0..255 range and round to nearest integer value returned as double.
        /// Returns 0 for NaN/Infinity.
        /// </summary>
        static double ClampToByte(double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) return 0;
            if (d < 0) return 0;
            if (d > 255) return 255;
            return Math.Round(d);
        }
    }
}
