using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BOOSE;

namespace BooseApp
{
    /// <summary>
    /// Interpreter that supports simple integer variables and structured if/else/end if blocks.
    /// </summary>
    /// <remarks>
    /// Recognises:
    ///   - int declarations / assignments (e.g. "int control = 50", "control = 10")
    ///   - comparisons in if conditions: ==, !=, <=, >=, &lt;, &gt;
    ///   - nested if/else blocks using:
    ///         if &lt;cond&gt;
    ///           ...
    ///         else
    ///           ...
    ///         end if
    ///   - drawing commands inside blocks: pen, moveto, circle, rect
    /// Implements <see cref="IInterpreter"/>.
    /// </remarks>
    public class Applfs : IInterpreter
    {
        readonly ICanvas _canvas;
        readonly Dictionary<string, int> _vars = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of <see cref="Applfs"/>.
        /// </summary>
        /// <param name="canvas">Canvas used for drawing; must not be <c>null</c>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> is <c>null</c>.</exception>
        public Applfs(ICanvas canvas)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        }

        /// <summary>
        /// Execute the supplied program text.
        /// </summary>
        /// <param name="program">
        /// Program text. Lines are normalized to LF and split. Comments start with <c>//</c> or <c>*</c>.
        /// </param>
        /// <remarks>
        /// The method maintains an execution stack to support nested if/else branches; only statements
        /// inside an active branch are executed. Recognised commands inside active branches:
        /// <c>int</c> declarations, assignments, and drawing commands.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Thrown when block terminators are mismatched.</exception>
        public void Run(string program)
        {
            if (program == null) return;
            var lines = program.Replace("\r\n", "\n").Split('\n');

            // execution stack: each level says whether this block is currently executing
            var execStack = new Stack<BlockContext>();
            execStack.Push(new BlockContext { ParentAllows = true, Active = true, BranchTaken = false });

            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (string.IsNullOrEmpty(line)) continue;
                if (line.StartsWith("//") || line.StartsWith("*")) continue;

                var lcase = line.ToLowerInvariant();
                if (lcase.StartsWith("if "))
                {
                    // parse condition after "if "
                    var condText = line.Substring(3).Trim();
                    bool parentAllows = execStack.Peek().Active;
                    bool condResult = false;
                    if (parentAllows)
                        condResult = EvalCond(condText);
                    execStack.Push(new BlockContext { ParentAllows = parentAllows, Active = condResult, BranchTaken = condResult });
                    continue;
                }

                if (lcase == "else")
                {
                    var ctx = execStack.Pop();
                    bool parentAllows = ctx.ParentAllows;
                    bool newActive = false;
                    if (parentAllows && !ctx.BranchTaken)
                    {
                        newActive = true;
                        ctx.BranchTaken = true;
                    }
                    // push updated context representing the else branch
                    execStack.Push(new BlockContext { ParentAllows = parentAllows, Active = newActive, BranchTaken = ctx.BranchTaken });
                    continue;
                }

                if (lcase == "end if" || lcase == "endif")
                {
                    if (execStack.Count > 1)
                        execStack.Pop();
                    else
                        throw new InvalidOperationException("Mismatched end if");
                    continue;
                }

                // If current execution context isn't active, skip line
                if (!execStack.Peek().Active)
                    continue;

                // when active, allow declarations, assignments and commands
                if (lcase.StartsWith("int "))
                {
                    // int declaration: "int name" or "int name = expr"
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
                    continue;
                }

                // assignment
                var assignIdx = line.IndexOf('=');
                if (assignIdx > 0 && !line.StartsWith("poke") && !line.StartsWith("peek"))
                {
                    var left = line.Substring(0, assignIdx).Trim();
                    var right = line.Substring(assignIdx + 1).Trim();
                    // treat as int assignment
                    _vars[left] = EvalInt(right);
                    continue;
                }

                // Commands: pen, moveto, circle, rect
                var parts = SplitTokens(line.Replace(",", " , "));
                var cmd = parts.Count > 0 ? parts[0].ToLowerInvariant() : "";
                if (cmd == "pen")
                {
                    var argText = JoinTokens(parts, 1, parts.Count - 1);
                    var args = ParseCommaSeparated(argText);
                    if (args.Count != 3) throw new FormatException("pen requires 3 arguments");
                    var r = EvalInt(args[0]);
                    var g = EvalInt(args[1]);
                    var b = EvalInt(args[2]);
                    _canvas.SetColour(r, g, b);
                    continue;
                }
                if (cmd == "moveto")
                {
                    var argText = JoinTokens(parts, 1, parts.Count - 1);
                    var args = ParseCommaSeparated(argText);
                    if (args.Count != 2) throw new FormatException("moveto requires 2 arguments");
                    var x = EvalInt(args[0]);
                    var y = EvalInt(args[1]);
                    _canvas.MoveTo(x, y);
                    continue;
                }
                if (cmd == "circle")
                {
                    var expr = JoinTokens(parts, 1, parts.Count - 1);
                    var r = EvalInt(expr);
                    _canvas.Circle(r, false);
                    continue;
                }
                if (cmd == "rect")
                {
                    var argText = JoinTokens(parts, 1, parts.Count - 1);
                    var args = ParseCommaSeparated(argText);
                    if (args.Count != 2) throw new FormatException("rect requires 2 arguments");
                    var w = EvalInt(args[0]);
                    var h = EvalInt(args[1]);
                    _canvas.Rect(w, h, false);
                    continue;
                }

                // unknown
                throw new InvalidOperationException($"Unknown statement: {line}");
            }

            if (execStack.Count != 1)
                throw new InvalidOperationException("Mismatched if blocks");
        }

        // ----- helpers -----
        /// <summary>
        /// Context information for a nested if/else block.
        /// </summary>
        record BlockContext
        {
            /// <summary>Whether parent block allows execution of branches at this level.</summary>
            public bool ParentAllows;
            /// <summary>Whether the current branch is active (lines executed).</summary>
            public bool Active;
            /// <summary>Whether any branch in this if/else chain has already been taken.</summary>
            public bool BranchTaken;
        }

        /// <summary>
        /// Parse a comma-separated tokenized expression into a list of argument strings.
        /// </summary>
        /// <param name="tokenized">Tokenized input where commas are preserved as tokens.</param>
        /// <returns>List of argument expressions (trimmed).</returns>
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
        /// Evaluate a conditional expression used by <c>if</c> statements.
        /// </summary>
        /// <param name="cond">Condition expression string.</param>
        /// <returns>True when the condition evaluates to non-zero (or comparison is true).</returns>
        bool EvalCond(string cond)
        {
            // recognise operators in order of length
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
            // if no comparison found, treat as numeric truthy (non-zero)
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
