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
        [.. Directory.GetFiles(Path.Combine(SourceTree.Root, "src"), "*.csproj", SearchOption.AllDirectories).Select(p => Path.GetFileNameWithoutExtension(p)).Order(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(Projects))]
    public void AProject_ReferencesOnlyWhatItsTierMay(string project)
    {
        var path = Directory.GetFiles(Path.Combine(SourceTree.Root, "src"), project + ".csproj", SearchOption.AllDirectories).Single();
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
        var view = File.ReadAllText(Path.Combine(SourceTree.Root, "src", "Godot", "EternalWars.Godot.Shared", "Map", "MapObjectsView.cs"));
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

    // Existing predicates include ownership and display filters. Pin their counts separately from the dispatch tables.
    private static readonly Regex KindComparison = new(@"(?:==|!=|\b(?:is|or|and)\s+(?:not\s+)?)\s*\(*\s*MapObjectKind\.\w+|\bMapObjectKind\.\w+\s*(?:==|!=)", RegexOptions.Compiled);
    private static readonly Dictionary<string, int> KindComparisons = new(StringComparer.Ordinal)
    {
        ["Apps/EternalWars.Game/PerfComposer.cs"] = 1,
        ["Apps/EternalWars.Harness2D/Main.cs"] = 2,
        ["Apps/EternalWars.MapEditor/Main.cs"] = 1,
        ["Core/EternalWars.Core.Data/Content/MapObjectDefinitionSerializer.cs"] = 1,
        ["Core/EternalWars.Core.Domain/AI/TargetValuer.Events.cs"] = 2,
        ["Core/EternalWars.Core.Domain/Cursors/AdventureCursors.cs"] = 6,
        ["Core/EternalWars.Core.Domain/Editing/BrowserCatalog.cs"] = 42,
        ["Core/EternalWars.Core.Domain/Editing/PlacementRules.cs"] = 2,
        ["Core/EternalWars.Core.Domain/Game/GameChronicle.cs"] = 1,
        ["Core/EternalWars.Core.Domain/MapEvents/Actions/AdvanceQuestHandler.cs"] = 1,
        ["Core/EternalWars.Core.Domain/MapEvents/MapEventRules.cs"] = 1,
        ["Core/EternalWars.Core.Domain/MapEvents/MapEventService.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Objects/Grail.cs"] = 8,
        ["Core/EternalWars.Core.Domain/Objects/GuardService.cs"] = 8,
        ["Core/EternalWars.Core.Domain/Objects/MapObjectDefinition.cs"] = 19,
        ["Core/EternalWars.Core.Domain/Objects/QuestSite.cs"] = 6,
        ["Core/EternalWars.Core.Domain/Pathfinding/RouteRules.cs"] = 5,
        ["Core/EternalWars.Core.Domain/Visibility/MinimapLayer.cs"] = 2,
        ["Core/EternalWars.Core.Domain/Visibility/ObjectMemory.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Visibility/VisibilityService.cs"] = 1,
        ["Core/EternalWars.Core.Generation/MapDensity.cs"] = 1,
        ["Core/EternalWars.Core.Generation/MapFairness.cs"] = 2,
        ["Core/EternalWars.Core.Generation/WaterBodies.cs"] = 1,
        ["Core/EternalWars.Core.Generation/ZonePaths.cs"] = 3,
        ["Core/EternalWars.Core.Network/PlayerViewFeed.cs"] = 1,
        ["Godot/EternalWars.Godot.Shared/Map/MapObjectsView.cs"] = 12,
        ["Godot/EternalWars.Godot.Shared/Map/Palette.cs"] = 3,
        ["Godot/EternalWars.Godot.Shared/Map/PlaceholderLooks.cs"] = 3,
        ["Godot/EternalWars.Godot.Shared/Map/PlaceholderModel.cs"] = 5,
        ["Godot/EternalWars.Godot.Shared/Map/SceneryModels.cs"] = 4,
        ["Godot/EternalWars.Godot.Shared/Towns/TownScene3D.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/AdventureActionButtons.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/DwellingPanel.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/HeroScreen/HeroDismissSection.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/MarketplacePanel.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/TownListPanel.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/TownPanel.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/CaravanSection.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/DefencesWindowSection.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/DwellingsSection.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/ShopsWindowSection.cs"] = 1,
    };

    [Theory]
    [InlineData("kind is MapObjectKind.Town or MapObjectKind.Mine", 2)]
    [InlineData("kind is not (MapObjectKind.Town or MapObjectKind.Mine)", 2)]
    [InlineData("kind == MapObjectKind.Town", 1)]
    [InlineData("MapObjectKind.Town != kind", 1)]
    [InlineData("table[MapObjectKind.Town]", 0)]
    public void KindPredicates_AreCounted(string code, int count) => Assert.Equal(count, KindComparison.Count(code));

    [Fact]
    public void KindComparisons_OnlyShrink()
    {
        var found = SourceTree.Under("Core", "Godot", "Apps")
            .Select(f => (f.Path, Count: KindComparison.Count(f.Code)))
            .Where(f => f.Count > 0).ToDictionary(f => f.Path, f => f.Count);
        var differences = KindComparisons.Keys.Union(found.Keys)
            .Where(path => found.GetValueOrDefault(path) != KindComparisons.GetValueOrDefault(path))
            .Select(path => $"{path} now {found.GetValueOrDefault(path)}, allowed {KindComparisons.GetValueOrDefault(path)}").ToArray();
        Assert.True(differences.Length == 0, "Use a kind table or lower the allowance. " + string.Join(", ", differences));
    }

    [Fact]
    public void OnlyTheRegisteredTables_SwitchOnAMapObjectsKind()
    {
        var switching = SourceTree.Under("Core", "Godot", "Apps").Where(f => KindArm.IsMatch(f.Code)).Select(f => f.Path).Order(StringComparer.Ordinal).ToList();

        Assert.True(
            switching.SequenceEqual(KindTables),
            $"Files that switch on MapObjectKind: {string.Join(", ", switching)}. Put the kind's behaviour on its object or in a table by kind, "
            + "or record why this file is a table of its own (an ADR) and add it to KindTables.");
    }
}
