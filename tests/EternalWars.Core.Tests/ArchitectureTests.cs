using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace EternalWars.Core.Tests;

/// <summary>
/// The project dependency rules (docs/technical/architecture.md, "Dependency rules"; ADR-174): each project references only what its tier may.
/// <c>Directory.Build.targets</c> only keeps Godot out of the core; this checks every rule of the table, from the project files.
/// </summary>
[Trait("Category", "Guard")]
public class ArchitectureTests
{
    /// <summary>What each project may reference ("avoid" counts as allowed); an app may reference every library but no other app.</summary>
    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        ["EternalWars.Core.Events"] = [],
        ["EternalWars.Core.Domain"] = ["EternalWars.Core.Events"],
        ["EternalWars.Core.Generation"] = ["EternalWars.Core.Events", "EternalWars.Core.Domain"],
        ["EternalWars.Core.Data"] = ["EternalWars.Core.Events", "EternalWars.Core.Domain", "EternalWars.Core.Generation"],
        ["EternalWars.Core.Network"] = ["EternalWars.Core.Events", "EternalWars.Core.Domain", "EternalWars.Core.Generation", "EternalWars.Core.Data"],
        ["EternalWars.Godot.Assets"] = [],
        ["EternalWars.Godot.Shared"] = ["EternalWars.Core.Events", "EternalWars.Core.Domain", "EternalWars.Core.Generation", "EternalWars.Core.Data", "EternalWars.Godot.Assets"],
        ["EternalWars.Godot.UI"] =
            ["EternalWars.Core.Events", "EternalWars.Core.Domain", "EternalWars.Core.Generation", "EternalWars.Core.Data", "EternalWars.Godot.Assets", "EternalWars.Godot.Shared"],
    };

    public static TheoryData<string> Projects =>
        [.. Directory.GetFiles(Path.Combine(Root(), "src"), "*.csproj", SearchOption.AllDirectories).Select(p => Path.GetFileNameWithoutExtension(p)).Order(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(Projects))]
    public void AProject_ReferencesOnlyWhatItsTierMay(string project)
    {
        var path = Directory.GetFiles(Path.Combine(Root(), "src"), project + ".csproj", SearchOption.AllDirectories).Single();
        var references = XDocument.Load(path).Descendants("ProjectReference")
            .Select(r => Path.GetFileNameWithoutExtension(r.Attribute("Include")!.Value.Replace('\\', '/')))
            .ToList();

        var isApp = path.Replace('\\', '/').Contains("/src/Apps/", StringComparison.Ordinal);
        var allowed = isApp ? Allowed.Keys.ToArray() : Allowed.GetValueOrDefault(project);
        Assert.True(allowed is not null, $"{project} is in no tier of the dependency table: add it to architecture.md and to this test.");
        Assert.Empty(references.Except(allowed!));
    }

    /// <summary>
    /// The map view draws each flag from the object's owner; in the editor (no viewer) it redraws an object on the live events, so it listens to
    /// the event that changes the owner of a map object: one for every kind (a town, a mine, a dwelling, a provider, a garrison), none per kind.
    /// </summary>
    [Fact]
    public void TheMapView_RedrawsAFlag_OnEveryOwnerEventOfAMapObject()
    {
        var view = File.ReadAllText(Path.Combine(Root(), "src", "Godot", "EternalWars.Godot.Shared", "Map", "MapObjectsView.cs"));
        var ownerEvents = typeof(EternalWars.Core.Domain.Events.ObjectOwnerChanged).Assembly.GetTypes()
            .Where(t => typeof(EternalWars.Core.Events.IEvent).IsAssignableFrom(t) && t.Name.EndsWith("OwnerChanged", StringComparison.Ordinal)
                        && t.GetConstructors().Single().GetParameters() is [{ ParameterType: var first }, ..] && first == typeof(EternalWars.Core.Domain.Common.MapObjectId))
            .Select(t => t.Name)
            .ToList();

        Assert.Equal(["ObjectOwnerChanged"], ownerEvents);
        Assert.Contains("SubscribeWhileInTree<ObjectOwnerChanged>", view, StringComparison.Ordinal);
    }

    /// <summary>
    /// The files that switch on a map object's kind (ADR-469): the editor's browser catalog, the map's colours, placeholder models and their looks (ADR-492), the generator's
    /// density count, the editor's layers and the map's captions (ADR-541), each a table with an arm for every kind. A kind's behaviour belongs in its object class or in a
    /// table registered by kind (the AI's valuers, the visit rules), not in a new <c>switch</c>; a file that needs one joins this list with an ADR.
    /// </summary>
    private static readonly string[] KindTables =
    [
        "Core/EternalWars.Core.Domain/Editing/BrowserCatalog.cs",
        "Core/EternalWars.Core.Domain/Editing/MapLayers.cs",
        "Core/EternalWars.Core.Domain/Presentation/MapCaptions.cs",
        "Core/EternalWars.Core.Generation/MapDensity.cs",
        "Godot/EternalWars.Godot.Shared/Map/Palette.cs",
        "Godot/EternalWars.Godot.Shared/Map/PlaceholderLooks.cs",
        "Godot/EternalWars.Godot.Shared/Map/PlaceholderModel.cs",
    ];

    /// <summary>A <c>case MapObjectKind.X</c> or a switch expression's <c>MapObjectKind.X =&gt;</c> arm.</summary>
    private static readonly Regex KindArm = new(@"case\s+MapObjectKind\.\w+|MapObjectKind\.\w+\s*=>", RegexOptions.Compiled);

    [Fact]
    public void OnlyTheRegisteredTables_SwitchOnAMapObjectsKind()
    {
        var switching = Sources("src").Where(f => KindArm.IsMatch(File.ReadAllText(f))).Select(Relative).Order(StringComparer.Ordinal).ToList();

        Assert.True(
            switching.SequenceEqual(KindTables),
            $"Files that switch on MapObjectKind: {string.Join(", ", switching)}. Put the kind's behaviour on its object or in a table by kind, "
            + "or record why this file is a table of its own (an ADR) and add it to KindTables.");
    }

    /// <summary>
    /// A hero's step publishes several events, and the views hear every step of a walk: a view refreshes on <c>HeroMoved</c> through a
    /// <c>RefreshScheduler</c> (<c>.On&lt;HeroMoved&gt;</c>, once at the end of the frame), never from its own handler (ADR-438, ADR-469). A
    /// handler that moves a model, hides a card or closes a panel is fine; one that calls a <c>Refresh…</c> or <c>Rebuild…</c> method is not.
    /// </summary>
    [Fact]
    public void NoView_RefreshesFromAHeroMovedHandler()
    {
        var direct = new List<string>();
        foreach (var file in Sources("src/Godot").Concat(Sources("src/Apps")))
        {
            var text = File.ReadAllText(file);
            foreach (Match call in Regex.Matches(text, @"SubscribeWhileInTree<HeroMoved>\("))
            {
                var arguments = Balanced(text, call.Index + call.Length - 1, '(', ')');
                var handler = arguments.Split(',')[^1].Trim().TrimEnd(')').Trim();
                var body = Regex.IsMatch(handler, @"^\w+$") && Regex.Match(text, $@"\b{handler}\s*\([^)]*\)\s*(=>[^;]*;|\{{)") is { Success: true } method
                    ? method.Value.EndsWith('{') ? Balanced(text, method.Index + method.Length - 1, '{', '}') : method.Value
                    : arguments;
                if (Regex.IsMatch(body, @"\b(Refresh|Rebuild)\w*\("))
                {
                    direct.Add($"{Relative(file)}:{text[..call.Index].Count(c => c == '\n') + 1}");
                }
            }
        }

        Assert.True(direct.Count == 0, $"HeroMoved handlers that refresh directly (use a RefreshScheduler's On<HeroMoved>): {string.Join(", ", direct)}");
    }

    /// <summary>The text from the opening bracket at <paramref name="open"/> to its matching close, both included.</summary>
    private static string Balanced(string text, int open, char opening, char closing)
    {
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            depth += text[i] == opening ? 1 : text[i] == closing ? -1 : 0;
            if (depth == 0)
            {
                return text[open..(i + 1)];
            }
        }

        return text[open..];
    }

    /// <summary>The C# sources under <paramref name="folder"/>, without build output and Godot's generated files.</summary>
    private static IEnumerable<string> Sources(string folder) =>
        Directory.GetFiles(Path.Combine(Root(), folder), "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f.Replace('\\', '/'), "/(obj|bin|\\.godot)/"));

    private static string Relative(string file) => Path.GetRelativePath(Path.Combine(Root(), "src"), file).Replace('\\', '/');

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EternalWars.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("EternalWars.sln not found above the test output.");
    }
}
