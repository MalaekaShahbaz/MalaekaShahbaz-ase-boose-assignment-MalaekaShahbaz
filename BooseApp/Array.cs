using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BOOSE;

namespace BooseApp
{
    /// <summary>
    /// Minimal interpreter that supports:
    ///  - int and real variable declarations
    ///  - array declarations: "array int name size" / "array real name size"
    ///  - poke: "poke arr index = expr"  (assign into array)
    ///  - peek: "peek var = arr index"   (read from array into variable)
    ///  - pen, moveto, circle, write
    /// This class is intentionally small and deterministic for UI use.
    /// </summary>
    public class Array : IInterpreter
    {
        readonly ICanvas _canvas;

        readonly Dictionary<string, int> _intVars = new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, double> _realVars = new(StringComparer.OrdinalIgnoreCase);

        readonly Dictionary<string, int[]> _intArrays = new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, double[]> _realArrays = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of the <see cref="Array"/> interpreter.
        /// </summary>
        /// <param name="canvas">Canvas to draw on; must not be <c>null</c>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="canvas"/> is <c>null</c>.</exception>
        public Array(ICanvas canvas)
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
            // preserve quoted strings as single tokens
            var parts = SplitTokens(line);
            if (parts.Count == 0) return;

            var head = parts[0].ToLowerInvariant();

            // int / real declarations
            if (head == "int" || head == "real")
            {
                if (parts.Count < 2) throw new FormatException("Missing variable name");
                var name = parts[1];
                if (parts.Count >= 4 && parts[2] == "=")
                {
                    var expr = JoinTokens(parts, 3, parts.Count - 3);
                    if (head == "int")
                        _intVars[name] = EvalInt(expr);
                    else
                        _realVars[name] = EvalDouble(expr);
                }
                else
                {
                    if (head == "int") _intVars[name] = 0;
                    else _realVars[name] = 0.0;
                }
                return;
            }

            // array declaration: array int name size
            if (head == "array")
            {
                if (parts.Count < 4) throw new FormatException("array declaration requires: array <int|real> <name> <size>");
                var subtype = parts[1].ToLowerInvariant();
                var name = parts[2];
                var sizeExpr = JoinTokens(parts, 3, parts.Count - 3);
                var size = EvalInt(sizeExpr);
                if (size < 0) throw new ArgumentOutOfRangeException(nameof(size), "Array size must be non-negative");
                if (subtype == "int")
                {
                    _intArrays[name] = new int[size];
                }
                else if (subtype == "real")
                {
                    _realArrays[name] = new double[size];
                }
                else throw new FormatException("array subtype must be int or real");
                return;
            }

            // poke: poke arr index = expr
            if (head == "poke")
            {
                if (parts.Count < 5) throw new FormatException("poke requires: poke <array> <index> = <expr>");
                var rawArrName = parts[1];
                int eqIndex = parts.IndexOf("=");
                if (eqIndex < 0 || eqIndex < 3) throw new FormatException("poke syntax error");
                var indexExpr = JoinTokens(parts, 2, eqIndex - 2);
                var valueExpr = JoinTokens(parts, eqIndex + 1, parts.Count - (eqIndex + 1));
                var idx = EvalInt(indexExpr);

                var arrName = ResolveArrayName(rawArrName);
                if (arrName == null) throw new KeyNotFoundException($"Array '{rawArrName}' not found");

                if (_intArrays.TryGetValue(arrName, out var iarr))
                {
                    iarr[CheckIndex(idx, iarr.Length)] = EvalInt(valueExpr);
                }
                else if (_realArrays.TryGetValue(arrName, out var rarr))
                {
                    rarr[CheckIndex(idx, rarr.Length)] = EvalDouble(valueExpr);
                }
                else throw new KeyNotFoundException($"Array '{rawArrName}' not found");
                return;
            }

            // peek: peek var = arr index
            if (head == "peek")
            {
                if (parts.Count < 5) throw new FormatException("peek requires: peek <var> = <array> <index>");
                var targetVar = parts[1];
                if (parts[2] != "=") throw new FormatException("peek syntax error");
                var rawArrName = parts[3];
                var indexExpr = JoinTokens(parts, 4, parts.Count - 4);
                var idx = EvalInt(indexExpr);

                var arrName = ResolveArrayName(rawArrName);
                if (arrName == null) throw new KeyNotFoundException($"Array '{rawArrName}' not found");

                if (_intArrays.TryGetValue(arrName, out var iarr))
                {
                    var val = iarr[CheckIndex(idx, iarr.Length)];
                    if (_intVars.ContainsKey(targetVar) || (!_realVars.ContainsKey(targetVar) && !_intVars.ContainsKey(targetVar)))
                    {
                        _intVars[targetVar] = val;
                    }
                    else
                    {
                        _realVars[targetVar] = val;
                    }
                }
                else if (_realArrays.TryGetValue(arrName, out var rarr))
                {
                    var val = rarr[CheckIndex(idx, rarr.Length)];
                    if (_realVars.ContainsKey(targetVar) || (!_realVars.ContainsKey(targetVar) && !_intVars.ContainsKey(targetVar)))
                    {
                        _realVars[targetVar] = val;
                    }
                    else
                    {
                        _intVars[targetVar] = (int)Math.Round(val);
                    }
                }
                else throw new KeyNotFoundException($"Array '{rawArrName}' not found");
                return;
            }

            // assignment: name = expr
            if (parts.Count >= 3 && parts[1] == "=")
            {
                var name = parts[0];
                var expr = JoinTokens(parts, 2, parts.Count - 2);
                // assign to int if declared as int, else real if declared as real, else int by default
                if (_intVars.ContainsKey(name))
                {
                    _intVars[name] = EvalInt(expr);
                }
                else if (_realVars.ContainsKey(name))
                {
                    _realVars[name] = EvalDouble(expr);
                }
                else
                {
                    // default to int
                    _intVars[name] = EvalInt(expr);
                }
                return;
            }

            // commands: pen, moveto, circle, write
            if (head == "pen")
            {
                var args = ParseCommaSeparated(JoinTokens(parts, 1, parts.Count - 1));
                if (args.Count != 3) throw new FormatException("pen requires 3 arguments");
                var r = ClampToByte(EvalInt(args[0]));
                var g = ClampToByte(EvalInt(args[1]));
                var b = ClampToByte(EvalInt(args[2]));
                _canvas.SetColour(r, g, b);
                return;
            }

            if (head == "moveto")
            {
                var args = ParseCommaSeparated(JoinTokens(parts, 1, parts.Count - 1));
                if (args.Count != 2) throw new FormatException("moveto requires 2 arguments");
                var x = EvalInt(args[0]);
                var y = EvalInt(args[1]);
                _canvas.MoveTo(x, y);
                return;
            }

            if (head == "circle")
            {
                var expr = JoinTokens(parts, 1, parts.Count - 1);
                var radius = EvalInt(expr);
                _canvas.Circle(radius, false);
                return;
            }

            if (head == "write")
            {
                var expr = JoinTokens(parts, 1, parts.Count - 1);
                var obj = EvalObject(expr);
                var s = obj?.ToString() ?? "";
                _canvas.WriteText(s);
                return;
            }

            throw new InvalidOperationException($"Unknown command or statement: {line}");
        }

        static int CheckIndex(int idx, int len)
        {
            if (idx < 0 || idx >= len) throw new IndexOutOfRangeException($"Array index {idx} out of range (0..{len-1})");
            return idx;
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
                if (c == '"')
                {
                    // read quoted string
                    i++;
                    var q = new StringBuilder();
                    while (i < line.Length && line[i] != '"')
                    {
                        q.Append(line[i++]);
                    }
                    res.Add("\"" + q.ToString() + "\"");
                    continue;
                }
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

        // Evaluate expression to int (rounds doubles)
        int EvalInt(string expr)
        {
            var d = EvalDouble(expr);
            return (int)Math.Round(d);
        }

        // Evaluate numeric expression to double (supports identifiers from int/real vars)
        double EvalDouble(string expr)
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
                    if (_realVars.TryGetValue(t, out var rv))
                        output.Add(rv.ToString(CultureInfo.InvariantCulture));
                    else if (_intVars.TryGetValue(t, out var iv))
                        output.Add(iv.ToString(CultureInfo.InvariantCulture));
                    else
                        throw new KeyNotFoundException($"Undefined variable '{t}' in expression");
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

        // Evaluate expression that may include quoted strings and + for concatenation.
        object EvalObject(string expr)
        {
            // very small evaluator: split by + at top level, evaluate each term as either string literal or numeric
            var tokens = SplitTokens(expr);
            var parts = new List<string>();
            var sb = new StringBuilder();
            int depth = 0;
            foreach (var t in tokens)
            {
                if (t == "(") { depth++; sb.Append(t); }
                else if (t == ")") { depth--; sb.Append(t); }
                else if (t == "+" && depth == 0)
                {
                    parts.Add(sb.ToString().Trim());
                    sb.Clear();
                }
                else
                {
                    if (sb.Length > 0) sb.Append(' ');
                    sb.Append(t);
                }
            }
            if (sb.Length > 0) parts.Add(sb.ToString().Trim());

            var outSb = new StringBuilder();
            foreach (var p in parts)
            {
                var s = p.Trim();
                if (s.StartsWith("\"") && s.EndsWith("\""))
                {
                    outSb.Append(s.Substring(1, s.Length - 2));
                }
                else
                {
                    // numeric expression
                    var d = EvalDouble(s);
                    outSb.Append(d.ToString(CultureInfo.InvariantCulture));
                }
            }
            return outSb.ToString();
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

        static double ApplyOp(double a, double b, string op) => op switch
        {
            "+" => a + b,
            "-" => a - b,
            "*" => a * b,
            "/" => b == 0.0 ? throw new DivideByZeroException() : a / b,
            _ => throw new InvalidOperationException($"Unsupported operator {op}")
        };

        static int ClampToByte(int v)
        {
            if (v < 0) return 0;
            if (v > 255) return 255;
            return v;
        }

        string ResolveArrayName(string name, bool preferReal = false)
        {
            if (_intArrays.ContainsKey(name) || _realArrays.ContainsKey(name))
                return name;

            var s1 = name + "s";
            if (_intArrays.ContainsKey(s1) || _realArrays.ContainsKey(s1))
                return s1;

            // try singular (strip trailing s)
            if (name.EndsWith("s", StringComparison.OrdinalIgnoreCase))
            {
                var singular = name.Substring(0, name.Length - 1);
                if (_intArrays.ContainsKey(singular) || _realArrays.ContainsKey(singular))
                    return singular;
            }

            // no resolution
            return null;
        }
    }
}
