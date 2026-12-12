using System.Text;
using System.Text.Json;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Generation;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Data;

/// <summary>
/// The new-game screen's line of a map file (P27): its tab and size read from the file's top-level fields, without loading the map, say what
/// loading it would.
/// </summary>
public sealed class MapFileSummaryTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ew-summary-" + Guid.NewGuid().ToString("N"));

    public MapFileSummaryTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    public static TheoryData<string> Files()
    {
        var data = new TheoryData<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(Pinned.Folder(), "FormatSamples"), "*.ewmap.json")
                     .Concat(Directory.GetFiles(Path.Combine(Root(), "tools", "smoke"), "*.ewmap.json"))
                     .Order(StringComparer.Ordinal))
        {
            data.Add(file);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void AMapFile_IsSummedUpAsLoadingItWould(string file)
    {
        Assert.Equal(MapFileSummary.Loaded(MapSerializer.Load(file), null), MapFileSummary.Read(file));
    }

    [Fact]
    public void TheShippedMapsAndAGeneratedOne_AreReadFromTheirFields_WithTheirTab()
    {
        var maps = new List<GameState>
        {
            DemoScenario.Create(), TownsScenario.Create(), EmberMarchScenario.Create(),
            EditorMapGenerator.Generate(BuiltInTemplates.Find("duel")!, 72, 5).Scenario,
        };
        maps.AddRange(ArenaScenarios.All.Select(a => a.Create(ContentCatalogs.Default)));
        foreach (var state in maps)
        {
            var json = MapSerializer.Serialize(MapConverter.ToDocument(state));
            var summary = MapFileSummary.Peek(Encoding.UTF8.GetBytes(json));
            Assert.Equal(MapFileSummary.Loaded(MapSerializer.Deserialize(json), null), summary);
            Assert.Equal(MapKinds.Of(state), summary!.Kind);
        }

        Assert.Contains(maps, m => MapKinds.Of(m) == MapKind.Arena);
    }

    [Fact]
    public void EveryTab_IsTold_AsTheGameTellsIt()
    {
        var townless = Create("A..B", "....");
        Assert.Equal(MapKind.Campaign, Summed(townless).Kind); // the humans start without a town

        var arena = Create("A..B");
        arena.Setup.SetRules(ScenarioRules.Default with { Arena = true });
        Assert.Equal(MapKind.Arena, Summed(arena).Kind);

        var tournament = Create("A..B");
        tournament.Setup.SetRules(ScenarioRules.Default with { Tournament = true });
        Assert.Equal(MapKind.Tournament, Summed(tournament).Kind);

        var kept = Create("A..B");
        kept.Setup.SetMapEvents(new MapEventSet { Variables = new Dictionary<string, int> { ["won"] = 0 }, KeptVariables = ["won"] });
        Assert.Equal(MapKind.Campaign, Summed(kept).Kind);

        var computers = Create("A..B");
        foreach (var player in computers.Players)
        {
            player.IsHuman = false;
        }

        Assert.Equal(MapKind.Scenario, Summed(computers).Kind);
        Assert.Equal((4, 2), (Summed(townless).Width, Summed(townless).Height));
    }

    [Fact]
    public void AFileWithAByteOrderMark_ReadsLikeOneWithout()
    {
        var path = Path.Combine(_folder, "bom.ewmap.json");
        File.WriteAllText(path, MapSerializer.Serialize(MapConverter.ToDocument(Create("A..B"))), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        Assert.Equal(MapFileSummary.Loaded(MapSerializer.Load(path), null), MapFileSummary.Read(path));
    }

    [Fact]
    public void AnOlderFormat_IsLoadedWhole()
    {
        var json = File.ReadAllText(Path.Combine(Pinned.Folder(), "FormatSamples", "v01.ewmap.json"));

        Assert.Null(MapFileSummary.Peek(Encoding.UTF8.GetBytes(json)));
    }

    [Theory]
    [InlineData("""{"formatVersion": 49, "name": "x", "width": 4, "height": 2, "terrain": [""")]
    [InlineData("""{"formatVersion": 49, "name": "x", "height": 2, "terrain": []}""")]
    [InlineData("""{"formatVersion": 49, "name": "x", "width": "four", "height": 2, "terrain": []}""")]
    [InlineData("""{"formatVersion": 49, "name": "x", "width": 4, "height": 2, "terrain": [], "objects": [{"kind": "nothing", "id": 1}]}""")]
    [InlineData("""{"formatVersion": 49, "name": "x", "width": 4, "height": 2, "terrain": [], "objects": [{"id": 1}]}""")]
    [InlineData("""{"formatVersion": 49, "name": "x", "width": 4, "height": 2, "terrain": []} {}""")]
    [InlineData("""[1, 2]""")]
    public void AFileThatIsNoMap_IsBroken_AsLoadingItSays(string json)
    {
        Assert.ThrowsAny<JsonException>(() => MapFileSummary.Peek(Encoding.UTF8.GetBytes(json)));
        var loading = Record.Exception(() => MapSerializer.Deserialize(json));
        Assert.True(loading is FormatException or NotSupportedException, loading?.ToString()); // an object without its kind is not supported
    }

    [Fact]
    public void NumbersWrittenAsText_ReadAsTheMapReaderReadsThem()
    {
        var json = MapSerializer.Serialize(MapConverter.ToDocument(Create("A..B"))).Replace("\"width\": 4", "\"width\": \"4\"", StringComparison.Ordinal);
        Assert.Contains("\"4\"", json, StringComparison.Ordinal);

        Assert.Equal(MapFileSummary.Loaded(MapSerializer.Deserialize(json), null), MapFileSummary.Peek(Encoding.UTF8.GetBytes(json)));
    }

    [Fact]
    public void AMapOfNoMapSize_IsBroken()
    {
        const string json = """{"formatVersion": 49, "name": "x", "width": 0, "height": 2, "terrain": []}""";

        Assert.Throws<FormatException>(() => MapFileSummary.Peek(Encoding.UTF8.GetBytes(json)));
    }

    private static MapFileSummary Summed(GameState state) =>
        MapFileSummary.Peek(Encoding.UTF8.GetBytes(MapSerializer.Serialize(MapConverter.ToDocument(state))))!;

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EternalWars.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("The repository root was not found.");
    }
}
