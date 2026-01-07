using System;
using System.Collections.Generic;
using System.Text;
using System.Globalization;
using BOOSE;

namespace BooseApp
{
    /// <summary>
    /// Small boolean expression interpreter.
    /// </summary>
    /// <remarks>
    /// Supports:
    /// - boolean declarations/assignments: <c>boolean a = true</c> or <c>a = b && c</c>
    /// - literals: <c>true</c>, <c>false</c>
    /// - operators: <c>!</c> (not), <c>&amp;&amp;</c> (and), <c>||</c> (or), parentheses
    /// - command: <c>write &lt;expr&gt;</c> — writes boolean text via the provided canvas
    ///   (<see cref="BOOSE.ICanvas.WriteText"/>) at the current pen position.
    /// Additionally supports simple drawing commands: <c>pen</c>, <c>moveto</c>, <c>circle</c>, <c>rect</c>.
    /// Variables are stored case-insensitively.
    /// </remarks>
    public class AppBool : IInterpreter                 
    {
        readonly ICanvas _canvas;
        readonly Dictionary<string, bool> _vars = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of <see cref="AppBool"/>.
        /// </summary>
        /// <param name="canvas">Canvas used for output; must not be <c>null</c>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> is <c>null</c>.</exception>
        public AppBool(ICanvas canvas)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        }

        /// <summary>
        /// Execute a multi-line boolean program.
        /// </summary>
        /// <param name="program">
        /// Program text. Lines are split by LF and trimmed. <c>null</c> is ignored.
        /// </param>
        /// <remarks>
        /// Each non-empty, non-comment line is processed by <see cref="ProcessLine"/>.
        /// Comment lines start with <c>//</c> or <c>*</c>.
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
        /// Process a single trimmed line of program input.
        /// </summary>
        /// <param name="line">A single program line (not null/empty).</param>
        /// <remarks>
        /// Recognizes:
        /// - <c>boolean &lt;name&gt;[ = &lt;expr&gt;]</c> declarations,
        /// - assignments <c>&lt;name&gt; = &lt;expr&gt;</c>,
        /// - <c>write &lt;expr&gt;</c> which writes a boolean string to the canvas,
        /// - drawing commands: <c>pen</c>, <c>moveto</c>, <c>circle</c>, <c>rect</c>.
        /// </remarks>
        /// <exception cref="FormatException">Thrown for malformed statements.</exception>
        void ProcessLine(string line)
        {
            var parts = SplitTokens(line.Replace(",", " , "));
            if (parts.Count == 0) return;

            // boolean declaration: boolean name [= expr]
            if (parts[0].Equals("boolean", StringComparison.OrdinalIgnoreCase))
            {
                if (parts.Count < 2) throw new FormatException("Missing variable name in boolean declaration");
                var name = parts[1];
                if (parts.Count >= 4 && parts[2] == "=")
                {
                    var expr = JoinTokens(parts, 3, parts.Count - 3);
                    _vars[name] = EvalBool(expr);
                }
                else
                {
                    _vars[name] = false;
                }
                return;
            }

            // assignment: name = expr
            if (parts.Count >= 3 && parts[1] == "=")
            {
                var name = parts[0];
                var expr = JoinTokens(parts, 2, parts.Count - 2);
                _vars[name] = EvalBool(expr);
                return;
            }

            var cmd = parts[0].ToLowerInvariant();

            // drawing commands support (simple integer args)
            if (cmd == "pen")
            {
                var args = ParseCommaSeparated(JoinTokens(parts, 1, parts.Count - 1));
                if (args.Count != 3) throw new FormatException("pen requires 3 arguments");
                var r = EvalInt(args[0]); var g = EvalInt(args[1]); var b = EvalInt(args[2]);
                _canvas.SetColour(r, g, b);
                return;
            }

            if (cmd == "moveto")
            {
                var args = ParseCommaSeparated(JoinTokens(parts, 1, parts.Count - 1));
                if (args.Count != 2) throw new FormatException("moveto requires 2 arguments");
                var x = EvalInt(args[0]); var y = EvalInt(args[1]);
                _canvas.MoveTo(x, y);
                return;
            }

            if (cmd == "circle")
            {
                var expr = JoinTokens(parts, 1, parts.Count - 1);
                var r = EvalInt(expr);
                _canvas.Circle(r, false);
                return;
            }

            if (cmd == "rect")
            {
                var args = ParseCommaSeparated(JoinTokens(parts, 1, parts.Count - 1));
                if (args.Count != 2) throw new FormatException("rect requires 2 arguments");
                var w = EvalInt(args[0]); var h = EvalInt(args[1]);
                _canvas.Rect(w, h, false);
                return;
            }

            if (cmd == "write")
            {
                if (parts.Count < 2) throw new FormatException("write requires an expression");
                var expr = JoinTokens(parts, 1, parts.Count - 1);
                var v = EvalBool(expr);
                _canvas.WriteText(v.ToString());
                return;
            }

            throw new InvalidOperationException($"Unknown command or statement: {line}");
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
                else if (c == '&' && i + 1 < line.Length && line[i + 1] == '&')
                {
                    if (sb.Length > 0) { res.Add(sb.ToString()); sb.Clear(); }
                    res.Add("&&"); i++;
                }
                else if (c == '|' && i + 1 < line.Length && line[i + 1] == '|')
                {
                    if (sb.Length > 0) { res.Add(sb.ToString()); sb.Clear(); }
                    res.Add("||"); i++;
                }
                else if (c == '!' || c == '(' || c == ')' || c == ',' || c == '+' || c == '-' || c == '*' || c == '/')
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

        bool EvalBool(string expr)
        {
            // shunting-yard for boolean expressions, then evaluate RPN
            var tokens = SplitTokens(expr);
            var output = new List<string>();
            var ops = new Stack<string>();
            int i = 0;
            while (i < tokens.Count)
            {
                var t = tokens[i].ToLowerInvariant();
                if (t == "true" || t == "false" || IsIdentifier(t))
                {
                    output.Add(tokens[i]);
                }
                else if (IsOperator(t))
                {
                    while (ops.Count > 0 && ops.Peek() != "(" && (
                        (IsBinaryOperator(ops.Peek()) && Precedence(ops.Peek()) >= Precedence(t)) ||
                        (ops.Peek() == "!" && Precedence(ops.Peek()) > Precedence(t))
                        ))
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
                    while (ops.Count > 0 && ops.Peek() != "(") output.Add(ops.Pop());
                    if (ops.Count == 0) throw new FormatException("Mismatched parenthesis");
                    ops.Pop();
                }
                else
                {
                    throw new FormatException($"Unexpected token '{t}' in boolean expression");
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
            var stack = new Stack<bool>();
            foreach (var tk in output)
            {
                var t = tk.ToLowerInvariant();
                if (t == "true") stack.Push(true);
                else if (t == "false") stack.Push(false);
                else if (IsIdentifier(t))
                {
                    if (!_vars.TryGetValue(tk, out var v)) throw new KeyNotFoundException($"Undefined boolean '{tk}'");
                    stack.Push(v);
                }
                else if (t == "!" && stack.Count > 0)
                {
                    var a = stack.Pop();
                    stack.Push(!a);
                }
                else if (t == "&&" || t == "||")
                {
                    if (stack.Count < 2) throw new FormatException("Invalid binary boolean expression");
                    var b = stack.Pop();
                    var a = stack.Pop();
                    if (t == "&&") stack.Push(a && b);
                    else stack.Push(a || b);
                }
                else
                {
                    throw new FormatException($"Invalid RPN token '{tk}'");
                }
            }

            if (stack.Count != 1) throw new FormatException("Invalid boolean expression evaluation");
            return stack.Pop();
        }

        int EvalInt(string expr)
        {
            // minimal integer evaluator used for drawing arguments:
            // supports single integer literals, single identifiers mapped from boolean vars (true=1,false=0)
            var tokens = SplitTokens(expr);
            if (tokens.Count == 0) throw new FormatException("Empty integer expression");
            if (tokens.Count == 1)
            {
                var t = tokens[0];
                if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)) return n;
                if (string.Equals(t, "true", StringComparison.OrdinalIgnoreCase)) return 1;
                if (string.Equals(t, "false", StringComparison.OrdinalIgnoreCase)) return 0;
                if (_vars.TryGetValue(t, out var bv)) return bv ? 1 : 0;
                throw new FormatException($"Invalid integer expression '{expr}'");
            }

            // fallback: try to evaluate a simple expression without full shunting-yard:
            // join and attempt to parse as integer
            var joined = JoinTokens(tokens, 0, tokens.Count);
            if (int.TryParse(joined, NumberStyles.Integer, CultureInfo.InvariantCulture, out var r)) return r;
            throw new FormatException($"Unsupported integer expression '{expr}'");
        }

        static bool IsIdentifier(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            return char.IsLetter(s[0]) || s[0] == '_';
        }

        static bool IsOperator(string s) => s == "!" || s == "&&" || s == "||";

        static bool IsBinaryOperator(string s) => s == "&&" || s == "||";

        static int Precedence(string op) => op switch
        {
            "!" => 3,
            "&&" => 2,
            "||" => 1,
            _ => 0
        };
    }
}
