using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BOOSE;
using System.Diagnostics;

namespace BooseApp
{   
    /// <summary>
    /// Interpreter extended with simple method definitions and calls.
    /// Supports method declaration form:
    ///   method int Name int p1, int p2
    ///     Name = &lt;expression&gt;
    ///   end method
    /// and invocation:
    ///   call Name arg1 arg2
    /// 
    /// The call evaluates the method body in a local scope and stores the result
    /// in a global variable named after the method so subsequent "write Name" or
    /// other expressions can reference it.
    /// 
    /// Implementation reuses most of the AppFor language features (loops, expressions, commands).
    /// </summary>
    public class AppMethods : IInterpreter
    {
        readonly ICanvas _canvas;
        readonly Dictionary<string, int> _vars = new(StringComparer.OrdinalIgnoreCase);

        record MethodDef(string[] ParamNames, string[] BodyLines);

        readonly Dictionary<string, MethodDef> _methods = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of <see cref="AppMethods"/>.
        /// </summary>
        /// <param name="canvas">Canvas used to draw output and text; must not be null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> is null.</exception>
        public AppMethods(ICanvas canvas)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        }

        /// <summary>
        /// Execute a multi-line program containing method definitions, calls and simple statements.
        /// </summary>
        /// <param name="program">Program text. Null is ignored. Lines are split on LF.</param>
        public void Run(string program)
        {
            if (program == null) return;
            var lines = program.Replace("\r\n", "\n").Split('\n');
            ExecuteBlock(lines, 0, lines.Length);
        }

        /// <summary>
        /// Execute a block (range) of program lines. Supports nested blocks for for/if/while.
        /// </summary>
        /// <param name="lines">Array of program lines.</param>
        /// <param name="startInclusive">Start index (inclusive).</param>
        /// <param name="endExclusive">End index (exclusive).</param>
        /// <exception cref="FormatException">Thrown for malformed statements or headers.</exception>
        /// <exception cref="InvalidOperationException">Thrown when block terminators are missing.</exception>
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

                // method definition (store and skip body)
                if (l.StartsWith("method "))
                {
                    // parse header: method [int] <name> [ int <param> , int <param> ... ]
                    var norm = Regex.Replace(line, @"\s*,\s*", " , ");
                    var hdrTokens = SplitTokens(norm);
                    // expecting at least: method [int] name
                    if (hdrTokens.Count < 2) throw new FormatException("Invalid method header");

                    string name;
                    int idx;
                    // support both "method int Name ..." and "method Name ..."
                    if (hdrTokens.Count >= 3 && string.Equals(hdrTokens[1], "int", StringComparison.OrdinalIgnoreCase))
                    {
                        name = hdrTokens[2];
                        idx = 3;
                    }
                    else
                    {
                        name = hdrTokens[1];
                        idx = 2;
                    }

                    if (string.IsNullOrWhiteSpace(name)) throw new FormatException("Invalid method name");

                    var paramNames = new List<string>();
                    while (idx + 1 < hdrTokens.Count)
                    {
                        if (hdrTokens[idx] == ",") { idx++; continue; }
                        // expect "int" then param name
                        if (string.Equals(hdrTokens[idx], "int", StringComparison.OrdinalIgnoreCase))
                        {
                            paramNames.Add(hdrTokens[idx + 1]);
                            idx += 2;
                        }
                        else
                        {
                            // unexpected token; stop parsing params
                            break;
                        }
                    }

                    // collect body until matching end method
                    int k = i + 1;
                    var body = new List<string>();
                    bool found = false;
                    for (; k < endExclusive; ++k)
                    {
                        var t = lines[k].Trim();
                        var tl = t.ToLowerInvariant();
                        if (tl == "end method" || tl == "endmethod")
                        {
                            found = true;
                            break;
                        }
                        body.Add(lines[k]);
                    }
                    if (!found) throw new InvalidOperationException("Missing 'end method'");

                    _methods[name] = new MethodDef(paramNames.ToArray(), body.ToArray());
                    // ensure a global variable exists for the method name so "write <method>" works even before a call
                    if (!_vars.ContainsKey(name)) _vars[name] = 0;
                    Debug.WriteLine($"Registered method '{name}' with {paramNames.Count} params");
                    i = k + 1;
                    continue;
                }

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

                // assignment (simple) - avoid misclassifying method header as assignment
                var assignIdx = line.IndexOf('=');
                if (assignIdx > 0 && !l.StartsWith("poke") && !l.StartsWith("peek") && !l.StartsWith("for ") && !l.StartsWith("method "))
                {
                    var left = line.Substring(0, assignIdx).Trim();
                    var right = line.Substring(assignIdx + 1).Trim();
                    _vars[left] = EvalInt(right);
                    i++; continue;
                }

                // for loop (reused logic)
                if (l.StartsWith("for "))
                {
                    var norm = Regex.Replace(line, @"\s*=\s*", " = ");
                    norm = Regex.Replace(norm, @"\bto\b", " to ", RegexOptions.IgnoreCase);
                    norm = Regex.Replace(norm, @"\bstep\b", " step ", RegexOptions.IgnoreCase);

                    var hdrTokens = SplitTokens(norm);
                    if (hdrTokens.Count < 6)
                        throw new FormatException("Invalid for header: expected 'for <var> = <start> to <end> [step <step>]'");

                    int eqIndex = hdrTokens.FindIndex(t => t == "=");
                    int toIndex = hdrTokens.FindIndex(t => string.Equals(t, "to", StringComparison.OrdinalIgnoreCase));
                    if (eqIndex < 1 || toIndex < 0 || toIndex <= eqIndex)
                        throw new FormatException("Invalid for header: missing or misplaced '='/'to'");

                    string varName = hdrTokens[1];
                    string startExpr = JoinTokens(hdrTokens, eqIndex + 1, toIndex - (eqIndex + 1));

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

                    var startVal = EvalInt(startExpr);
                    var endVal = EvalInt(endExpr);
                    var stepVal = EvalInt(stepExpr);
                    if (stepVal == 0) throw new DivideByZeroException("for step must not be zero");

                    _vars[varName] = startVal;

                    int endFor = FindMatchingEndFor(lines, i, endExclusive);
                    if (endFor < 0) throw new InvalidOperationException("Missing 'end for'");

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

                // call <method> args...
                if (l.StartsWith("call "))
                {
                    // split off method name and remaining
                    var firstSpace = line.IndexOf(' ');
                    var rest = line.Substring(firstSpace + 1).Trim();
                    var parts = SplitTokens(rest.Replace(",", " , "));
                    if (parts.Count == 0) throw new FormatException("Invalid call syntax");
                    var methodName = parts[0];
                    // build arg expressions:
                    var argExprs = new List<string>();
                    if (parts.Count > 1)
                    {
                        // if there are commas, use ParseCommaSeparated, otherwise treat each remaining token as a separate arg
                        var tail = JoinTokens(parts, 1, parts.Count - 1);
                        if (tail.Contains(","))
                            argExprs.AddRange(ParseCommaSeparated(tail));
                        else
                            argExprs.AddRange(parts.Skip(1).Select(p => p));
                    }

                    var args = argExprs.Select(a => EvalInt(a)).ToArray();
                    InvokeMethod(methodName, args);
                    i++; continue;
                }

                // nested if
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

                // simple command (pen,moveto,circle,rect,write)
                ExecuteSimpleLine(line);
                i++;
            }
        }

        /// <summary>
        /// Execute a simple command line: pen, moveto, circle, rect, write.
        /// </summary>
        /// <param name="line">Trimmed single line to execute.</param>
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

            // write now draws on the canvas (was Debug.WriteLine previously)
            if (cmd == "write")
            {
                var expr = JoinTokens(parts, 1, parts.Count - 1);
                var v = EvalInt(expr);
                _canvas.WriteText(v.ToString());
                return;
            }

            throw new InvalidOperationException($"Unknown statement: {line}");
        }

        /// <summary>
        /// Invoke a previously defined method by name with evaluated integer arguments.
        /// </summary>
        /// <param name="name">Method name from the call site.</param>
        /// <param name="args">Already-evaluated integer arguments.</param>
        /// <exception cref="KeyNotFoundException">Thrown when the method name does not exist and no close suggestion is found.</exception>
        /// <exception cref="ArgumentException">Thrown when argument count does not match the method's parameter list.</exception>
        void InvokeMethod(string name, int[] args)
        {
            var requestedName = name; // keep original requested name (user input)
            // try exact name first
            if (!_methods.TryGetValue(name, out var def))
            {
                var suggestion = SuggestClosestMethod(name, _methods.Keys);
                if (!string.IsNullOrEmpty(suggestion))
                {
                    // auto-correct to the suggested method and continue execution.
                    Debug.WriteLine($"Warning: method '{name}' not found. Using '{suggestion}' instead.");
                    def = _methods[suggestion];
                    name = suggestion; // use canonical name for result variable
                }
                else
                {
                    var available = _methods.Count > 0 ? string.Join(", ", _methods.Keys) : "";
                    throw new KeyNotFoundException($"Undefined method '{name}'{(string.IsNullOrEmpty(available) ? "" : $". Available: {available}")}");
                }
            }

            if (def.ParamNames.Length != args.Length)
                throw new ArgumentException($"Method '{name}' expects {def.ParamNames.Length} arguments but got {args.Length}");

            // save globals
            var saved = new Dictionary<string, int>(_vars, StringComparer.OrdinalIgnoreCase);

            try
            {
                // set parameters as local variables
                for (int i = 0; i < def.ParamNames.Length; ++i)
                    _vars[def.ParamNames[i]] = args[i];

                // ensure method result variable exists
                _vars[name] = 0;

                // execute body
                ExecuteBlock(def.BodyLines, 0, def.BodyLines.Length);

                // read result
                var result = _vars.TryGetValue(name, out var r) ? r : 0;

                // restore globals, keep method result in global scope (so "write name" works)
                _vars.Clear();
                foreach (var kv in saved) _vars[kv.Key] = kv.Value;
                _vars[name] = result;

                // also store under the originally requested name so subsequent "write <misspelled>" works
                if (!string.Equals(requestedName, name, StringComparison.OrdinalIgnoreCase))
                    _vars[requestedName] = result;
            }
            catch
            {
                // on exception, restore saved state before rethrowing
                _vars.Clear();
                foreach (var kv in saved) _vars[kv.Key] = kv.Value;
                throw;
            }
        }

        /// <summary>
        /// Suggest the closest method name from candidates using Levenshtein distance.
        /// </summary>
        /// <param name="name">Requested method name.</param>
        /// <param name="candidates">Collection of available method names.</param>
        /// <returns>Closest candidate when distance <= 2, otherwise null.</returns>
        string SuggestClosestMethod(string name, IEnumerable<string> candidates)
        {
            if (candidates == null) return null;
            string best = null;
            int bestDist = int.MaxValue;
            foreach (var c in candidates)
            {
                var d = LevenshteinDistance(name, c, ignoreCase: true);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = c;
                }
            }
            // only suggest if reasonably close
            return bestDist <= 2 ? best : null;
        }

        /// <summary>
        /// Compute Levenshtein distance between two strings.
        /// </summary>
        /// <param name="a">First string.</param>
        /// <param name="b">Second string.</param>
        /// <param name="ignoreCase">True to compare case-insensitively.</param>
        /// <returns>Distance (0 means equal).</returns>
        static int LevenshteinDistance(string a, string b, bool ignoreCase = false)
        {
            if (a == null) a = "";
            if (b == null) b = "";
            if (ignoreCase)
            {
                a = a.ToLowerInvariant();
                b = b.ToLowerInvariant();
            }

            var n = a.Length;
            var m = b.Length;
            if (n == 0) return m;
            if (m == 0) return n;

            var dp = new int[n + 1, m + 1];
            for (int i = 0; i <= n; i++) dp[i, 0] = i;
            for (int j = 0; j <= m; j++) dp[0, j] = j;

            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    var cost = (a[i - 1] == b[j - 1]) ? 0 : 1;
                    dp[i, j] = Math.Min(Math.Min(dp[i - 1, j] + 1, dp[i, j - 1] + 1), dp[i - 1, j - 1] + cost);
                }
            }

            return dp[n, m];
        }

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
                    if ((c == '+' || c == '-') && (i + 1 < line.Length) && char.IsDigit(line[i + 1]) && sb.Length == 0)
                    {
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
