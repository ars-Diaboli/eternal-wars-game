using System.Globalization;
using System.Text.RegularExpressions;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The town layout scenes (<c>scenes/towns/&lt;town&gt;.tscn</c>, ADR-297): each holds a plot marker for every building and dwelling line its town
/// type has, named after <see cref="TownOverview.PlotNode"/>, so the 3D town scene can show every plot, and the street markers
/// of its scenery (ADR-301). Read from the scene files as text.
/// </summary>
public partial class TownLayoutTests
{
    public static TheoryData<string> Layouts =>
        [.. Directory.GetFiles(LayoutFolder(), "*.tscn").Select(p => Path.GetFileNameWithoutExtension(p)!).Order(StringComparer.Ordinal)];

    [Theory]
    [Trait("Category", "Guard")]
    [MemberData(nameof(Layouts))]
    public void ALayout_CurvedPrimitivesHaveExplicitTessellation(string townType)
    {
        var scene = File.ReadAllText(Path.Combine(LayoutFolder(), townType + ".tscn"));
        foreach (Match mesh in CurvedMesh().Matches(scene))
        {
            var settings = MeshSetting().Matches(mesh.Value).ToDictionary(m => m.Groups[1].Value,
                m => int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture));
            var torus = mesh.Groups[1].Value == "Torus";
            var segments = settings.GetValueOrDefault(torus ? "ring_segments" : "radial_segments");
            var rings = settings.GetValueOrDefault("rings", -1);
            Assert.True(segments is >= 3 and <= 16 && rings >= 0 && rings <= (torus ? 24 : 8),
                $"{townType} {mesh.Groups[2].Value} needs explicit, bounded segments and rings (ADR-643).");
        }
    }

    [GeneratedRegex("""\[sub_resource type="(Cylinder|Sphere|Torus|Capsule)Mesh"[^\]]*id="([^"]+)"[^\]]*\][^\[]*""")]
    private static partial Regex CurvedMesh();

    [GeneratedRegex("""\b(radial_segments|ring_segments|rings)\s*=\s*(\d+)""")]
    private static partial Regex MeshSetting();

    [Theory]
    [MemberData(nameof(Layouts))]
    public void ALayout_HasAPlotMarkerForEveryBuildingAndLine_AndNoOther(string townType)
    {
        var state = Create([.. Enumerable.Repeat("..........", 10)]);
        var town = AddTown(state, townType, 0, 0, Blue);
        var scene = File.ReadAllText(Path.Combine(LayoutFolder(), townType + ".tscn"));
        var markers = PlotMarker().Matches(scene).Select(m => m.Groups["name"].Value).ToList();

        var plots = TownOverview.PlotsOf(state, town).Select(p => TownOverview.PlotNode(p.Id)).ToList();

        var missing = plots.Except(markers).ToList();
        var unknown = markers.Except(plots).ToList();
        Assert.True(missing.Count == 0, $"{townType}.tscn has no plot for: {string.Join(", ", missing)}");
        Assert.True(unknown.Count == 0, $"{townType}.tscn has plots for what the town has not: {string.Join(", ", unknown)}");
        Assert.Equal(markers.Count, markers.Distinct().Count());
    }

    [Theory]
    [Trait("Category", "Guard")]
    [MemberData(nameof(Layouts))]
    public void EveryBuildingAndDwellingLevelHasAnImportedModel(string townType)
    {
        var state = Create([.. Enumerable.Repeat("..........", 10)]);
        var town = AddTown(state, townType, 0, 0, Blue);
        var catalog = TownRules.Buildings(state, town);
        var folder = Path.Combine(LayoutFolder(), "..", "..", "models", "towns", townType);
        var expected = new HashSet<string>();
        foreach (var plot in TownOverview.PlotsOf(state, town))
        {
            var levels = catalog.MaxLevel(plot.Building);
            if (plot.Line is { } id && TownRules.Lines(state, town).Single(line => line.Id == id).UpgradesTo is null)
            {
                levels = 1;
            }

            for (var level = 1; level <= levels; level++)
            {
                var name = $"{plot.Id}_{level}.glb";
                expected.Add(name);
                var sidecar = Path.Combine(folder, name + ".import");
                Assert.True(File.Exists(sidecar), $"Missing import for {townType}/{name}");
                Assert.Contains($"source_file=\"res://shared/models/towns/{townType}/{name}\"", File.ReadAllText(sidecar));
            }
        }

        Assert.Equal(expected.Order(), Directory.EnumerateFiles(folder, "*.glb").Select(f => Path.GetFileName(f)).Order());
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void ALayout_HasOpenEdgesAndHousesForEachStep(string townType)
    {
        var scene = File.ReadAllText(Path.Combine(LayoutFolder(), townType + ".tscn"));
        var nodes = SceneNode().Matches(scene).Select(m => (Name: m.Groups["name"].Value, Parent: m.Groups["parent"].Value)).ToList();

        Assert.DoesNotContain(nodes, n => n.Name == "Walls" && n.Parent is "." or "Scenery");
        Assert.DoesNotContain(nodes, n => n.Parent == "Scenery/Walls");
        Assert.DoesNotContain(nodes, n => n.Parent == "Land" && n.Name is "WallLeft" or "WallRight" or "GateDoors");
        Assert.True(nodes.Count(n => n.Name == "Streets") == 1, $"{townType}.tscn needs one Streets node (ADR-301)");
        foreach (var step in new[] { Settlement.Village, Settlement.Town, Settlement.City })
        {
            Assert.True(
                nodes.Any(n => n.Parent.EndsWith($"Streets/{step}", StringComparison.Ordinal) && n.Name.StartsWith("House", StringComparison.Ordinal)),
                $"{townType}.tscn has no houses for the {step}");
        }
    }

    [Fact]
    public void APlotsMarker_IsNamedAfterItsId_WithoutDots()
    {
        Assert.Equal("plot_town-hall", TownOverview.PlotNode("town-hall"));
        Assert.Equal("plot_dwelling-haven_footman", TownOverview.PlotNode(TownOverview.DwellingPlot(new("haven.footman"))));
    }

    /// <summary>A plot marker: a <c>Marker3D</c> node whose name starts with <see cref="TownOverview.PlotNodePrefix"/>.</summary>
    [GeneratedRegex("""\[node name="(?<name>plot_[^"]+)" type="Marker3D"[^\]]*\]""")]
    private static partial Regex PlotMarker();

    /// <summary>A node with its parent's path.</summary>
    [GeneratedRegex("""\[node name="(?<name>[^"]+)" type="\w+" parent="(?<parent>[^"]*)"[^\]]*\]""")]
    private static partial Regex SceneNode();

    private static string LayoutFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EternalWars.sln")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(
            directory?.FullName ?? throw new InvalidOperationException("EternalWars.sln not found above the test output."),
            "src", "Godot", "EternalWars.Godot.Assets", "scenes", "towns");
    }
}
