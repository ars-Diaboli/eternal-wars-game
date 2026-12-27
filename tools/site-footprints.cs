#:property PublishAot=false
#:project ../src/Core/EternalWars.Core.Domain/EternalWars.Core.Domain.csproj

using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;

// Offline authoring aid. Read the actual catalog, never write back into data or maps.
const string source = "tools/site-footprints";
const string modelFolder = "src/Godot/EternalWars.Godot.Assets/models/objects";
var output = Path.GetFullPath(".shots/site-footprints");
var catalog = BuiltInMapObjects.All.Where(Include).OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToArray();
var models = catalog.SelectMany(d => Models(d).Select(m => m.file)).Distinct().ToArray();
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
if (args is ["--check", var path])
{
    try { Check(path, catalog, json); }
    catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException or UnauthorizedAccessException)
    {
        Console.Error.WriteLine(ex.Message);
        Environment.ExitCode = 1;
    }
    return;
}

if (args is not ([] or ["--godot", _] or ["--pack"]))
{
    throw new ArgumentException("Expected --godot <Godot .NET console path>, --pack or --check <export.json>.");
}

Directory.CreateDirectory(output);
var bounds = new Dictionary<string, (float Width, float Depth)>();
foreach (var file in models)
{
    using var stream = File.OpenRead(Path.Combine(modelFolder, file + ".glb"));
    using var reader = new BinaryReader(stream);
    if (reader.ReadUInt32() != 0x46546C67) throw new InvalidDataException($"Missing model data for {file}. Check Git LFS.");
    // The site exporter writes a single centred mesh. Fit every regional variant
    // with the game's own placement rules before passing it to Godot.
    stream.Position = 12;
    var length = reader.ReadInt32();
    if (reader.ReadUInt32() != 0x4E4F534A) throw new InvalidDataException($"Missing glTF JSON for {file}.");
    using var gltf = JsonDocument.Parse(reader.ReadBytes(length));
    var root = gltf.RootElement;
    var points = root.GetProperty("meshes")[0].GetProperty("primitives").EnumerateArray()
        .Select(p => root.GetProperty("accessors")[p.GetProperty("attributes").GetProperty("POSITION").GetInt32()]).ToList();
    float Span(int axis) => points.Max(p => p.GetProperty("max")[axis].GetSingle()) - points.Min(p => p.GetProperty("min")[axis].GetSingle());
    bounds[file] = (Span(0), Span(2));
}

var manifest = JsonSerializer.Serialize(new
{
    yardWidth = ResourceModelLayout.YardWidth,
    yardDepth = ResourceModelLayout.YardDepth,
    sites = catalog.Select(d => new
    {
        d.Id, d.Name, kind = d.Kind.ToString(), group = Group(d), removable = d.IsRemovable, d.Footprint.Rows, d.Becomes,
        d.CanMirror, d.CanRotate, legacyRows = BuiltInMapObjects.Legacy(d).Footprint.Rows,
        yard = d.Footprint == BuiltInMapObjects.MineFootprint,
        models = Models(d).Select(m => new
        {
            m.file, m.label,
            layout = BuildingLayout.Applies(d)
                ? BuildingLayout.Fit(d, bounds[m.file].Width, bounds[m.file].Depth, 0) : (BuildingLayout?)null
        })
    })
}, json);
var input = Path.Combine(output, "catalog.json");
var pictures = Path.Combine(output, "views.json");
if (args is ["--pack"])
{
    if (File.ReadAllText(input) != manifest) throw new InvalidDataException("Catalog changed. Render again.");
}
else
{
    File.WriteAllText(input, manifest);
    var before = File.GetLastWriteTimeUtc(pictures);
    var godot = args.Length == 2 ? args[1] : Environment.GetEnvironmentVariable("GODOT") ?? "godot";
    var start = new ProcessStartInfo(godot)
    {
        ArgumentList = { "--path", "src/Apps/EternalWars.Game", "--audio-driver", "Dummy",
            "--disable-vsync", "--resolution", "640x640", "--quit-after", (models.Length * 9 + 60).ToString(CultureInfo.InvariantCulture),
            "--script", Path.GetFullPath(source + "/render.gd"),
            "--", output }
    };
    using var render = Process.Start(start) ?? throw new InvalidOperationException("Could not start Godot.");
    render.WaitForExit();
    if (render.ExitCode != 0 || File.GetLastWriteTimeUtc(pictures) <= before)
        throw new InvalidDataException("Model rendering failed. Check the game imports.");
}

var refs = File.ReadAllText(pictures);
using (var views = JsonDocument.Parse(refs))
{
    foreach (var site in catalog)
    foreach (var (file, _) in Models(site))
    {
        var entry = views.RootElement.GetProperty(file);
        var count = site.CanRotate || site.CanMirror ? 8 : 4;
        if (entry.GetProperty("images").GetArrayLength() != count) throw new InvalidDataException($"Incomplete views for {file}.");
    }
}

string Read(string name) => File.ReadAllText(Path.Combine(source, name));
var html = Read("index.html").Replace("/* STYLE */", Read("style.css"))
    .Replace("/* LOGIC */", Read("layout.js")).Replace("/* APP */", Read("app.js"))
    .Replace("/* CATALOG */", manifest).Replace("/* VIEWS */", refs.Replace("<", "\\u003c"));
var page = Path.Combine(output, "index.html");
File.WriteAllText(page, html);
Console.WriteLine($"{catalog.Length} sites, {models.Length} models. Open {page}");

static bool Include(MapObjectDefinition site) =>
    site.Footprint.HasVisit && site.Kind is not (MapObjectKind.Dwelling or MapObjectKind.Monster);

static string Group(MapObjectDefinition site) => site.Kind switch
{
    MapObjectKind.ResourcePile => "Resource piles",
    MapObjectKind.Artifact => "Artifacts",
    MapObjectKind.TreasureChest or MapObjectKind.PandorasBox => "Chests & loot",
    MapObjectKind.Loot when site.IsRemovable => "Chests & loot",
    MapObjectKind.Prison or MapObjectKind.QuestGuard => "Guards & prisons",
    MapObjectKind.BorderPost when !site.Stays => "Guards & prisons",
    MapObjectKind.Mine or MapObjectKind.Deposit => "Mines & deposits",
    MapObjectKind.Town => "Towns",
    MapObjectKind.ResourceProvider => "Production",
    MapObjectKind.TwoWayGate or MapObjectKind.OneWayGateEntrance or MapObjectKind.OneWayGateExit or MapObjectKind.TownGate
        or MapObjectKind.Garrison or MapObjectKind.BorderPost or MapObjectKind.KeymasterTent or MapObjectKind.QuestGate
        or MapObjectKind.CombatPlace => "Gates & passages",
    MapObjectKind.MagiEye or MapObjectKind.MagiWindow or MapObjectKind.Sign or MapObjectKind.Observatory
        or MapObjectKind.Cartographer or MapObjectKind.Obelisk or MapObjectKind.AstrologersTower
        or MapObjectKind.DenOfThieves => "Information",
    MapObjectKind.CreatureBank => "Creature banks",
    MapObjectKind.Buff => "Blessings",
    MapObjectKind.SkillSchool or MapObjectKind.Training or MapObjectKind.Shrine or MapObjectKind.WitchHut => "Learning",
    MapObjectKind.Loot => "Persistent loot",
    _ => "Services & quests",
};

static IEnumerable<Model> Models(MapObjectDefinition site)
{
    var name = "object_" + site.Id.Replace('.', '_');
    if (site.ArtifactTier is { } tier)
    {
        yield return new(tier == ArtifactTier.Treasure ? "object_artifact_minor" : name, "Default");
        foreach (var art in ArtifactCatalog.Default.All.Where(a => a.Tier == tier).OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase))
            yield return new("object_artifact_" + art.Id.Value, art.Name);
        yield break;
    }
    yield return new(name, "Default");
    foreach (var style in RegionalArchitecture.Styles(site.Id))
    {
        var town = BuiltInMapObjects.PlayableTowns.Single(t => t.Value == style);
        yield return new(name + "_" + style, BuiltInMapObjects.TownName(town));
    }
}

static void Check(string path, MapObjectDefinition[] catalog, JsonSerializerOptions json)
{
    if (new FileInfo(path).Length > 4_000_000) throw new InvalidDataException("File too large for a footprint plan.");
    var plan = JsonSerializer.Deserialize<Plan>(File.ReadAllText(path), json);
    if (plan?.Version is 1 or 2)
    {
        catalog = [.. catalog.Select(BuiltInMapObjects.Legacy), BuiltInMapObjects.LegacyVerticalCombatPlace];
    }
    if (plan?.Version == 1) catalog = catalog.Where(site => !site.IsRemovable).ToArray();
    if (plan is not { Version: 1 or 2 or 3, Sites: not null } || plan.Sites.Length != catalog.Length)
        throw new InvalidDataException("Expected a complete version 1, 2 or 3 site footprint plan.");
    var proposals = new Dictionary<string, Proposal>(StringComparer.Ordinal);
    foreach (var item in plan.Sites)
    {
        if (item is not { Id.Length: > 0, Rows.Length: >= 1 and <= 16, Original: not null, Notes.Length: <= 2000 }
            || item.Rows.Any(row => row is not { Length: >= 1 and <= 16 }) || !proposals.TryAdd(item.Id, item))
            throw new InvalidDataException("Invalid or duplicate site entry.");
    }
    var changes = 0;
    foreach (var site in catalog)
    {
        if (!proposals.TryGetValue(site.Id, out var item) || !site.Footprint.Rows.SequenceEqual(item.Original))
            throw new InvalidDataException($"Missing or outdated site {site.Id}.");
        try { _ = new Footprint(item.Rows); }
        catch (FormatException error) { throw new InvalidDataException($"{site.Id} — {error.Message}", error); }
        if (!item.Rows.SequenceEqual(item.Original)) changes++;
        if (site.Becomes is { } id && proposals.TryGetValue(id, out var target) && !item.Rows.SequenceEqual(target.Rows))
            Console.WriteLine($"Review conversion from {site.Id} to {id}. Shapes differ.");
    }
    Console.WriteLine($"{catalog.Length} valid footprints, {changes} changed, {plan.Sites.Count(s => s.Reviewed)} reviewed.");
}

record Model(string file, string label);
record Plan(int Version, Proposal[] Sites);
record Proposal(string Id, string[] Original, string[] Rows, bool Reviewed, string Notes);
