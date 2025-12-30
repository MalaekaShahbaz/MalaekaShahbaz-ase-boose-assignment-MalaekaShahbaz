using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BOOSE;

namespace BooseApp
{
    /// <summary>
    /// Minimal interpreter for the small BOOSE-like script shown by the user.
    /// - supports: variable declarations/assignments (int), basic expressions (+,-,*,/, parentheses)
    /// - commands: pen r,g,b   moveto x,y   circle radius   rect width,height
    /// - variable names may be used as arguments (e.g. circle radius, pen red,0,0)
    /// This class is intentionally small and deterministic so it can be used from UI tests.
    /// </summary>
    public class AppInt : IInterpreter
    {
        readonly ICanvas _canvas;
        readonly Dictionary<string, int> _vars = new(StringComparer.OrdinalIgnoreCase);

        public AppInt(ICanvas canvas)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        }

        public void Run(string program)
        {
            if (program == null) return;
            var lines = program.Replace("\r\n", "\n").Split('\n');
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (string.IsNullOrEmpty(line)) continue;
                if (line.StartsWith("//") || line.StartsWith("*")) continue; // comment
                try
                {
                    ProcessLine(line);
                }
                catch (Exception ex)
                {
                    // swallow for now; caller (UI) can display errors.
                    throw new InvalidOperationException($"Error processing line: '{line}' - {ex.Message}", ex);
                }
            }
        }

        void ProcessLine(string line)
        {
            // normalize spacing around commas
            line = line.Replace(",", " , ");
            var parts = SplitTokens(line);

            if (parts.Count == 0) return;

            // variable declaration: int name [= expr]
            if (parts[0].Equals("int", StringComparison.OrdinalIgnoreCase))
            {
                if (parts.Count < 2) throw new FormatException("Missing variable name in int declaration");
                var name = parts[1];
                if (parts.Count >= 4 && parts[2] == "=")
                {
                    var expr = JoinTokens(parts, 3, parts.Count - 3);
                    var value = Eval(expr);
                    _vars[name] = value;
                }
                else
                {
                    _vars[name] = 0;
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

            // Commands
            var cmd = parts[0].ToLowerInvariant();
            if (cmd == "pen")
            {
                // arguments separated by commas
                var argText = JoinTokens(parts, 1, parts.Count - 1);
                var args = ParseCommaSeparated(argText);
                if (args.Count != 3) throw new FormatException("pen requires 3 arguments");
                var r = Eval(args[0]);
                var g = Eval(args[1]);
                var b = Eval(args[2]);
                _canvas.SetColour(r, g, b);
                return;
            }

            if (cmd == "moveto")
            {
                var argText = JoinTokens(parts, 1, parts.Count - 1);
                var args = ParseCommaSeparated(argText);
                if (args.Count != 2) throw new FormatException("moveto requires 2 arguments");
                var x = Eval(args[0]);
                var y = Eval(args[1]);
                _canvas.MoveTo(x, y);
                return;
            }

            if (cmd == "circle")
            {
                if (parts.Count < 2) throw new FormatException("circle requires 1 argument");
                var expr = JoinTokens(parts, 1, parts.Count - 1);
                var r = Eval(expr);
                _canvas.Circle(r, false); // outline so false
                return;
            }

            if (cmd == "rect")
            {
                var argText = JoinTokens(parts, 1, parts.Count - 1);
                var args = ParseCommaSeparated(argText);
                if (args.Count != 2) throw new FormatException("rect requires 2 arguments");
                var w = Eval(args[0]);
                var h = Eval(args[1]);
                _canvas.Rect(w, h, false);
                return;
            }

            // unknown command -> ignore or throw
            throw new InvalidOperationException($"Unknown command or statement: {line}");
        }

        List<string> ParseCommaSeparated(string tokenized)
        {
            // tokenized is a string where commas were preserved as tokens: reconstruct simple split
            // But preserve expressions with spaces/parentheses.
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

        int Eval(string expr)
        {
            // Convert to tokens with SplitTokens and use shunting-yard to evaluate basic arithmetic.
            var tokens = SplitTokens(expr);
            var output = new List<string>();
            var ops = new Stack<string>();
            int i = 0;
            while (i < tokens.Count)
            {
                var t = tokens[i];
                if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    output.Add(t);
                }
                else if (IsIdentifier(t))
                {
                    // push resolved value as integer literal
                    if (!_vars.TryGetValue(t, out var v))
                        throw new KeyNotFoundException($"Undefined variable '{t}' in expression");
                    output.Add(v.ToString(CultureInfo.InvariantCulture));
                }
                else if (IsOperator(t))
                {
                    while (ops.Count > 0 && IsOperator(ops.Peek()) && Precedence(ops.Peek()) >= Precedence(t))
                    {
                        output.Add(ops.Pop());
                    }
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
                    ops.Pop(); // remove '('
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

            // evaluate RPN
            var stack = new Stack<int>();
            foreach (var tk in output)
            {
                if (int.TryParse(tk, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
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

        static bool IsIdentifier(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            if (char.IsLetter(s[0]) || s[0] == '_') return true;
            return false;
        }

        static bool IsOperator(string s) => s == "+" || s == "-" || s == "*" || s == "/";

        static int Precedence(string op) => op switch
        {
            "+" => 1,
            "-" => 1,
            "*" => 2,
            "/" => 2,
            _ => 0
        };

        static int ApplyOp(int a, int b, string op) => op switch
        {
            "+" => a + b,
            "-" => a - b,
            "*" => a * b,
            "/" => b == 0 ? throw new DivideByZeroException() : a / b,
            _ => throw new InvalidOperationException($"Unsupported operator {op}")
        };
    }
}