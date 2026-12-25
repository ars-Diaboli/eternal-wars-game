using System.Text.RegularExpressions;

namespace EternalWars.Core.Tests;

/// <summary>
/// How a line of the text table is handed on (ADR-756): a control gets a line without arguments as its key, which the engine writes again when the
/// language changes; a key stands alone, for the engine finds no key inside a longer text; and no static keeps a finished line, which would stay in
/// the language the game started in.
/// </summary>
public sealed partial class UiSourceScanTests
{
    /// <summary>A control's text property set: <c>Text =</c>, <c>TooltipText =</c> and the like.</summary>
    private static readonly Regex TextSet = new(
        @"\b(?:Text|TooltipText|PlaceholderText|Title|DialogText|OkButtonText|CancelButtonText|Prefix|Suffix)\s*=(?![=>])", RegexOptions.Compiled);

    /// <summary>What stands inside a value's calls and indexers: with it taken out, what is left are the value's own cases.</summary>
    private static readonly Regex Nested = new(@"[(\[](?>[^()\[\]]+|(?<depth>[(\[])|(?<-depth>[)\]]))*(?(depth)(?!))[)\]]", RegexOptions.Compiled);

    /// <summary>The arm of a switch, and the pieces of a condition or a <c>??</c>; a piece before a <c>?</c> is what is asked, not a case.</summary>
    private static readonly Regex Arm = new(@"=>(?<case>[^,}]*)", RegexOptions.Compiled);

    private static readonly Regex Branch = new(@"(?<case>(?:[^?:]|\?(?=[.\[]))+)(?<next>\?\?|\?|:|$)", RegexOptions.Compiled);

    /// <summary>A line made of its key alone, whichever that is: <c>Texts.Line("…")</c>, <c>Texts.Line(open ? "…" : "…")</c> (as <see cref="CasesOf"/> writes them).</summary>
    private static readonly Regex PlainLine = new(@"^\s*Texts\s*\.\s*Line\s*\(_\)\s*$", RegexOptions.Compiled);

    private static readonly Regex KeyOrNothing = new(@"^\s*(?:Texts\s*\.\s*Key\s*\(_\)|""""|null)\s*$", RegexOptions.Compiled);

    /// <summary>A line made with arguments, for a screen or by a rule: <c>Texts.Line(</c>, <c>KeyedLine.Of(</c>, their plurals.</summary>
    private static readonly Regex LineMade = new(@"\b(?:Texts\s*\.\s*(?:Line|Plural)|KeyedLine\s*\.\s*(?:Of|Plural))\s*\(", RegexOptions.Compiled);

    private static readonly Regex KeyNamed = new(@"\bTexts\s*\.\s*Key\s*\(", RegexOptions.Compiled);

    /// <summary>A key in the hole of an interpolated text, <c>$"{Texts.Key("…")} …"</c> (the code's own braces keep a space), or joined with more by <c>+</c>.</summary>
    private static readonly Regex KeyJoined = new(
        @"\{Texts\.Key\(""[^""]*""\)\}|\+\s*Texts\s*\.\s*Key\s*\(|\bTexts\s*\.\s*Key\s*\(\s*""[^""]*""\s*\)\s*\+", RegexOptions.Compiled);

    /// <summary>A static field or property given its value where it is declared.</summary>
    private static readonly Regex StaticSet = new(@"\bstatic\s+[^;{}=]*?\w\s*(?:\{[^{}]*\}\s*)?=(?![=>])", RegexOptions.Compiled);

    private static readonly Regex LineWritten = new(@"\bTexts\s*\.\s*(?:Line|Plural|Shown|Date|Position)\s*\(", RegexOptions.Compiled);

    /// <summary>
    /// Read over the values none of whose cases has to be written out: a line alone, or one line or another. Where another case has arguments, the
    /// text is set again anyway. What it cannot see: a line handed on by a helper (<c>AddRow(Texts.Line("…"))</c>).
    /// </summary>
    [Fact]
    public void AControlsLineWithoutArguments_IsSetAsItsKey() =>
        Holds(Found(GodotTiers, PlainLines, "a control's line without arguments. Give the control its key, Texts.Key(\"…\"), which follows the language chosen."));

    [Fact]
    public void AKey_StandsAlone() =>
        Holds(Found(["Core", "Godot", "Apps"], KeysInsideText, "a key inside a longer text would show as the key. Write its line out with Texts.Line(\"…\")."));

    [Fact]
    public void NoStatic_KeepsAFinishedLine() =>
        Holds(Found(["Core", "Godot", "Apps"], LinesInStatics, "a line kept in a static stays in the language the game started in. Keep its key, or write it when it is asked for."));

    /// <summary>The three scans find nothing in the sources, so this shows that they do find what they look for.</summary>
    [Theory]
    [InlineData("a.Text = Texts.Line(\"menu.quit\");", "plain")]
    [InlineData("new Label { Text = open ? Texts.Line(\"a.b\") : Texts.Key(\"a.c\"), Flat = true };", "plain")]
    [InlineData("a.TooltipText = open(1, x[2]) ? \"\" : late?.Now == true ? Texts.Line(\"a.b\") : Texts.Line(\"a.c\");", "plain")]
    [InlineData("a.Text = kind switch { 1 => Texts.Line(\"a.b\"), _ => null };", "plain")]
    [InlineData("a.Text = Texts.Line(open ? \"a.b\" : Of(1, 2));", "plain")]
    [InlineData("a.Text = Texts.Key(\"menu.quit\"); b.Text = open ? Texts.Line(\"a.b\") : Texts.Line(\"a.c\", (\"x\", 1)); c.Text = refusal ?? Texts.Line(\"a.b\");", "")]
    [InlineData("var line = Texts.Line(\"a.b\"); if (a.Text == Texts.Line(\"a.b\")) { }", "")]
    [InlineData("a.Text = Texts.Line(\"a.b\", (\"x\", Texts.Key(\"a.c\")));", "key")]
    [InlineData("a.Text = Texts.Key(\"a.b\") + more; b.Text = \"\\n\" + Texts.Key(\"a.b\"); c.Text = $\"{Texts.Key(\"a.b\")}: {n}\";", "key key key")]
    [InlineData("a.Text = Texts.Line(open ? Texts.Key(\"a.b\") : Texts.Key(\"a.c\"), (\"x\", 1)); b.Keys = new[] { Texts.Key(\"a.b\") };", "")]
    [InlineData("private static readonly string[] Names = [Texts.Line(\"a.b\"), Texts.Plural(\"a.c\", 2)];", "static static")]
    [InlineData("public static (string A, int B)[] Rows { get; } = [(Texts.Line(\"a.b\", (\"x\", 1)), 2)];", "static")]
    [InlineData("static readonly Dictionary<int, Func<string>> Names = new() { [1] = () => Join(\"-\", Texts.Line(\"a.b\")) };", "")]
    [InlineData("static string Name => Texts.Line(\"a.b\"); static string Of(int n) { var name = Texts.Line(\"a.b\"); return name; }", "")]
    public void TheScansOfShownText_FindWhatTheyLookFor(string code, string found)
    {
        var file = new SourceFile("Sample.cs", code);

        Assert.Equal(found, string.Join(' ', PlainLines(file).Select(_ => "plain").Concat(KeysInsideText(file).Select(_ => "key")).Concat(LinesInStatics(file).Select(_ => "static"))));
    }

    private static List<string> Found(string[] folders, Func<SourceFile, IEnumerable<int>> scan, string problem) =>
        [.. SourceTree.Under(folders).Where(f => !DevelopersOnly.IsMatch(f.Path)).SelectMany(f => scan(f).Select(at => $"{f.Path}:{f.LineOf(at)}: {problem}"))];

    private static IEnumerable<int> PlainLines(SourceFile file) => TextSet.Matches(file.Code)
        .Where(set => CasesOf(Value(file.Code, set.Index + set.Length)) is var cases && cases.Exists(PlainLine.IsMatch)
            && cases.TrueForAll(c => PlainLine.IsMatch(c) || KeyOrNothing.IsMatch(c)))
        .Select(set => set.Index);

    /// <summary>The keys given as a value inside another line (its first argument is its own key), or joined with other text.</summary>
    private static IEnumerable<int> KeysInsideText(SourceFile file) => LineMade.Matches(file.Code)
        .Select(made => made.Index + made.Length)
        .SelectMany(from => KeyNamed.Matches(SourceTree.Balanced(file.Code, from - 1, '(', ')')).Select(key => from - 1 + key.Index)
            .Where(key => key > from + Value(file.Code, from).Length))
        .Concat(KeyJoined.Matches(file.Code).Select(key => key.Index));

    private static IEnumerable<int> LinesInStatics(SourceFile file) => StaticSet.Matches(file.Code)
        .Select(set => (Start: set.Index + set.Length, Value: Value(file.Code, set.Index + set.Length)))
        .SelectMany(set => LineWritten.Matches(set.Value).Where(line => !InALambda(set.Value, line.Index)).Select(line => set.Start + line.Index));

    /// <summary>The value that starts at <paramref name="from"/>, up to the <c>;</c>, comma or closing bracket that ends it.</summary>
    private static string Value(string code, int from)
    {
        var depth = 0;
        for (var i = from; i < code.Length; i++)
        {
            depth += code[i] is '(' or '[' or '{' ? 1 : code[i] is ')' or ']' or '}' ? -1 : 0;
            if (depth < 0 || (depth == 0 && code[i] is ';' or ','))
            {
                return code[from..i];
            }
        }

        return code[from..];
    }

    /// <summary>
    /// The cases of a value: a switch's arms, the branches of a condition, the sides of a <c>??</c>, or the value itself. A call of one argument is
    /// written <c>Name(_)</c>, one of more <c>Name(_, _)</c>.
    /// </summary>
    private static List<string> CasesOf(string value)
    {
        var own = Nested.Replace(value, call => Value(call.Value, 1).Length == call.Length - 2 ? "(_)" : "(_, _)");
        return own.Contains(" switch", StringComparison.Ordinal)
            ? [.. Arm.Matches(own).Select(a => a.Groups["case"].Value)]
            : [.. Branch.Matches(own).Where(b => b.Groups["next"].Value != "?").Select(b => b.Groups["case"].Value)];
    }

    /// <summary>Whether the call at <paramref name="at"/> of <paramref name="value"/> stands in a lambda's body, and so is made when the lambda runs.</summary>
    private static bool InALambda(string value, int at)
    {
        var (depth, passed) = (0, false);
        for (var i = at - 1; i > 0; i--)
        {
            switch (value[i])
            {
                case ')' or ']' or '}':
                    depth++;
                    break;
                case '(' or '[' or '{' when depth > 0:
                    depth--;
                    break;
                case '(' or '[' or '{':
                    passed = false;
                    break;
                case ',' or ';' when depth == 0:
                    passed = true;
                    break;
                case '>' when depth == 0 && !passed && value[i - 1] == '=':
                    return true;
            }
        }

        return false;
    }
}
