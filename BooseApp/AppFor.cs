using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BOOSE;
using System.Diagnostics;

namespace BooseApp
{
    /// <summary>
    /// Interpreter that supports integer variables, assignments and structured for/end for loops,
    /// plus basic drawing commands: <c>pen</c>, <c>moveto</c>, <c>circle</c>, <c>rect</c>.
    /// </summary>
    /// <remarks>
    /// For header syntax:
    /// <code>
    /// for &lt;var&gt; = &lt;start&gt; to &lt;end&gt; [step &lt;stepExpr&gt;]
    /// </code>
    /// Example:
    /// <code>
    /// for count = 1 to 20 step 2
    ///     circle count * 10
    /// end for
    /// </code>
    /// Implements <see cref="IInterpreter"/>.
    /// </remarks>
    public class AppFor : IInterpreter
    {
        readonly ICanvas _canvas;
        readonly Dictionary<string, int> _vars = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of <see cref="AppFor"/>.
        /// </summary>
        /// <param name="canvas">Canvas instance used for drawing; must not be <c>null</c>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> is <c>null</c>.</exception>
        public AppFor(ICanvas canvas)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        }

        /// <summary>
        /// Execute a multi-line program.
        /// </summary>
        /// <param name="program">
        /// Program text. Lines are normalized to LF and split. Null is ignored.
        /// </param>
        /// <remarks>
        /// Each non-empty, non-comment (<c>//</c> or <c>*</c>) line is processed by <see cref="ExecuteBlock"/>.
        /// </remarks>
        public void Run(string program)
        {
            if (program == null) return;
            var lines = program.Replace("\r\n", "\n").Split('\n');
            ExecuteBlock(lines, 0, lines.Length);
        }

        /// <summary>
        /// Execute a block of lines (used for top-level and nested blocks).
        /// </summary>
        /// <param name="lines">Array of program lines (untrimmed).</param>
        /// <param name="startInclusive">Start index in <paramref name="lines"/> (inclusive).</param>
        /// <param name="endExclusive">End index in <paramref name="lines"/> (exclusive).</param>
        /// <exception cref="FormatException">Thrown for malformed statements or headers.</exception>
        /// <exception cref="InvalidOperationException">Thrown when matching block terminators are missing.</exception>
        void ExecuteBlock(string[] lines, int startInclusive, int endExclusive)
        {
            int i = startInclusive;
            while (i < endExclusive)
            {
                var raw = lines[i];
                var line = raw.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("//") || line.StartsWith("*"))
                {
                    i++; continue;
                }

                var l = line.ToLowerInvariant();

                // int declaration
                if (l.StartsWith("int "))
                {
                    var tokens = SplitTokens(line.Replace(",", " , "));
                    if (tokens.Count < 2) throw new FormatException("Missing variable name in int declaration");
                    var name = tokens[1];
                    if (tokens.Count >= 4 && tokens[2] == "=")
                        _vars[name] = EvalInt(JoinTokens(tokens, 3, tokens.Count - 3));
                    else
                        _vars[name] = 0;
                    i++; continue;
                }

                // assignment (simple)
                var assignIdx = line.IndexOf('=');
                // Avoid misclassifying 'for ... = ... to ...' as a simple assignment.
                if (assignIdx > 0 && !l.StartsWith("poke") && !l.StartsWith("peek") && !l.StartsWith("for "))
                {
                    var left = line.Substring(0, assignIdx).Trim();
                    var right = line.Substring(assignIdx + 1).Trim();
                    _vars[left] = EvalInt(right);
                    i++; continue;
                }

                // for loop
                if (l.StartsWith("for "))
                {
                    // normalize header so separators are tokenized reliably
                    var norm = System.Text.RegularExpressions.Regex.Replace(line, @"\s*=\s*", " = ");
                    norm = System.Text.RegularExpressions.Regex.Replace(norm, @"\bto\b", " to ", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    norm = System.Text.RegularExpressions.Regex.Replace(norm, @"\bstep\b", " step ", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                    var hdrTokens = SplitTokens(norm);
                    // expected: for <var> = <start-expr tokens> to <end-expr tokens> [ step <step-expr tokens> ]
                    if (hdrTokens.Count < 6)
                        throw new FormatException("Invalid for header: expected 'for <var> = <start> to <end> [step <step>]'");

                    // find indices of '=' and 'to' and optional 'step'
                    int eqIndex = hdrTokens.FindIndex(t => t == "=");
                    int toIndex = hdrTokens.FindIndex(t => string.Equals(t, "to", StringComparison.OrdinalIgnoreCase));
                    if (eqIndex < 1 || toIndex < 0 || toIndex <= eqIndex)
                        throw new FormatException("Invalid for header: missing or misplaced '='/'to'");

                    string varName = hdrTokens[1];

                    // build startExpr from tokens between eqIndex+1 .. toIndex-1
                    string startExpr = JoinTokens(hdrTokens, eqIndex + 1, toIndex - (eqIndex + 1));

                    // detect optional step token
                    int stepIndex = hdrTokens.FindIndex(t => string.Equals(t, "step", StringComparison.OrdinalIgnoreCase));
                    string endExpr;
                    string stepExpr = "1";
                    if (stepIndex >= 0)
                    {
                        if (stepIndex <= toIndex) throw new FormatException("Invalid for header: misplaced 'step'");
                        endExpr = JoinTokens(hdrTokens, toIndex + 1, stepIndex - (toIndex + 1));
                        stepExpr = JoinTokens(hdrTokens, stepIndex + 1, hdrTokens.Count - (stepIndex + 1));
                    }
                    else
                    {
                        endExpr = JoinTokens(hdrTokens, toIndex + 1, hdrTokens.Count - (toIndex + 1));
                    }

                    if (string.IsNullOrWhiteSpace(varName)) throw new FormatException("Invalid for header: missing variable name");
                    if (string.IsNullOrWhiteSpace(startExpr)) throw new FormatException("Invalid for header: missing start expression");
                    if (string.IsNullOrWhiteSpace(endExpr)) throw new FormatException("Invalid for header: missing end expression");

                    // evaluate numeric expressions
                    var startVal = EvalInt(startExpr);
                    var endVal = EvalInt(endExpr);
                    var stepVal = EvalInt(stepExpr);
                    if (stepVal == 0) throw new DivideByZeroException("for step must not be zero");

                    // set loop variable
                    _vars[varName] = startVal;

                    // find matching end for (support nesting)
                    int endFor = FindMatchingEndFor(lines, i, endExclusive);
                    if (endFor < 0) throw new InvalidOperationException("Missing 'end for'");

                    // loop continuation predicate
                    Func<int, int, int, bool> continuePred = (current, target, step) =>
                        step > 0 ? current <= target : current >= target;

                    while (continuePred(_vars[varName], endVal, stepVal))
                    {
                        ExecuteBlock(lines, i + 1, endFor);
                        _vars[varName] = _vars[varName] + stepVal;
                    }

                    i = endFor + 1;
                    continue;
                }

                // nested if inside for/block
                if (l.StartsWith("if "))
                {
                    int startIf = i;
                    int endIf = FindMatchingEndIf(lines, i, endExclusive);
                    if (endIf < 0) throw new InvalidOperationException("Missing 'end if'");
                    int elseIndex = FindElseIndex(lines, startIf + 1, endIf);

                    var condText = line.Substring(3).Trim();
                    bool cond = EvalCond(condText);
                    if (cond)
                    {
                        int execEnd = elseIndex >= 0 ? elseIndex : endIf;
                        ExecuteBlock(lines, startIf + 1, execEnd);
                    }
                    else if (elseIndex >= 0)
                    {
                        ExecuteBlock(lines, elseIndex + 1, endIf);
                    }
                    i = endIf + 1;
                    continue;
                }

                // while inside block
                if (l.StartsWith("while "))
                {
                    int startWhile = i;
                    int endWhile = FindMatchingEndWhile(lines, i, endExclusive);
                    if (endWhile < 0) throw new InvalidOperationException("Missing 'end while'");
                    var condText = line.Substring(6).Trim();
                    while (EvalCond(condText))
                        ExecuteBlock(lines, startWhile + 1, endWhile);
                    i = endWhile + 1;
                    continue;
                }

                // simple command
                ExecuteSimpleLine(line);
                i++;
            }
        }

        /// <summary>
        /// Execute a single simple command line: <c>pen</c>, <c>moveto</c>, <c>circle</c>, <c>rect</c>.
        /// </summary>
        /// <param name="line">Trimmed, single-line command.</param>
        /// <exception cref="FormatException">Thrown when a command has wrong argument count or arguments are invalid.</exception>
        void ExecuteSimpleLine(string line)
        {
            var parts = SplitTokens(line.Replace(",", " , "));
            if (parts.Count == 0) return;
            var cmd = parts[0].ToLowerInvariant();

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

            throw new InvalidOperationException($"Unknown statement: {line}");
        }

        /// <summary>
        /// Find the matching <c>end for</c> line for a <c>for</c> starting at <paramref name="startIndex"/>.
        /// </summary>
        int FindMatchingEndFor(string[] lines, int startIndex, int limitExclusive)
        {
            int depth = 0;
            for (int k = startIndex; k < limitExclusive; ++k)
            {
                var t = lines[k].Trim().ToLowerInvariant();
                if (t.StartsWith("for ")) depth++;
                else if (t == "end for" || t == "endfor")
                {
                    depth--;
                    if (depth == 0) return k;
                }
            }
            return -1;
        }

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
        /// Leading sign on numbers is preserved.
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
                    // Treat leading '+' or '-' as part of a number when it precedes digits and we are at start of a token.
                    if ((c == '+' || c == '-') && (i + 1 < line.Length) && char.IsDigit(line[i + 1]) && sb.Length == 0)
                    {
                        // Append sign to current token buffer instead of emitting operator token.
                        sb.Append(c);
                        continue;
                    }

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
        /// <exception cref="FormatException">Thrown for malformed expressions.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when an identifier is undefined.</exception>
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
        /// Evaluate a boolean condition expression (used by if/while).
        /// </summary>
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

        static bool IsIdentifier(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            return char.IsLetter(s[0]) || s[0] == '_';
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
