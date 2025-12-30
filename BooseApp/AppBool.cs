using System;
using System.Collections.Generic;
using System.Text;
using BOOSE;

namespace BooseApp
{
    /// <summary>
    /// Small boolean interpreter:
    /// - boolean declarations/assignments: "boolean a = true" or "a = b && c"
    /// - supports literals: true, false
    /// - operators: ! (not), && (and), || (or), parentheses
    /// - command: write <expr>
    /// Writes boolean text via canvas.WriteText at current pen position.
    /// </summary>
    public class AppBool : IInterpreter
    {
        readonly ICanvas _canvas;
        readonly Dictionary<string, bool> _vars = new(StringComparer.OrdinalIgnoreCase);

        public AppBool(ICanvas canvas)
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
                if (line.StartsWith("//") || line.StartsWith("*")) continue;
                ProcessLine(line);
            }
        }

        void ProcessLine(string line)
        {
            var parts = SplitTokens(line);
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
                else if (c == '!' || c == '(' || c == ')')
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
                    // handle precedence: '!' (unary, highest, right-assoc), '&&' (2, left), '||' (1, left)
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
