using System.Text;
using System.Text.RegularExpressions;

namespace EternalWars.Core.Tests;

/// <summary>
/// The C# sources under <c>src/</c> for the guard's source scans (ADR-546), read once a test run and shared by every scan that asks. Each
/// file gives its text, its code with comments and the text of string literals blanked (so a scan of code never matches a comment or a
/// message), its string literals, and its members (methods, constructors, local functions) with where their bodies run.
/// </summary>
internal static class SourceTree
{
    private static readonly Lazy<string> RootFolder = new(FindRoot);
    private static readonly Lazy<IReadOnlyList<SourceFile>> Files = new(Load);

    /// <summary>The repository's root, the folder holding <c>EternalWars.sln</c>.</summary>
    public static string Root => RootFolder.Value;

    /// <summary>The sources under the given folders of <c>src/</c> (<c>"Godot"</c>, <c>"Apps"</c>, <c>"Godot/EternalWars.Godot.UI"</c>).</summary>
    public static IEnumerable<SourceFile> Under(params string[] folders) =>
        Files.Value.Where(f => folders.Any(folder => f.Path.StartsWith(folder + "/", StringComparison.Ordinal)));

    /// <summary>The text from the opening bracket at <paramref name="open"/> to its matching close, both included (in code, comments and literals blanked).</summary>
    public static string Balanced(string code, int open, char opening, char closing) => code[open..(BalancedEnd(code, open, opening, closing) + 1)];

    /// <summary>Where the bracket opened at <paramref name="open"/> closes (the text's last character if it never does).</summary>
    public static int BalancedEnd(string code, int open, char opening, char closing)
    {
        var depth = 0;
        for (var i = open; i < code.Length; i++)
        {
            depth += code[i] == opening ? 1 : code[i] == closing ? -1 : 0;
            if (depth == 0)
            {
                return i;
            }
        }

        return code.Length - 1;
    }

    private static List<SourceFile> Load()
    {
        var src = Path.Combine(Root, "src");
        return
        [
            .. Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories)
                .Where(f => !Regex.IsMatch(f.Replace('\\', '/'), "/(obj|bin|\\.godot)/"))
                .Order(StringComparer.Ordinal)
                .Select(f => new SourceFile(Path.GetRelativePath(src, f).Replace('\\', '/'), File.ReadAllText(f))),
        ];
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EternalWars.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("EternalWars.sln not found above the test output.");
    }
}

/// <summary>A string literal: where it starts, and its text with each interpolation hole as <c>{}</c> and escapes as written.</summary>
internal readonly record struct SourceLiteral(int Start, string Text);

/// <summary>A method, constructor or local function: its name, its return type (none for a constructor), and where its body starts and ends.</summary>
internal readonly record struct SourceMember(string Name, string? Type, int Start, int BodyStart, int End)
{
    public bool IsConstructor => Type is null;
}

/// <summary>One source file of <see cref="SourceTree"/>; what it gives is worked out on first use.</summary>
internal sealed class SourceFile(string path, string text)
{
    /// <summary>
    /// A method, constructor or local function's head at the start of a statement or member: modifiers, a return type (none for a constructor), the name,
    /// the parameters, a <c>base(…)</c>/<c>this(…)</c> call, constraints, then a body (<c>{</c>) or an expression (<c>=&gt;</c>). Read in code, so no
    /// literal or comment can open one.
    /// </summary>
    private static readonly Regex MemberHead = new(
        @"(?<=(?:^|[;{}\]])\s*)(?:(?:public|private|protected|internal|static|override|virtual|sealed|async|unsafe|extern|partial|abstract|readonly|new)\s+)*"
        + @"(?:(?<type>[\w.]+(?:<[^;{}()=]*?>)?(?:\[\])*\??)\s+)?(?<name>\w+)\s*(?:<[^;{}()=]*?>)?\s*\((?<parameters>[^;{}]*?)\)\s*"
        + @"(?::\s*(?:base|this)\s*\([^;{}]*?\)\s*)?(?:where\s[^;{]*?)?(?<body>\{|=>)",
        RegexOptions.Compiled | RegexOptions.Multiline);

    /// <summary>Words that open a statement, or a type's head, as a member's head would.</summary>
    private static readonly HashSet<string> NotMembers =
    [
        "if", "for", "foreach", "while", "switch", "catch", "using", "lock", "fixed", "return", "when", "nameof", "typeof", "sizeof", "default", "checked",
        "unchecked", "new", "base", "this", "else", "throw", "await", "yield", "is", "and", "or", "not", "case", "in", "out", "ref", "var", "get", "set", "init",
    ];

    private static readonly HashSet<string> TypeKinds = ["class", "struct", "record", "interface", "enum", "delegate"];

    private readonly Lazy<(string Code, List<SourceLiteral> Literals)> _lexed = new(() => Lexer.Run(text));
    private readonly Lazy<int[]> _lineStarts = new(() => [0, .. text.Select((c, i) => (c, i)).Where(x => x.c == '\n').Select(x => x.i + 1)]);
    private List<SourceMember>? _found;

    /// <summary>The path under <c>src/</c>, with forward slashes.</summary>
    public string Path { get; } = path;

    public string Text { get; } = text;

    /// <summary>The text with comments and the text inside string and character literals blanked (newlines kept), so indices match <see cref="Text"/>.</summary>
    public string Code => _lexed.Value.Code;

    public IReadOnlyList<SourceLiteral> Literals => _lexed.Value.Literals;

    public IReadOnlyList<SourceMember> Members => LazyInitializer.EnsureInitialized(ref _found, FindMembers);

    /// <summary>The 1-based line of the character at <paramref name="index"/>.</summary>
    public int LineOf(int index)
    {
        var found = Array.BinarySearch(_lineStarts.Value, index);
        return (found >= 0 ? found : ~found - 1) + 1;
    }

    /// <summary>The outermost member whose body holds <paramref name="index"/>: a local function's or lambda's text counts as its method's.</summary>
    public SourceMember? MemberAt(int index) =>
        Members.Where(m => m.BodyStart <= index && index <= m.End).OrderBy(m => m.Start).Cast<SourceMember?>().FirstOrDefault();

    /// <summary>The body of the method named <paramref name="name"/> in this file (its first declaration), or null.</summary>
    public string? BodyOf(string name) =>
        Members.Where(m => m.Name == name).Select(m => Code[m.BodyStart..(m.End + 1)]).FirstOrDefault();

    private List<SourceMember> FindMembers()
    {
        var code = Code;
        var members = new List<SourceMember>();
        foreach (Match head in MemberHead.Matches(code))
        {
            var name = head.Groups["name"].Value;
            var type = head.Groups["type"].Success ? head.Groups["type"].Value : null;
            if (NotMembers.Contains(name) || (type is not null && (NotMembers.Contains(type) || TypeKinds.Contains(type))))
            {
                continue;
            }

            var body = head.Groups["body"];
            var end = body.Value == "{" ? SourceTree.BalancedEnd(code, body.Index, '{', '}') : ExpressionEnd(code, body.Index + 2);
            members.Add(new SourceMember(name, type, head.Index, body.Index, end));
        }

        return members;
    }

    /// <summary>The <c>;</c> that ends an expression body begun at <paramref name="from"/>, outside any bracket.</summary>
    private static int ExpressionEnd(string code, int from)
    {
        var depth = 0;
        for (var i = from; i < code.Length; i++)
        {
            switch (code[i])
            {
                case '(' or '[' or '{':
                    depth++;
                    break;
                case ')' or ']' or '}':
                    depth--;
                    if (depth < 0)
                    {
                        return i - 1;
                    }

                    break;
                case ';' when depth == 0:
                    return i;
            }
        }

        return code.Length - 1;
    }

    /// <summary>
    /// A small C# lexer: comments, character literals and string literals (plain, verbatim, interpolated with their holes read as code, raw), enough to
    /// tell code from text. It does not parse; a file that does not compile may be read wrongly, and the build fails on it first.
    /// </summary>
    private sealed class Lexer
    {
        private readonly string _text;
        private readonly char[] _code;
        private readonly List<SourceLiteral> _literals = [];

        private Lexer(string text)
        {
            _text = text;
            _code = text.ToCharArray();
        }

        public static (string Code, List<SourceLiteral> Literals) Run(string text)
        {
            var lexer = new Lexer(text);
            lexer.CodeUntil(0, inHole: false);
            return (new string(lexer._code), lexer._literals);
        }

        private bool At(int i, string what) => string.CompareOrdinal(_text, i, what, 0, what.Length) == 0;

        private void Blank(int from, int to)
        {
            for (var i = from; i < to && i < _code.Length; i++)
            {
                if (_code[i] is not ('\n' or '\r'))
                {
                    _code[i] = ' ';
                }
            }
        }

        /// <summary>Reads code from <paramref name="i"/> to the end, or in a hole to the <c>}</c> that closes it (returned).</summary>
        private int CodeUntil(int i, bool inHole)
        {
            var depth = 0;
            while (i < _text.Length)
            {
                var c = _text[i];
                if (At(i, "//"))
                {
                    var end = _text.IndexOf('\n', i);
                    end = end < 0 ? _text.Length : end;
                    Blank(i, end);
                    i = end;
                }
                else if (At(i, "/*"))
                {
                    var end = _text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    end = end < 0 ? _text.Length : end + 2;
                    Blank(i, end);
                    i = end;
                }
                else if (c == '\'')
                {
                    i = CharLiteral(i);
                }
                else if (StringStarts(i))
                {
                    i = StringLiteral(i);
                }
                else
                {
                    if (inHole && c == '{')
                    {
                        depth++;
                    }
                    else if (inHole && c == '}' && depth-- == 0)
                    {
                        return i;
                    }

                    i++;
                }
            }

            return i;
        }

        private bool StringStarts(int i)
        {
            var j = i;
            while (j < _text.Length && _text[j] is '$' or '@')
            {
                j++;
            }

            return j < _text.Length && _text[j] == '"' && (j == i || i == 0 || !(char.IsLetterOrDigit(_text[i - 1]) || _text[i - 1] == '_'));
        }

        private int CharLiteral(int i)
        {
            var j = i + 1;
            if (j < _text.Length && _text[j] == '\\')
            {
                j += 2;
            }

            while (j < _text.Length && _text[j] != '\'' && _text[j] != '\n')
            {
                j++;
            }

            Blank(i + 1, j);
            return j + 1;
        }

        private int StringLiteral(int start)
        {
            var j = start;
            var interpolated = false;
            var verbatim = false;
            while (_text[j] is '$' or '@')
            {
                interpolated |= _text[j] == '$';
                verbatim |= _text[j] == '@';
                j++;
            }

            if (At(j, "\"\"\""))
            {
                return RawLiteral(start, j, interpolated);
            }

            var body = new StringBuilder();
            j++;
            while (j < _text.Length)
            {
                var c = _text[j];
                if (verbatim && At(j, "\"\""))
                {
                    body.Append('"');
                    Blank(j, j + 2);
                    j += 2;
                }
                else if (!verbatim && c == '\\' && j + 1 < _text.Length)
                {
                    body.Append(_text, j, 2);
                    Blank(j, j + 2);
                    j += 2;
                }
                else if (c == '"' || (!verbatim && c == '\n'))
                {
                    break;
                }
                else if (interpolated && At(j, "{{"))
                {
                    body.Append('{');
                    Blank(j, j + 2);
                    j += 2;
                }
                else if (interpolated && c == '{')
                {
                    body.Append("{}");
                    j = CodeUntil(j + 1, inHole: true) + 1;
                }
                else
                {
                    body.Append(c);
                    Blank(j, j + 1);
                    j++;
                }
            }

            _literals.Add(new SourceLiteral(start, body.ToString()));
            return j + 1;
        }

        /// <summary>A raw literal (<c>"""…"""</c>): its holes are not read as code, and show as <c>{}</c> when it is interpolated.</summary>
        private int RawLiteral(int start, int quotes, bool interpolated)
        {
            var open = quotes;
            while (open < _text.Length && _text[open] == '"')
            {
                open++;
            }

            var fence = new string('"', open - quotes);
            var close = _text.IndexOf(fence, open, StringComparison.Ordinal);
            close = close < 0 ? _text.Length : close;
            var body = _text[open..close];
            _literals.Add(new SourceLiteral(start, interpolated ? Regex.Replace(body, @"\{[^{}]*\}", "{}") : body));
            Blank(open, close);
            return Math.Min(_text.Length, close + fence.Length);
        }
    }
}
