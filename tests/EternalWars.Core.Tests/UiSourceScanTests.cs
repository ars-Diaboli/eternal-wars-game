using System.Text.RegularExpressions;

namespace EternalWars.Core.Tests;

/// <summary>
/// The UI tier's written rules as source scans (G8 of the fourth code review, ADR-546), over the Godot tiers (<c>src/Godot</c>, <c>src/Apps</c>)
/// read once through <see cref="SourceTree"/>. Each scan reads code with comments and literals blanked, so a comment or a message never matches;
/// each allow-list names a file with how many of its places are let through and why, and only shrinks: a file over its count fails, and one
/// under it asks for its count to be lowered (the test says to what).
/// </summary>
[Trait("Category", "Guard")]
public sealed partial class UiSourceScanTests
{
    private static readonly string[] GodotTiers = ["Godot", "Apps"];

    /// <summary>A subscription to the event bus made directly: <c>events.Subscribe&lt;T&gt;(…)</c> or <c>events.Subscribe(…)</c>.</summary>
    private static readonly Regex DirectSubscription = new(@"\.\s*Subscribe\s*(?:<[^;{}()]*>)?\s*\(", RegexOptions.Compiled);

    /// <summary>A view's subscription, with the event named: <c>SubscribeWhileInTree&lt;T&gt;(</c>.</summary>
    private static readonly Regex ViewSubscription = new(@"\bSubscribeWhileInTree\s*<\s*(?<event>\w+)\s*>\s*\(", RegexOptions.Compiled);

    /// <summary>A call of a <c>Refresh…</c> or <c>Rebuild…</c> method (not a scheduler made).</summary>
    private static readonly Regex RefreshCall = new(@"(?<!\bnew\s+)\b(?:Refresh|Rebuild)\w*\s*\(", RegexOptions.Compiled);

    private static readonly Regex MethodGroup = new(@"^\s*(?:this\s*\.\s*)?(?<name>\w+)\s*$", RegexOptions.Compiled);

    /// <summary>A shader material or a style box made: <c>new ShaderMaterial</c>, <c>new StyleBoxFlat</c>, <c>new StyleBoxEmpty</c> ….</summary>
    private static readonly Regex StyleMade = new(@"\bnew\s+(?<type>ShaderMaterial|StyleBox\w*)\b", RegexOptions.Compiled);

    private static readonly Regex StyleFactory = new(@"\b(?:UiTheme\s*\.\s*Box|UiFrames\s*\.\s*Themed)\s*\(", RegexOptions.Compiled);

    /// <summary>The members that run again and again: drawing, a frame, and a view's showing or rebuilding.</summary>
    private static readonly Regex RepeatedMember = new(@"^(?:_Draw|_Process|_PhysicsProcess|Show\w*|Refresh\w*|Rebuild\w*)$", RegexOptions.Compiled);

    /// <summary>The whole map validator: <c>MapValidator.Validate(</c>, or the Problems panel's own entry to it.</summary>
    private static readonly Regex WholeValidation = new(@"\b(?:MapValidator|ProblemsPanel)\s*\.\s*Validate\s*\(", RegexOptions.Compiled);

    /// <summary>The scene tree's <c>node_added</c> taken in code: <c>tree.NodeAdded +=</c>, or the signal's name given to <c>Connect</c>.</summary>
    private static readonly Regex NodeAddedHandled = new(@"\.\s*NodeAdded\s*\+=|\bSignalName\s*\.\s*NodeAdded\b", RegexOptions.Compiled);

    /// <summary>
    /// The only place in the Godot tiers that subscribes to the bus directly: <c>SubscribeWhileInTree</c> itself (a <c>RefreshScheduler</c>
    /// subscribes through it).
    /// </summary>
    private static readonly Dictionary<string, int> DirectSubscribers = new(StringComparer.Ordinal)
    {
        ["Godot/EternalWars.Godot.Shared/Events/NodeEventExtensions.cs"] = 2, // SubscribeWhileInTree: now if in the tree, again on entering it
    };

    /// <summary>
    /// The events a view hears in bursts or on every switch (a hero's step, an edit, a template's change, a turn, the treasury), whose handlers
    /// refresh through a <c>RefreshScheduler</c> (ADR-438, ADR-469, ADR-546).
    /// </summary>
    private static readonly HashSet<string> BurstEvents = ["HeroMoved", "UndoHistoryChanged", "TemplateChanged", "TurnStarted", "ResourcesChanged"];

    /// <summary>The handlers of <see cref="BurstEvents"/> that refresh directly, with why (the number of such handlers in the file).</summary>
    private static readonly Dictionary<string, int> DirectRefreshers = new(StringComparer.Ordinal)
    {
        ["Godot/EternalWars.Godot.UI/Editor/MinimapPanel.cs"] = 1, // MinimapWidget.Refresh only marks the minimap whole and asks the widget's own scheduler
        ["Godot/EternalWars.Godot.UI/Editor/TemplateEditorPanel.cs"] = 1, // the graph a template change (2.6 ms a drag's step, kept by ADR-540); it mends the selection ShowTools then reads
        ["Godot/EternalWars.Godot.UI/Hud/TurnBannerPanel.cs"] = 1, // its refresh takes whether a turn has just begun (a brief banner starts its time again), which one scheduled refresh would lose
    };

    /// <summary>The shader materials and style boxes made in a constructor or a repeated member of Godot.UI, with why (how many in the file).</summary>
    private static readonly Dictionary<string, int> RepeatedStyles = new(StringComparer.Ordinal)
    {
        ["Godot/EternalWars.Godot.UI/Books/SpellBookView.cs"] = 1, // one a book (the map's, the battle's, the hero screen's, the tavern's: each made once), with the book's size and art
        ["Godot/EternalWars.Godot.UI/Hud/TurnBannerPanel.cs"] = 1, // the banner's margins, made once with its frame on the first banner (behind _frame is null)
    };

    /// <summary>The places in the Godot tiers that run the whole map validator (ADR-540), with why (how many in the file).</summary>
    private static readonly Dictionary<string, int> Validators = new(StringComparer.Ordinal)
    {
        ["Apps/EternalWars.MapEditor/FileComposer.cs"] = 1, // the map's report, exported on the map maker's command: it states the map as it is then
        ["Apps/EternalWars.MapEditor/Main.cs"] = 1, // the Problems panel's own check, on a snapshot of the map, run on a task and handed to the panel
        ["Apps/EternalWars.MapEditor/TestComposer.cs"] = 1, // Test play refuses a map with errors, on the command: the panel's last check may be older than the last edit
        ["Godot/EternalWars.Godot.UI/Editor/ProblemsPanel.cs"] = 1, // the panel's check
    };

    [Fact]
    public void TheGodotTiers_SubscribeOnlyThroughSubscribeWhileInTree()
    {
        var hits = Find(GodotTiers, file => DirectSubscription.Matches(file.Code).Select(m => (m.Index, "subscribes to the event bus directly")));

        Holds(Problems(hits, DirectSubscribers, nameof(DirectSubscribers),
            "Subscribe with node.SubscribeWhileInTree<T>(events, handler) or a RefreshScheduler's On<T>, which let go when the node leaves the tree (ADR-546)."));
    }

    /// <summary>
    /// What the scan sees: the handler handed to <c>SubscribeWhileInTree&lt;E&gt;</c> for one of <see cref="BurstEvents"/>, a lambda's text or the body of a
    /// method of the same file named as the handler, calling a <c>Refresh…</c> or <c>Rebuild…</c> method (its own or another object's). What it cannot
    /// see: a call made through another method (a handler calling <c>StartTurn()</c> that rebuilds), a method of another file of a partial class,
    /// a refresh that is not named so, and a <c>Refresh</c> that only asks its own scheduler (listed).
    /// </summary>
    [Fact]
    public void NoView_RefreshesFromTheHandlerOfABurstEvent()
    {
        var hits = Find(GodotTiers, DirectRefreshes);

        Holds(Problems(hits, DirectRefreshers, nameof(DirectRefreshers),
            "Refresh through a RefreshScheduler: new RefreshScheduler(this, Refresh).On<TEvent>(events), which refreshes once at the end of the frame however "
            + "many events asked (ADR-438, ADR-546)."));
    }

    /// <summary>
    /// What the scan sees: <c>new ShaderMaterial</c> or <c>new StyleBox…</c> in Godot.UI inside a constructor, <c>_Draw</c>, <c>_Process</c>,
    /// <c>_PhysicsProcess</c>, or a method named <c>Show…</c>, <c>Refresh…</c> or <c>Rebuild…</c> (a lambda or local function counts as its method).
    /// What it cannot see: a helper that makes one when called from there (other than UiTheme.Box and UiFrames.Themed in repeated methods), a target-typed <c>new()</c>, a
    /// field's initialiser (it runs once an instance, as a constructor does), an expression-bodied property, a method named otherwise, and one
    /// made once behind a check (listed).
    /// </summary>
    [Fact]
    public void NoWidget_MakesAStyleOrAMaterialWhereItRunsAgain()
    {
        var hits = Find(["Godot/EternalWars.Godot.UI"], file => StyleMade.Matches(file.Code)
            .Where(m => file.MemberAt(m.Index) is { } member && (member.IsConstructor || RepeatedMember.IsMatch(member.Name)))
            .Select(m => (m.Index, $"new {m.Groups["type"].Value} in {file.MemberAt(m.Index)!.Value.Name}"))
            .Concat(StyleFactory.Matches(file.Code)
                .Where(m => file.MemberAt(m.Index) is { } member && (RepeatedMember.IsMatch(member.Name) || member.Name is "Slot" or "ResourcePicker"))
                .Select(m => (m.Index, $"{m.Value} in {file.MemberAt(m.Index)!.Value.Name}"))));

        Holds(Problems(hits, RepeatedStyles, nameof(RepeatedStyles),
            "Make it once and share it: a static field made on first use, or the theme's (UiTheme, UiFrames); a per-control look goes in a shader "
            + "parameter of one shared material (ADR-543, ADR-544, ADR-546)."));
    }

    /// <summary>
    /// The scene tree's <c>node_added</c> has one handler, <c>TreeWatch</c> (ADR-543): a part that looks at every node entering the tree registers
    /// there for its type, so a rebuild's nodes cross into C# once, not once for each part. Seen: <c>.NodeAdded +=</c>, <c>SignalName.NodeAdded</c>
    /// and the signal's name as a literal.
    /// </summary>
    [Fact]
    public void OnlyTreeWatch_HandlesTheTreesNodeAdded()
    {
        var hooked = SourceTree.Under(GodotTiers)
            .Where(file => NodeAddedHandled.IsMatch(file.Code) || file.Literals.Any(literal => literal.Text == "node_added"))
            .Select(file => file.Path)
            .ToList();

        Assert.True(
            hooked.SequenceEqual(["Godot/EternalWars.Godot.Shared/Events/TreeWatch.cs"]),
            $"The tree's node_added is handled in: {string.Join(", ", hooked)}. Only TreeWatch handles it (ADR-543): register with "
            + "TreeWatch.Add<T>(handler) for the node type wanted, and TreeWatch.Remove<T>(handler) on leaving the tree.");
    }

    [Fact]
    public void OnlyTheProblemsPanel_RunsTheWholeMapValidator()
    {
        var hits = Find(GodotTiers, file => WholeValidation.Matches(file.Code).Select(m => (m.Index, "runs the whole map validator")));

        Holds(Problems(hits, Validators, nameof(Validators),
            "Read the Problems panel's last check instead (it runs on a task after the edits stop, ADR-540)."));
    }

    /// <summary>Passes when there are no problems, else fails with each on a line of its own.</summary>
    private static void Holds(List<string> problems) => Assert.True(problems.Count == 0, string.Join('\n', problems));

    private static IEnumerable<(int Index, string What)> DirectRefreshes(SourceFile file)
    {
        foreach (Match call in ViewSubscription.Matches(file.Code))
        {
            var name = call.Groups["event"].Value;
            if (!BurstEvents.Contains(name))
            {
                continue;
            }

            var arguments = SourceTree.Balanced(file.Code, call.Index + call.Length - 1, '(', ')');
            var handler = LastArgument(arguments[1..^1]);
            var arrow = handler.IndexOf("=>", StringComparison.Ordinal);
            var body = arrow >= 0 ? handler[(arrow + 2)..]
                : MethodGroup.Match(handler) is { Success: true } group ? file.BodyOf(group.Groups["name"].Value) ?? ""
                : handler;
            if (RefreshCall.Match(body) is { Success: true } refresh)
            {
                yield return (call.Index, $"the {name} handler calls {refresh.Value.TrimEnd('(', ' ')}");
            }
        }
    }

    /// <summary>The last argument of an argument list (commas inside brackets do not part arguments).</summary>
    private static string LastArgument(string arguments)
    {
        var depth = 0;
        for (var i = arguments.Length - 1; i >= 0; i--)
        {
            depth += arguments[i] is ')' or ']' or '}' ? 1 : arguments[i] is '(' or '[' or '{' ? -1 : 0;
            if (depth == 0 && arguments[i] == ',')
            {
                return arguments[(i + 1)..];
            }
        }

        return arguments;
    }

    private static List<(string Path, int Line, string What)> Find(string[] folders, Func<SourceFile, IEnumerable<(int Index, string What)>> scan) =>
        [.. SourceTree.Under(folders).SelectMany(file => scan(file).Select(hit => (file.Path, file.LineOf(hit.Index), hit.What)))];

    /// <summary>
    /// What breaks an allow-list: a place in a file not listed, a listed file with more places than its count, and a listed file with fewer (its count is
    /// lowered, so what was won is kept) or gone.
    /// </summary>
    private static List<string> Problems(List<(string Path, int Line, string What)> hits, Dictionary<string, int> allowed, string list, string instead)
    {
        var problems = new List<string>();
        foreach (var file in hits.GroupBy(h => h.Path).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var count = file.Count();
            var places = string.Join("; ", file.Select(h => $"line {h.Line}: {h.What}"));
            if (!allowed.TryGetValue(file.Key, out var listed))
            {
                problems.Add($"{file.Key}: {places}. {instead}");
            }
            else if (count > listed)
            {
                problems.Add($"{file.Key}: {count} places, {listed} allowed in {nameof(UiSourceScanTests)}.{list} ({places}). {instead}");
            }
            else if (count < listed)
            {
                problems.Add($"{file.Key}: {count} places, {listed} listed. Lower its count in {nameof(UiSourceScanTests)}.{list} to {count}.");
            }
        }

        problems.AddRange(allowed.Keys.Where(k => hits.All(h => h.Path != k)).Order(StringComparer.Ordinal)
            .Select(k => $"{k}: listed in {nameof(UiSourceScanTests)}.{list}, but nothing of it is left there. Take it off the list."));
        return problems;
    }
}
