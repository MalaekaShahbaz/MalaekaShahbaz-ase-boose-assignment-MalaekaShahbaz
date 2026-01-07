using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BOOSE;

namespace BooseApp
{
    /// <summary>
    /// Interpreter that supports integer variables, assignments and structured while/end while loops,
    /// plus basic drawing commands: pen, moveto, circle, rect and nested if/else/end if inside blocks.
    /// Implements <see cref="IInterpreter"/>.
    /// </summary>
    public class AppWhile : IInterpreter
    {
        readonly ICanvas _canvas;
        readonly Dictionary<string, int> _vars = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of <see cref="AppWhile"/>.
        /// </summary>
        /// <param name="canvas">Canvas used for drawing; must not be <c>null</c>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> is <c>null</c>.</exception>
        public AppWhile(ICanvas canvas)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        }

        /// <summary>
        /// Execute the supplied program text.
        /// </summary>
        /// <param name="program">Program text. Lines are normalized to LF and split. Null is ignored.</param>
        /// <remarks>
        /// The interpreter executes the script as a top-level block to support nested control structures
        /// (while, if/else). Comment lines start with <c>//</c> or <c>*</c>.
        /// </remarks>
        public void Run(string program)
        {
            if (program == null) return;
            var lines = program.Replace("\r\n", "\n").Split('\n');
            // execute the entire script as a block so nested control flow is supported
            ExecuteBlock(lines, 0, lines.Length);
        }

        /// <summary>
        /// Execute a contiguous block of lines [start, end).
        /// </summary>
        /// <param name="lines">Array of program lines (untrimmed).</param>
        /// <param name="start">Start index (inclusive).</param>
        /// <param name="end">End index (exclusive).</param>
        /// <exception cref="FormatException">Thrown for malformed statements or expressions.</exception>
        /// <exception cref="InvalidOperationException">Thrown when a block terminator is missing (e.g. missing 'end while' or 'end if').</exception>
        void ExecuteBlock(string[] lines, int start, int end)
        {
            int i = start;
            while (i < end)
            {
                var raw = lines[i];
                var line = raw.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("//") || line.StartsWith("*"))
                {
                    i++;
                    continue;
                }

                var lower = line.ToLowerInvariant();

                // int declaration
                if (lower.StartsWith("int "))
                {
                    var tokens = SplitTokens(line.Replace(",", " , "));
                    if (tokens.Count < 2) throw new FormatException("Missing variable name in int declaration");
                    var name = tokens[1];
                    if (tokens.Count >= 4 && tokens[2] == "=")
                    {
                        var expr = JoinTokens(tokens, 3, tokens.Count - 3);
                        _vars[name] = EvalInt(expr);
                    }
                    else
                    {
                        _vars[name] = 0;
                    }
                    i++;
                    continue;
                }

                // assignment (simple)
                var assignIdx = line.IndexOf('=');
                if (assignIdx > 0 && !lower.StartsWith("poke") && !lower.StartsWith("peek"))
                {
                    var left = line.Substring(0, assignIdx).Trim();
                    var right = line.Substring(assignIdx + 1).Trim();
                    _vars[left] = EvalInt(right);
                    i++;
                    continue;
                }

                // while
                if (lower.StartsWith("while "))
                {
                    int startWhile = i;
                    int endWhile = FindMatchingEndWhile(lines, i, end);
                    if (endWhile < 0) throw new InvalidOperationException("Missing 'end while'");
                    var condText = line.Substring(6).Trim();

                    while (EvalCond(condText))
                    {
                        // execute body between startWhile+1 .. endWhile-1
                        ExecuteBlock(lines, startWhile + 1, endWhile);
                    }

                    i = endWhile + 1;
                    continue;
                }

                // if
                if (lower.StartsWith("if "))
                {
                    int startIf = i;
                    int endIf = FindMatchingEndIf(lines, i, end);
                    if (endIf < 0) throw new InvalidOperationException("Missing 'end if'");

                    // find else (if any) between startIf and endIf
                    int elseIndex = FindElseIndex(lines, startIf + 1, endIf);

                    var condText = line.Substring(3).Trim();
                    bool cond = EvalCond(condText);

                    if (cond)
                    {
                        // execute from startIf+1 to elseIndex (or endIf if no else)
                        int execEnd = elseIndex >= 0 ? elseIndex : endIf;
                        ExecuteBlock(lines, startIf + 1, execEnd);
                    }
                    else if (elseIndex >= 0)
                    {
                        // execute else branch from elseIndex+1 to endIf
                        ExecuteBlock(lines, elseIndex + 1, endIf);
                    }

                    i = endIf + 1;
                    continue;
                }

                // regular command or statement
                ExecuteSimpleLine(line);
                i++;
            }
        }

        /// <summary>
        /// Execute a single non-control line (commands already trimmed).
        /// </summary>
        /// <param name="line">Trimmed single command line.</param>
        /// <exception cref="FormatException">Thrown for invalid argument counts or malformed expressions.</exception>
        void ExecuteSimpleLine(string line)
        {
            var parts = SplitTokens(line.Replace(",", " , "));
            if (parts.Count == 0) return;
            var cmd = parts[0].ToLowerInvariant();

            if (cmd == "pen")
            {
                var args = ParseCommaSeparated(JoinTokens(parts, 1, parts.Count - 1));
                if (args.Count != 3) throw new FormatException("pen requires 3 arguments");
                var r = EvalInt(args[0]);
                var g = EvalInt(args[1]);
                var b = EvalInt(args[2]);
                _canvas.SetColour(r, g, b);
                return;
            }

            if (cmd == "moveto")
            {
                var args = ParseCommaSeparated(JoinTokens(parts, 1, parts.Count - 1));
                if (args.Count != 2) throw new FormatException("moveto requires 2 arguments");
                var x = EvalInt(args[0]);
                var y = EvalInt(args[1]);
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
                var w = EvalInt(args[0]);
                var h = EvalInt(args[1]);
                _canvas.Rect(w, h, false);
                return;
            }

            // unknown -> throw so caller logs
            throw new InvalidOperationException($"Unknown statement: {line}");
        }

        /// <summary>
        /// Find the matching <c>end while</c> line for a <c>while</c> starting at <paramref name="startIndex"/>.
        /// </summary>
        /// <param name="lines">Program lines.</param>
        /// <param name="startIndex">Index of the <c>while</c> header.</param>
        /// <param name="limitExclusive">Search limit (exclusive).</param>
        /// <returns>Index of matching <c>end while</c> or -1 if not found.</returns>
        int FindMatchingEndWhile(string[] lines, int startIndex, int limitExclusive)
        {
            int depth = 0;
            for (int k = startIndex; k < limitExclusive; ++k)
            {
                var t = lines[k].Trim().ToLowerInvariant();
                if (t.StartsWith("while ")) depth++;
                else if (t == "end while" || t == "endwhile")
                {
                    depth--;
                    if (depth == 0) return k;
                }
            }
            return -1;
        }

        /// <summary>
        /// Find the matching <c>end if</c> for an <c>if</c> starting at <paramref name="startIndex"/>.
        /// </summary>
        int FindMatchingEndIf(string[] lines, int startIndex, int limitExclusive)
        {
            int depth = 0;
            for (int k = startIndex; k < limitExclusive; ++k)
            {
                var t = lines[k].Trim().ToLowerInvariant();
                if (t.StartsWith("if ")) depth++;
                else if (t == "end if" || t == "endif")
                {
                    depth--;
                    if (depth == 0) return k;
                }
            }
            return -1;
        }

        /// <summary>
        /// Find the <c>else</c> index within an if-block range, ignoring nested if blocks.
        /// </summary>
        int FindElseIndex(string[] lines, int startInclusive, int endExclusive)
        {
            int depth = 0;
            for (int k = startInclusive; k < endExclusive; ++k)
            {
                var t = lines[k].Trim().ToLowerInvariant();
                if (t.StartsWith("if ")) depth++;
                else if (t == "end if" || t == "endif") depth--;
                else if (t == "else" && depth == 0) return k;
            }
            return -1;
        }

        /// <summary>
        /// Parse a comma-separated tokenized expression into a list of argument strings.
        /// </summary>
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
        /// Evaluate an integer expression and return the integer result.
        /// </summary>
        /// <param name="expr">Expression string (tokenized by <see cref="SplitTokens"/>).</param>
        /// <returns>Integer result.</returns>
        int EvalInt(string expr)
        {
            var tokens = SplitTokens(expr);
            var output = new List<string>();
            var ops = new Stack<string>();
            int idx = 0;
            while (idx < tokens.Count)
            {
                var t = tokens[idx];
                if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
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
                idx++;
            }
            while (ops.Count > 0)
            {
                var op = ops.Pop();
                if (op == "(" || op == ")") throw new FormatException("Mismatched parenthesis");
                output.Add(op);
            }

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

        /// <summary>
        /// Evaluate a conditional expression used by control statements.
        /// </summary>
        /// <param name="cond">Condition expression string.</param>
        /// <returns>True when condition is non-zero or comparison evaluates to true.</returns>
        bool EvalCond(string cond)
        {
            var ops = new[] { "<=", ">=", "==", "!=", "<", ">" };
            foreach (var op in ops)
            {
                var idx = cond.IndexOf(op, StringComparison.Ordinal);
                if (idx >= 0)
                {
                    var left = cond.Substring(0, idx).Trim();
                    var right = cond.Substring(idx + op.Length).Trim();
                    var a = EvalInt(left);
                    var b = EvalInt(right);
                    return op switch
                    {
                        "<=" => a <= b,
                        ">=" => a >= b,
                        "==" => a == b,
                        "!=" => a != b,
                        "<"  => a < b,
                        ">"  => a > b,
                        _ => throw new FormatException("Unknown comparison")
                    };
                }
            }
            var v = EvalInt(cond);
            return v != 0;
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
        /// Return true if the token is an arithmetic operator (+, -, *, /).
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
        /// Apply binary arithmetic operator to two operands.
        /// </summary>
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
