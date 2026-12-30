#:property PublishAot=false
#:project ../src/Core/EternalWars.Core.Data/EternalWars.Core.Data.csproj
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;

// Offline, engine-independent footprint and screen-space audit. Run from the repository root.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const string root = "src/Godot/EternalWars.Godot.Assets/models";
const string baseline = "docs/papers/geometry-2026-12-19.csv";
const string tuning = "tools/geometry-budgets.json";
if (args is ["--self-test"])
{
    _ = CellBudgets.Read(tuning);
    Tests.Run();
    return 0;
}
if (args is not ([] or ["--report" or "--review", _] or ["--review", _, _]))
{
    Console.Error.WriteLine("dotnet run --file tools/geometry-audit.cs -- [--report output.csv | --review output.csv [budgets.json] | --self-test]");
    return 2;
}

var review = args is ["--review", ..];
var profile = args.Length == 3 ? args[2] : tuning;
var trial = review ? CellBudgets.Read(profile) : null;
var plans = new Dictionary<string, CellPlan>(StringComparer.Ordinal);
var rows = new List<Result>();
var copies = 0;
var placements = new Placements();
var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories)
    .Where(f => f.EndsWith(".glb", StringComparison.OrdinalIgnoreCase)).Order(StringComparer.Ordinal);
foreach (var file in files)
{
    var path = Path.GetRelativePath(root, file).Replace('\\', '/');
    if (path.Contains("/256/"))
    {
        if (!File.ReadAllBytes(file).AsSpan().SequenceEqual(File.ReadAllBytes(root + "/" + path.Replace("/256/", "/"))))
            throw new InvalidDataException($"Light copy differs from full model: {path}. Run model-textures.py.");
        copies++;
        continue;
    }
    foreach (var mesh in Geometry.Read(file))
    {
        var key = path + (mesh.Part is null ? "" : "#" + mesh.Part);
        // Keep intake at the smallest nominal projection. The cell trial can bind at a different placement.
        var samples = placements.For(path, mesh).Select(p => Result.Measure(key, mesh, p, review))
            .OrderBy(r => r.Side).ThenBy(r => r.Use, StringComparer.Ordinal).ToArray();
        rows.Add(samples.First());
        if (trial != null && CellBudgets.Includes(samples[0].Group)) plans.Add(key, trial.Strictest(samples));
    }
}

var baked = rows.Where(r => r.Group == "cover").Select(r => r.Use).ToHashSet();
if (baked.Count == 0 || rows.DistinctBy(r => r.Key).Count() != rows.Count)
    throw new InvalidDataException("Missing models or ground cover pack. Check Git LFS.");
var required = SceneryArt.Default.Models.Where(p => p.Role == SceneryRole.Clutter).Select(p => p.Model)
    .Union(rows.Where(r => r.Group == "source").Select(r => r.Use));
foreach (var plant in required.Except(baked))
    throw new InvalidDataException($"Missing {plant} from ground_cover.glb. Run ground-cover.py.");
Console.WriteLine($"{rows.Count} meshes, {copies} identical light copies, {rows.Count(r => r.Over)} over cap.");
// ADR-763: keep reviewed exceptions visible as overages. Never edit the legacy inventory.
var approvals = JsonSerializer.Deserialize<GeometryApproval[]>(File.ReadAllText("tools/geometry-exceptions.json"))
    ?? throw new InvalidDataException("Expected a list of geometry exceptions.");
var approved = new Dictionary<string, int>(StringComparer.Ordinal);
var byKey = rows.ToDictionary(r => r.Key, StringComparer.Ordinal);
var errors = 0;
// ADR-824. The map uses skinned scenes. The older portrait reliefs in
// models/creatures are separate assets and retain their static intake checks.
var guardsChecked = 0;
var combatChecked = 0;
foreach (var creature in CreatureCatalog.Default.All)
{
    var id = creature.Id.Value;
    var file = id.Replace('.', '/') + ".glb";
    var scenes = Path.Combine(root, "../scenes/battle");
    CheckSkin(Path.Combine(scenes, file), 10000);
    guardsChecked++;
    var combat = Path.Combine(scenes, "detail", file);
    CheckSkin(combat, creature.Size switch
    {
        CreatureSize.Small => 300000, CreatureSize.Medium => 400000, CreatureSize.Large => 500000,
        _ => throw new InvalidDataException(id)
    });
    combatChecked++;
}
Console.WriteLine($"Checked {guardsChecked} skinned guards and {combatChecked} dedicated combat meshes.");

// ADR-852. Check the installed scenes by roster slot, including faction variants
// that share a single class. A missing file must not silently fall back in play.
var riders = HeroCatalog.Default.All.Select(hero =>
{
    var role = hero.Town.Value switch
    {
        TownIds.Conflux => "magic",
        TownIds.DragonUtopia => "might",
        _ => hero.Class == HeroClass.Mage ? "magic" : "might",
    };
    var figure = hero.Figure == HeroFigure.Female ? "female" : "male";
    return $"{hero.Town.Value}-{role}-{figure}.glb";
}).ToHashSet(StringComparer.Ordinal);
foreach (var (tier, cap) in new[] { ("travel", 10_000), ("lod1", 35_000), ("lod0", 100_000), ("combat", 250_000) })
{
    var folder = Path.Combine(root, "../scenes/mounted-heroes", tier);
    if (!riders.SetEquals(Directory.EnumerateFiles(folder, "*.glb").Select(f => Path.GetFileName(f))))
        throw new InvalidDataException($"Mounted hero roster mismatch in {folder}");
    foreach (var file in riders) CheckSkin(Path.Combine(folder, file), cap);
}
Console.WriteLine($"Checked {riders.Count} mounted heroes at travel, intermediate, close and combat detail.");

void CheckSkin(string path, int cap)
{
    var count = Geometry.Read(path, skinned: true).Single().Indices.Length / 3;
    if (count > 0 && count <= cap) return;
    Console.Error.WriteLine($"{path}: {count} triangles outside 1–{cap}.");
    errors++;
}

foreach (var town in rows.Where(r => r.Pose.Town != null).GroupBy(r => r.Pose.Town!.Name))
{
    var used = TownView.PlotTriangles(town);
    Console.WriteLine($"{town.Key}: {used:N0} plot triangles, {TownView.Reserved:N0} reserved, {TownView.Limit:N0} town budget.");
    if (TownView.Fits(used)) continue;
    Console.Error.WriteLine($"{town.Key}: plot models exceed the town budget after reserving two buildings.");
    errors++;
}
foreach (var entry in approvals)
{
    if (string.IsNullOrWhiteSpace(entry.Model) || !byKey.TryGetValue(entry.Model, out var row) || !entry.Matches(row)
        || !File.Exists(Path.Combine("docs/papers", entry.Evidence))
        || !entry.MatchesBytes(File.ReadAllBytes(Path.Combine(root, row.Key))) || !approved.TryAdd(row.Key, entry.Maximum))
    {
        Console.Error.WriteLine($"Invalid, stale or duplicate geometry exception for {entry.Model}. Check the model, cap, count, hash and review.");
        errors++;
        continue;
    }
    Console.WriteLine($"Reviewed exception: {row.Key}, {row.Triangles} triangles (cap {row.Cap}). {entry.Reason} See {entry.Evidence}.");
}
if (args is ["--report" or "--review", var report, ..])
{
    var destination = Path.GetFullPath(report);
    if (destination.StartsWith(Path.GetFullPath("docs/papers/geometry-"), StringComparison.OrdinalIgnoreCase)
        || destination.Equals(Path.GetFullPath(tuning), StringComparison.OrdinalIgnoreCase)
        || destination.Equals(Path.GetFullPath(profile), StringComparison.OrdinalIgnoreCase))
        throw new ArgumentException("Write the new report under .shots. Keep the survey and profiles intact.");
    using var output = new StreamWriter(report);
    output.WriteLine(review ? Result.ReviewHeader : Result.Header);
    foreach (var row in rows.OrderByDescending(r => r.Over).ThenByDescending(r => r.Travel.Tiny).ThenBy(r => r.Key, StringComparer.Ordinal))
        output.WriteLine(review ? row.ReviewCsv(plans.GetValueOrDefault(row.Key), approved.GetValueOrDefault(row.Key)) : row.Csv());
    if (!review) return 0;
    var runtime = rows.Where(r => r.Cap > 0 && r.Pose.Town == null).ToArray();
    Console.WriteLine($"Travel review of {runtime.Length} runtime meshes at 15 m, 1440p. " +
        $"{runtime.Count(r => r.Over && r.Triangles <= r.PlayCap)} existing overages would fit the projected band. " +
        $"{runtime.Count(r => r.Flag2)} flagged at 2 px², {runtime.Count(r => r.Flag1)} at 1 px².");
    var compared = runtime.Where(r => plans.ContainsKey(r.Key)).ToArray();
    bool AbovePlan(Result r) => plans[r.Key].Over(r.Triangles);
    var method = trial!.TrianglesPerBlock is int perBlock
        ? $"{perBlock} triangles per {trial.BlockHeight}-high block"
        : $"{trial.TrianglesPerCell} triangles per cell";
    if (trial.FullRateLayers is int limit)
        method += $", {trial.TrianglesPerUpperBlock} per block above layer {limit} in each cell";
    Console.WriteLine($"Provisional budgets ({method}) for {compared.Length} meshes excluding guards and artifacts: " +
        $"{compared.Count(AbovePlan)} above trial budgets, {compared.Count(r => r.Over)} above current limits, " +
        $"{compared.Count(r => r.Over && !AbovePlan(r))} newly within budget, " +
        $"{compared.Count(r => !r.Over && AbovePlan(r))} newly over. Intake unchanged.");
}

// The dated report is read-only debt. Never regenerate it to admit an asset.
var legacy = File.ReadLines(baseline).Skip(1).Select(line => line.Split(','))
    .ToDictionary(c => c[0], c => (Triangles: int.Parse(c[3], CultureInfo.InvariantCulture), Cap: int.Parse(c[4], CultureInfo.InvariantCulture)));
foreach (var row in rows.Where(r => r.Over))
{
    var old = legacy.GetValueOrDefault(row.Key);
    if (approved.ContainsKey(row.Key) || Budget.Accept(row.Triangles, row.Cap, old.Triangles, old.Cap)) continue;
    Console.Error.WriteLine($"{row.Key} at {row.Side:F1}px: {row.Triangles} triangles exceeds {row.Cap} (previous {old.Triangles}).");
    errors++;
}
return errors == 0 ? 0 : 1;

record GeometryApproval(string Model, string Group, int Cap, int Maximum, string Sha256, string Reason, string Evidence)
{
    public bool Matches(Result row) =>
        Group is "pickup" or "artifact" or "guard" or "site" or "mine" or "town"
        && row.Key == Model && row.Group == Group && row.Cap == Cap && row.Over && row.Triangles <= Maximum
        && !string.IsNullOrWhiteSpace(Reason) && !string.IsNullOrWhiteSpace(Evidence)
        && Path.GetFileName(Evidence) == Evidence && Evidence.EndsWith(".md", StringComparison.Ordinal);

    public bool MatchesBytes(ReadOnlySpan<byte> model) =>
        Convert.ToHexStringLower(SHA256.HashData(model)) == Sha256;
}

// Planning only. These values never participate in Budget.Accept or model-specific approvals.
record CellPlan(string Group, string Use, int Cells, float Height, bool Tall, int Cap, int? Layers = null)
{
    public int? Blocks => checked(Cells * Layers);
    public bool Over(int triangles) => Cap > 0 && triangles > Cap;
}

// Support saved flat-cell trials for comparisons. A profile uses either layers or a tall bonus.
record CellBudgets(int InteractablePercent, int CoverPercent, int? TrianglesPerBlock = null, double? BlockHeight = null,
    int? TrianglesPerCell = null, float? TallHeight = null, int? TallPercent = null,
    int? FullRateLayers = null, int? TrianglesPerUpperBlock = null)
{
    // Out-of-scope families retain their usual intake checks and have blank trial columns.
    public static bool Includes(string group) => group is not ("guard" or "artifact" or "source" or "town-screen");

    public static CellBudgets Read(string path)
    {
        var values = JsonSerializer.Deserialize<CellBudgets>(File.ReadAllText(path), new JsonSerializerOptions
        {
            UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        });
        if (values is null || !values.Valid)
            throw new InvalidDataException($"Expected positive role percentages and either block or flat-cell settings in {path}. " +
                "For a second block rate supply both FullRateLayers and TrianglesPerUpperBlock.");
        return values;
    }

    public bool Valid => InteractablePercent > 0 && CoverPercent > 0 &&
        (this is { TrianglesPerBlock: > 0, BlockHeight: > 0 and <= double.MaxValue,
                   TrianglesPerCell: null, TallHeight: null, TallPercent: null }
            ? (FullRateLayers, TrianglesPerUpperBlock) is (null, null) or (> 0, > 0)
            : this is { TrianglesPerBlock: null, BlockHeight: null, TrianglesPerCell: > 0,
                        TallHeight: > 0 and <= float.MaxValue, TallPercent: > 0,
                        FullRateLayers: null, TrianglesPerUpperBlock: null });

    private long PerCell(int layers)
    {
        // The first layers repeat in every footprint cell, even on wide models.
        var lower = Math.Min(layers, FullRateLayers ?? layers);
        return checked((long)lower * TrianglesPerBlock!.Value + (long)(layers - lower) * TrianglesPerUpperBlock.GetValueOrDefault());
    }

    // Samples already follow the intake order, so ties use the smallest projection.
    public CellPlan Strictest(IEnumerable<Result> samples) =>
        samples.Select(r => Estimate(r.Pose, r.FittedHeight)).MinBy(p => p.Cap)!;

    public CellPlan Estimate(Pose pose, float height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pose.Cells);
        if (!float.IsFinite(height) || height < 0) throw new ArgumentOutOfRangeException(nameof(height));
        var percent = pose.Group switch
        {
            "cover" => CoverPercent,
            "tree" or "deadtree" or "shrub" or "obstacle" or "scenery" => 100,
            "pickup" or "site" or "town" or "mine" => InteractablePercent,
            _ => throw new InvalidDataException($"Choose a geometry role for {pose.Group}."),
        };
        // Charge every occupied cell for each started layer, including the first for a flat patch.
        int? layers = BlockHeight is double step ? checked((int)Math.Max(1, Math.Ceiling(height / step))) : null;
        var tall = layers is null && pose.Group != "cover" && height >= TallHeight;
        var cap = layers is int count
            ? checked((int)(PerCell(count) * pose.Cells * percent / 100))
            : checked((int)((long)TrianglesPerCell!.Value * pose.Cells * percent * (tall ? TallPercent!.Value : 100) / 10000));
        if (cap == 0) throw new InvalidDataException("A runtime cell budget must allow at least one triangle.");
        return new(pose.Group, pose.Use, pose.Cells, height, tall, cap, layers);
    }
}

static class Budget
{
    // Equivalent side of the projected bounding rectangle at travel zoom, in pixels.
    public static int Cap(double pixels, string group)
    {
        var max = pixels switch
        {
            < 12 => 256, < 20 => 640, < 32 => 1500, < 48 => 3000,
            < 72 => 6000, < 110 => 10000, < 160 => 14000, _ => 20000,
        };
        return group switch
        {
            "cover" => Math.Min(999, max),
            "source" => 0, // Unbudgeted bake input. Check the named meshes in ground_cover.glb instead.
            "mine" => Math.Min(10000, max),
            "site" => Math.Min(12000, max),
            "town-screen" when pixels >= 72 => pixels switch
            {
                < 110 => 24_000, < 160 => 36_000, _ => TownView.LargestModel,
            },
            _ => max,
        };
    }

    public static bool Accept(int count, int cap, int previous, int oldCap) =>
        count <= cap || (oldCap > 0 && previous > oldCap && cap >= oldCap && count <= previous);
}

record Pose(string Group, string Use, Vector3 Scale, float Yaw = 0, float Lift = 0, int Cells = 1, TownView? Town = null)
{
    // Choose the reference camera by gameplay role before fitting the model into a size band.
    public (int Width, int Height) Target => Group switch
    {
        "tree" or "deadtree" or "shrub" or "cover" or "obstacle" or "scenery" or "source" => (1920, 1080),
        "guard" or "artifact" or "pickup" or "site" or "town" or "mine" or "town-screen" => (2560, 1440),
        _ => throw new InvalidDataException($"Choose a geometry reference resolution for {Group}."),
    };
}

class Placements
{
    private readonly Dictionary<string, MapObjectDefinition> objects = BuiltInMapObjects.All.ToDictionary(o => o.Id.Replace('.', '_'));
    private readonly Dictionary<string, CreatureDefinition> guards = CreatureCatalog.Default.All.ToDictionary(c => "guard_" + c.Id.Value.Replace('.', '_'));
    private readonly Dictionary<string, SceneryArtModel> plants = SceneryArt.Default.Models.ToDictionary(p => p.Model);
    private readonly Dictionary<string, List<(string Name, MapObjectDefinition? Site, SceneryArtModel? Art)>> uses = [];

    public Placements()
    {
        var oldArena = BuiltInMapObjects.LegacyVerticalCombatPlace;
        objects.Add(oldArena.Id.Replace('.', '_'), oldArena);
        foreach (var town in RegionalArchitecture.NeutralTownArt())
            objects.Add(town.Id.Replace('.', '_'), town);
        foreach (var (style, site) in RegionalArchitecture.VariantsOf(objects[BuiltInMapObjects.Dwelling]))
            objects.Add($"dwelling_{style}", site);
        foreach (var art in plants.Values.Where(a => a.Role != SceneryRole.Clutter))
            Add(art.Model, art.Row == null ? null : objects[art.Row.Replace('.', '_')], art);
        foreach (var variant in SceneryVariants.All)
            Add(variant.Model, variant.Definition, null);
        foreach (var size in new[] { "small", "medium", "large", "huge" })
        foreach (var family in SceneryFamilies.All)
        {
            var name = $"scenery_rock_{size}_{family}";
            if (RockArt.For(name) != null) Add(name, objects[$"scenery_rock_{size}"], null);
        }
    }

    private void Add(string name, MapObjectDefinition? site, SceneryArtModel? art)
    {
        var mesh = WallArt.For(name) != null ? WallArt.Segment :
            ScreeArt.For(name)?.Mesh ?? TerrainArt.For(name)?.Mesh ?? RockArt.For(name)?.Mesh ?? name;
        if (!uses.TryGetValue(mesh, out var variants)) uses.Add(mesh, variants = []);
        variants.Add((name, site, art));
    }

    // Nominal, level ground. Mirror SceneryModels.BaseScale, SceneryModel.Place,
    // MapObjectsView.MonsterLook and GroundClutterView.Place. No placement jitter.
    public IEnumerable<Pose> For(string path, Geometry mesh)
    {
        var name = mesh.Part ?? Path.GetFileNameWithoutExtension(path);
        var size = mesh.Size;
        switch (path.Split('/')[0])
        {
            case "towns":
                yield return TownView.Read(path);
                break;
            case "clutter":
            case "ground_cover.glb":
                var art = plants.GetValueOrDefault(name);
                var scale = art?.Scale ?? (art == null ? 1.25f : 1.6f);
                var span = new Vector2(size.X, size.Z).Length();
                yield return new(mesh.Part == null ? "source" : "cover", name, new(Math.Min(1.05f * scale, .88f / Math.Max(.01f, span))));
                break;
            case "creatures":
                var guard = guards[name];
                var normal = guard.Size switch { CreatureSize.Large => 1.2f, CreatureSize.Medium => 1.05f, _ => .9f };
                var target = Math.Clamp(1.04f / Math.Max(.01f, size.Y), normal, 1.36f);
                yield return new("guard", name, new((normal + target) / 2), Lift: guard.IsFlying ? .15f : 0);
                break;
            case "objects":
                var id = name["object_".Length..];
                if (id.StartsWith("artifact_", StringComparison.Ordinal)) id = "artifact_minor";
                else if (!objects.ContainsKey(id) && id.Contains('_')) id = id[..id.LastIndexOf('_')];
                yield return ObjectPose(name, objects[id], size);
                break;
            case "scenery" when name == WallArt.Segment:
                yield return new("scenery", name, Vector3.One);
                break;
            case "scenery" when name == "scenery_fossil":
                foreach (var piece in plants.Values.Where(p => ScreeArt.For(p.Model)?.Mesh == name))
                {
                    var fit = ScreeArt.For(piece.Model)!;
                    yield return new("source", piece.Model, new Vector3(fit.Width, fit.Height, fit.Depth) / size *
                        1.05f * (piece.Scale ?? 1.6f), fit.Degrees);
                }
                break;
            case "nature":
            case "scenery":
                if (!uses.TryGetValue(name, out var variants))
                    throw new InvalidDataException($"No placement for {path}. Add the catalog binding before intake.");
                foreach (var (variant, site, model) in variants)
                {
                    var scree = MaterialCatalog.Default.For(variant) == null && variant != ScreeArt.Shared ? ScreeArt.For(variant) : null;
                    var fit = Vector3.One;
                    var yaw = scree?.Degrees ?? TerrainArt.For(variant)?.Degrees ?? RockArt.For(variant)?.Degrees ?? 0;
                    var rotation = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180);
                    var bounds = Vector3.Abs(Vector3.Transform(Vector3.UnitX * size.X, rotation)) +
                                 Vector3.Abs(Vector3.Transform(Vector3.UnitZ * size.Z, rotation)) + Vector3.UnitY * size.Y;
                    if (scree != null)
                    {
                        fit = new Vector3(scree.Width, scree.Height, scree.Depth) / bounds;
                        bounds *= fit;
                    }
                    var tiles = site is null ? 1 : Math.Max(site.Footprint.Width, site.Footprint.Height);
                    var width = Math.Max(.01f, Math.Max(bounds.X, bounds.Z));
                    if (model != null)
                    {
                        var factor = model.Scale ?? model.Role switch
                        {
                            SceneryRole.Tree or SceneryRole.DeadTree => Math.Min(.1f, Math.Min(1.9f / Math.Max(.01f, bounds.Y),
                                (model.Row == null ? 1.5f : tiles * .95f) / width)),
                            SceneryRole.Shrub => Math.Min(.32f, .95f / width),
                            _ => Math.Min(.5f, tiles * 1.05f / width),
                        };
                        if (model.Role != SceneryRole.Shrub) factor *= 1.18f * model.TreeGrowth;
                        yield return new(model.Role.ToString().ToLowerInvariant(), variant, fit * factor, yaw,
                            Cells: site?.Footprint.OccupiedCells.Count ?? 1);
                    }
                    else
                    {
                        var fp = site!.Footprint;
                        var factor = Math.Min(1, Math.Min(fp.Width / bounds.X, fp.Height / bounds.Z));
                        if (site.Id.StartsWith("scenery.mountain.", StringComparison.Ordinal)) fit.Y *= .52f;
                        yield return new("scenery", variant, fit * factor, yaw, Cells: fp.OccupiedCells.Count);
                    }
                }
                break;
            default: throw new InvalidDataException($"Register the camera and placement for {path}");
        }
    }

    private static Pose ObjectPose(string name, MapObjectDefinition site, Vector3 size)
    {
        var fp = site.Footprint;
        var scale = MapObjectScale.AfterFit(site);
        if (BuildingLayout.Applies(site))
        {
            var layout = BuildingLayout.Fit(site, size.X, size.Z, 9);
            return new(site.Town.HasValue ? "town" : "site", name, new Vector3(layout.StretchX, 1, layout.StretchZ) * (layout.Scale * scale), -layout.Degrees,
                Cells: fp.OccupiedCells.Count);
        }
        var mine = fp == BuiltInMapObjects.MineFootprint;
        var lumber = site.Id == MapObjectScale.LumberPileId;
        var degrees = mine ? 15 : site.Kind == MapObjectKind.ResourcePile ? (lumber ? -37.5f : 37.5f) : 0;
        var plan = mine ? new Vector3(Math.Min(1, ResourceModelLayout.YardWidth / size.X), 1,
            Math.Min(1, ResourceModelLayout.YardDepth / size.Z)) : Vector3.One;
        size *= plan;
        var (s, c) = MathF.SinCos(MathF.Abs(degrees) * MathF.PI / 180);
        var factor = Math.Min(1, Math.Min(fp.Width / (size.X * c + size.Z * s), fp.Height / (size.X * s + size.Z * c)));
        factor *= scale;
        // Both normal and compact mine layouts use the same yard, with a different visit cell.
        var cells = mine ? Math.Min(fp.OccupiedCells.Count, BuiltInMapObjects.CompactMineFootprint.OccupiedCells.Count)
                         : fp.OccupiedCells.Count;
        return new(mine ? "mine" : site.ArtifactTier.HasValue ? "artifact" : "pickup", name, plan * factor, -degrees,
            site.ArtifactTier.HasValue ? .13f : 0, cells);
    }
}

// TownPlot anchors GLBs directly at their markers. Mirror TownLayout and TownCamera,
// keeping these meshes separate from the adventure map's miniature town exteriors.
record TownView(string Name, Matrix4x4 Marker, Matrix4x4 View, Vector3 Pivot, float Fov)
{
    public const long Limit = TownSceneBudget.Triangles;
    public const int LargestModel = 48_000;
    public const int Reserved = 2 * LargestModel;
    public static bool Fits(long plotTriangles) => plotTriangles <= Limit - Reserved;

    // Only one level of a building can stand at a time. Include every plot, even optional ones.
    public static long PlotTriangles(IEnumerable<Result> town) =>
        town.GroupBy(r => r.Use).Sum(plot => (long)plot.Max(r => r.Triangles));

    public static Pose Read(string path)
    {
        var file = Regex.Match(path, @"^towns/([^/]+)/([^/]+)_([1-9]\d*)\.glb$");
        if (!file.Success) throw new InvalidDataException($"Expected towns/<town>/<plot>_<level>.glb: {path}");
        var name = file.Groups[1].Value;
        var plot = file.Groups[2].Value;
        var scene = File.ReadAllText($"src/Godot/EternalWars.Godot.Assets/scenes/towns/{name}.tscn");
        // The layout profile has a root Camera and direct plot markers under Town.
        var nodes = Regex.Matches(scene, """(?m)^\[node name="([^"]+)" type="(\w+)"(?: parent="([^"]+)")?[^\]]*\]([^\[]*)""");
        var camera = nodes.Single(n => n.Groups[1].Value == "Camera" && n.Groups[2].Value == "Camera3D" && n.Groups[3].Value == ".");
        var town = nodes.Single(n => n.Groups[1].Value == "Town" && n.Groups[3].Value == ".");
        var root = Transform(nodes.Single(n => !n.Groups[3].Success));
        var parent = Transform(town) * root;
        var markers = nodes.Where(n => n.Groups[1].Value.StartsWith(TownOverview.PlotNodePrefix, StringComparison.Ordinal))
            .ToDictionary(n => n.Groups[1].Value, n => n.Groups[2].Value == "Marker3D" && n.Groups[3].Value == "Town"
                ? Transform(n) * parent : throw new InvalidDataException($"Unsupported plot hierarchy in {name}."));
        var fov = float.Parse(Regex.Match(camera.Groups[4].Value, @"(?m)^fov = ([\d.]+)").Groups[1].Value, CultureInfo.InvariantCulture);
        if (!markers.TryGetValue(TownOverview.PlotNode(plot), out var marker)
            || !Matrix4x4.Invert(Transform(camera) * root, out var view) || fov is <= 0 or >= 180)
            throw new InvalidDataException($"Missing plot or invalid camera for {path}.");
        var pivot = markers.Values.Aggregate(Vector3.Zero, (sum, m) => sum + m.Translation) / markers.Count;
        return new("town-screen", plot, Vector3.One, Town: new(name, marker, view, pivot, fov));

        static Matrix4x4 Transform(Match node)
        {
            var body = node.Groups[4].Value;
            if (!Regex.IsMatch(body, @"(?m)^(transform|position|rotation|quaternion|scale|basis) = ")) return Matrix4x4.Identity;
            var values = Regex.Match(body, @"(?m)^transform = Transform3D\(([^)]+)\)").Groups[1].Value.Split(',');
            if (values.Length != 12) throw new InvalidDataException($"Expected Transform3D for {node.Groups[1]}.");
            var m = Array.ConvertAll(values, v => float.Parse(v, CultureInfo.InvariantCulture));
            // Godot serializes basis rows then origin. Numerics multiplies row vectors.
            return new(m[0], m[3], m[6], 0, m[1], m[4], m[7], 0, m[2], m[5], m[8], 0, m[9], m[10], m[11], 1);
        }
    }

    public Sample Project(Geometry mesh, int height, float lens = 1, float scale = .75f)
    {
        var screen = new Vector2[mesh.Points.Length];
        var focal = .5f * height / (MathF.Tan(Fov * MathF.PI / 360) * lens);
        return Sample.Measure(screen, mesh.Indices, scale, 25, yaw =>
        {
            // Rotate the world oppositely about the plot centroid, leaving the camera fixed.
            var transform = Marker * Matrix4x4.CreateRotationY(-yaw * MathF.PI / 180, Pivot) * View;
            for (var i = 0; i < screen.Length; i++)
            {
                var p = Vector3.Transform(mesh.Points[i], transform);
                if (p.Z >= 0) throw new InvalidDataException($"Model crosses {Name} camera.");
                screen[i] = new Vector2(p.X, p.Y) * (focal / -p.Z);
            }
        });
    }
}

// The shipped static profile is flat. Fail closed if intake starts using transforms,
// instanced nodes, compressed/sparse attributes or another topology.
record Geometry(string? Part, Vector3[] Points, int[] Indices, int Surfaces)
{
    public Vector3 Min { get; } = Points.Aggregate(Vector3.Min);
    public Vector3 Max { get; } = Points.Aggregate(Vector3.Max);
    public Vector3 Size => Max - Min;

    public static IEnumerable<Geometry> Read(string path, bool skinned = false)
    {
        var pack = Path.GetFileName(path) == "ground_cover.glb";
        using var file = new BinaryReader(File.OpenRead(path));
        if (file.ReadUInt32() != 0x46546C67 || file.ReadUInt32() != 2 || file.ReadUInt32() != file.BaseStream.Length)
            throw new InvalidDataException($"Invalid GLB: {path}. Fetch Git LFS content.");
        byte[] Chunk(uint type)
        {
            var length = file.ReadInt32();
            if (file.ReadUInt32() != type || length < 0 || length > file.BaseStream.Length - file.BaseStream.Position)
                throw new InvalidDataException(path);
            return file.ReadBytes(length);
        }
        using var doc = JsonDocument.Parse(Chunk(0x4E4F534A));
        var binary = Chunk(0x004E4942);
        var root = doc.RootElement;
        var nodes = root.GetProperty("nodes").EnumerateArray()
            .Where(n => !skinned || n.TryGetProperty("mesh", out _)).ToArray();
        var meshes = root.GetProperty("meshes");
        if ((!pack && nodes.Length != 1) || nodes.Length != meshes.GetArrayLength()
            || root.TryGetProperty("extensionsRequired", out _))
            throw new InvalidDataException($"Unsupported mesh layout: {path}");
        var seen = new HashSet<int>();
        foreach (var node in nodes)
        {
            var id = node.GetProperty("mesh").GetInt32();
            if (skinned && node.GetProperty("skin").GetInt32() != 0)
                throw new InvalidDataException($"Expected one skin: {path}");
            if (!seen.Add(id) || node.EnumerateObject().Any(p => p.Name is not ("mesh" or "name" or "extras")
                && !(skinned && p.Name == "skin")))
                throw new InvalidDataException($"Flatten transformed meshes before intake: {path}");
            var parts = meshes[id].GetProperty("primitives");
            var points = new List<Vector3>();
            var indices = new List<int>();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("mode", out var mode) && mode.GetInt32() != 4)
                    throw new InvalidDataException($"Expected triangles: {path}");
                var start = points.Count;
                var pos = Accessor(part.GetProperty("attributes").GetProperty("POSITION"), true);
                for (var i = 0; i < pos.Count; i++)
                {
                    var offset = pos.Offset + i * pos.Stride;
                    var point = new Vector3(BitConverter.ToSingle(binary, offset), BitConverter.ToSingle(binary, offset + 4),
                        BitConverter.ToSingle(binary, offset + 8));
                    if (!float.IsFinite(point.LengthSquared())) throw new InvalidDataException(path);
                    points.Add(point);
                }
                if (part.TryGetProperty("indices", out var index))
                {
                    var src = Accessor(index, false);
                    for (var i = 0; i < src.Count; i++)
                    {
                        var offset = src.Offset + i * src.Stride;
                        var value = src.Bytes switch
                        {
                            1 => binary[offset], 2 => BitConverter.ToUInt16(binary, offset), _ => BitConverter.ToInt32(binary, offset),
                        };
                        if (value < 0 || value >= pos.Count) throw new InvalidDataException(path);
                        indices.Add(start + value);
                    }
                }
                else indices.AddRange(Enumerable.Range(start, pos.Count));
                if (indices.Count % 3 != 0) throw new InvalidDataException(path);
            }
            if (indices.Count == 0) throw new InvalidDataException(path);
            yield return new(pack ? node.GetProperty("name").GetString() : null, [.. points], [.. indices], parts.GetArrayLength());
        }

        (int Count, int Offset, int Stride, int Bytes) Accessor(JsonElement index, bool position)
        {
            var a = root.GetProperty("accessors")[index.GetInt32()];
            var view = root.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            var bytes = (position, a.GetProperty("componentType").GetInt32()) switch
            {
                (true, 5126) => 12, (false, 5121) => 1, (false, 5123) => 2, (false, 5125) => 4,
                _ => throw new InvalidDataException(path),
            };
            if (a.GetProperty("type").GetString() != (position ? "VEC3" : "SCALAR") || a.TryGetProperty("sparse", out _)
                || view.GetProperty("buffer").GetInt32() != 0) throw new InvalidDataException(path);
            var count = a.GetProperty("count").GetInt32();
            var stride = view.TryGetProperty("byteStride", out var spacing) ? spacing.GetInt32() : bytes;
            var length = view.GetProperty("byteLength").GetInt32();
            var start = Offset(view);
            var offset = Offset(a);
            if (count < 1 || stride < bytes || start < 0 || offset < 0 || start + (long)length > binary.Length
                || offset + (count - 1L) * stride + bytes > length)
                throw new InvalidDataException($"Accessor extends outside its buffer view: {path}");
            return (count, start + offset, stride, bytes);
        }
        static int Offset(JsonElement block) => block.TryGetProperty("byteOffset", out var value) ? value.GetInt32() : 0;
    }
}

record Sample(double Side, double Tiny, double Subpixel, double ScaledTiny)
{
    public static Sample Project(Vector3[] points, int[] indices, float distance, Pose pose, bool playCamera = false)
    {
        // Keep the 6–40 m intake calibration separate from the 7–28 m game camera.
        var tilt = (30 - (playCamera ? (distance - 7) * 15 / 21 : (distance - 6) * 15 / 34)) * MathF.PI / 180;
        var (sin, cos) = MathF.SinCos(tilt);
        var focal = .5f * (playCamera ? 1440 : pose.Target.Height) / MathF.Tan(75 * MathF.PI / 360);
        var scale = playCamera ? .5f : .75f;
        var screen = new Vector2[points.Length];
        return Measure(screen, indices, scale, 45, yaw =>
        {
            var turn = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180);
            if (pose.Group == "guard")
            {
                // guard_idle.gdshader turns the local portrait toward the camera before placing it.
                turn = Matrix4x4.CreateRotationX(tilt - MathF.PI / 2 + .24f)
                    * Matrix4x4.CreateRotationY(.31f * yaw * MathF.PI / 180);
            }
            for (var i = 0; i < points.Length; i++)
            {
                var p = Vector3.Transform(points[i], turn);
                p.Y += pose.Lift;
                var depth = distance - p.Y * cos - p.Z * sin;
                if (depth <= 0) throw new InvalidDataException("Model crosses camera. Check placement.");
                screen[i] = new Vector2(p.X, p.Y * sin - p.Z * cos) * (focal / depth);
            }
        });
    }

    public static Sample Measure(Vector2[] screen, int[] indices, float scale, int turn, Action<int> project)
    {
        double side = 0;
        int tiny = 0, subpixel = 0, low = 0;
        foreach (var yaw in new[] { -turn, 0, turn })
        {
            project(yaw);
            var min = new Vector2(float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity);
            for (var i = 0; i < indices.Length; i += 3)
            {
                var a = screen[indices[i]];
                var b = screen[indices[i + 1]];
                var c = screen[indices[i + 2]];
                min = Vector2.Min(min, Vector2.Min(a, Vector2.Min(b, c)));
                max = Vector2.Max(max, Vector2.Max(a, Vector2.Max(b, c)));
                var area = Area(a, b, c);
                if (area < 2) tiny++;
                if (area < 1) subpixel++;
                if (area * scale * scale < 2) low++;
            }
            side += Math.Sqrt((max.X - min.X) * (max.Y - min.Y));
        }
        return new(side / 3, tiny / 3d, subpixel / 3d, low / 3d);
    }

    public static float Area(Vector2 a, Vector2 b, Vector2 c) =>
        .5f * MathF.Abs((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X));
}

record Result(string Key, Pose Pose, int Triangles, int Surfaces, float FittedHeight, Sample Travel, Sample Close, Sample Far)
{
    public string Group => Pose.Group;
    public string Use => Pose.Use;
    public double Side => Travel.Side;
    public int Cap => Budget.Cap(Side, Group);
    public bool Over => Cap > 0 && Triangles > Cap;
    public Sample? Play { get; init; }
    private Sample Review => Play ?? throw new InvalidOperationException("Missing travel sample.");
    public int PlayCap => Budget.Cap(Review.Side, Group);
    public bool Flag2 => Review.Tiny >= .9 * Triangles;
    public bool Flag1 => Review.Subpixel >= .9 * Triangles;

    public static Result Measure(string key, Geometry mesh, Pose pose, bool review = false)
    {
        if (pose.Town is { } town)
        {
            // Town view has two steps closer, with no zoom out beyond the hero shot.
            var height = pose.Target.Height;
            var shot = town.Project(mesh, height);
            return new(key, pose, mesh.Indices.Length / 3, mesh.Surfaces, mesh.Size.Y,
                shot, town.Project(mesh, height, lens: .56f), shot)
            {
                Play = review ? town.Project(mesh, height, scale: .5f) : null,
            };
        }
        var centre = pose.Group == "guard" ? Vector3.Zero : mesh.Min + mesh.Size * new Vector3(.5f, 0, .5f);
        var turn = Matrix4x4.CreateRotationY(pose.Yaw * MathF.PI / 180);
        var points = mesh.Points.Select(p => Vector3.Transform(p - centre, turn) * pose.Scale).ToArray();
        return new(key, pose, mesh.Indices.Length / 3, mesh.Surfaces, mesh.Size.Y * pose.Scale.Y,
            Sample.Project(points, mesh.Indices, 16, pose),
            Sample.Project(points, mesh.Indices, 6, pose), Sample.Project(points, mesh.Indices, 40, pose))
        {
            Play = review ? Sample.Project(points, mesh.Indices, 15, pose, playCamera: true) : null,
        };
    }

    public const string ReviewHeader = "model,group,placement,triangles,cap,over,side_px,play_side_px,play_band_cap,play_under_2_pct,play_under_1_pct,play_720_under_2_pct,flag_2,flag_1,exception_limit,cell_group,cell_placement,cells,fitted_height,tall,cell_cap,cell_over,layers,blocks";
    public string ReviewCsv(CellPlan? plan, int exceptionLimit = 0) =>
        $"{Key},{Group},{Use},{Triangles},{Cap},{(Over ? 1 : 0)},{Side:F2},{Review.Side:F2},{PlayCap}," +
        $"{100*Review.Tiny/Triangles:F2},{100*Review.Subpixel/Triangles:F2},{100*Review.ScaledTiny/Triangles:F2}," +
        $"{(Flag2 ? 1 : 0)},{(Flag1 ? 1 : 0)},{exceptionLimit}," +
        (plan is null ? ",,,,,,,," :
            $"{plan.Group},{plan.Use},{plan.Cells},{plan.Height:R},{(plan.Tall ? 1 : 0)},{plan.Cap},{(plan.Over(Triangles) ? 1 : 0)},{plan.Layers},{plan.Blocks}");

    public const string Header = "model,group,placement,triangles,cap,over,side_px,under_2_count,under_2_pct,under_1_pct,low_under_2_pct,close_under_2_pct,far_under_2_pct,surfaces,scale_x,scale_y,scale_z,yaw,lift,width,height";
    public string Csv() =>
        $"{Key},{Group},{Use},{Triangles},{Cap},{(Over ? 1 : 0)},{Side:F2},{Travel.Tiny:F1},{100*Travel.Tiny/Triangles:F2}," +
        $"{100*Travel.Subpixel/Triangles:F2},{100*Travel.ScaledTiny/Triangles:F2},{100*Close.Tiny/Triangles:F2},{100*Far.Tiny/Triangles:F2},{Surfaces}," +
        $"{Pose.Scale.X:G7},{Pose.Scale.Y:G7},{Pose.Scale.Z:G7},{Pose.Yaw:G7},{Pose.Lift:G7},{Pose.Target.Width},{Pose.Target.Height}";
}

static class Tests
{
    public static void Run()
    {
        static void Check(bool condition)
        {
            if (!condition) throw new InvalidOperationException("Geometry self-test failed");
        }
        Check(Sample.Area(Vector2.Zero, new(0, 2), new(2, 0)) == 2);
        Check(Budget.Cap(11.99, "guard") == 256 && Budget.Cap(12, "guard") == 640);
        Check(Budget.Cap(90, "cover") == 999 && Budget.Cap(200, "town") == 20000);
        Check(!Budget.Accept(641, 640, 0, 0) && Budget.Accept(640, 640, 0, 0));
        Check(Budget.Accept(950, 640, 1000, 640) && !Budget.Accept(1001, 640, 1000, 640));
        Check(!Budget.Accept(950, 256, 1000, 640) && !Budget.Accept(950, 640, 1000, 0));
        Check(Budget.Cap(180, "site") == 12000 && Budget.Cap(140, "mine") == 10000);
        foreach (var group in new[] { "cover", "tree", "deadtree", "shrub", "obstacle", "scenery", "source" })
            Check(new Pose(group, "test", Vector3.One).Target == (1920, 1080));
        foreach (var group in new[] { "town", "artifact", "guard", "mine", "pickup", "site" })
            Check(new Pose(group, "test", Vector3.One).Target == (2560, 1440));
        // The same triangle straddles the 2 px² threshold at the two travel resolutions.
        var m = new Geometry(null, [Vector3.Zero, new(.04f, 0, 0), new(0, 0, .04f)], [0, 1, 2], 1);
        var r = Result.Measure("test", m, new("cover", "test", Vector3.One));
        Check(r.Close.Tiny == 0 && r.Travel.Tiny == 1 && r.Far.Subpixel == 1);
        var reward = Result.Measure("test", m, new("artifact", "test", Vector3.One));
        Check(reward.Travel.Tiny == 0 && reward.Travel.ScaledTiny == 1 && Math.Abs(reward.Side / r.Side - 4d / 3) < 1e-5);
        var review = Result.Measure("test", m, r.Pose, review: true);
        var peer = Result.Measure("test", m, reward.Pose, review: true);
        Check(review.Csv() == r.Csv() && review.Cap == r.Cap && r.Play is null);
        Check(review.Play == peer.Play && review.Play is { Tiny: 0, ScaledTiny: 1 });
        var flagged = review with { Triangles = 1000, Play = new Sample(72, 900, 899, 999) };
        Check(flagged.Flag2 && !flagged.Flag1 && flagged.PlayCap == 999 && flagged.Cap == 256);
        // An exception leaves the raw cap and density flags intact, even on a reviewed model.
        var pickup = flagged with { Pose = new("pickup", "test", Vector3.One) };
        var approval = new GeometryApproval("test", "pickup", 256, 1000,
            Convert.ToHexStringLower(SHA256.HashData("original"u8)), "Silhouette", "test.md");
        Check(approval.Matches(pickup) && pickup.Over && pickup.Flag2);
        Check(approval.MatchesBytes("original"u8) && !approval.MatchesBytes("replacement"u8));
        Check(!approval.Matches(pickup with { Key = "other" }));
        Check(!approval.Matches(pickup with { Triangles = 1001 }));
        Check(!approval.Matches(pickup with { Triangles = 256 }));
        Check(!(approval with { Cap = 640 }).Matches(pickup));
        Check(!(approval with { Group = "cover" }).Matches(flagged));
        Check(!(approval with { Reason = "" }).Matches(pickup));
        Check(!(approval with { Evidence = "../other.md" }).Matches(pickup));
        var larger = Result.Measure("test", m, new("cover", "test", new(2)));
        Check(larger.Travel.Tiny == 0 && larger.Side > r.Side);

        // Use a fixed test profile so editing the trial settings doesn't require changing tests.
        var trial = new CellBudgets(150, 100, TrianglesPerBlock: 1000, BlockHeight: .25,
            FullRateLayers: 8, TrianglesPerUpperBlock: 500);
        CellPlan Plan(string group, int cells, float height) =>
            trial.Estimate(new(group, "test", Vector3.One, Cells: cells), height);
        Check(trial.Valid && !(trial with { TallPercent = 133 }).Valid && !(trial with { BlockHeight = 0 }).Valid);
        Check(!(trial with { FullRateLayers = null }).Valid && !(trial with { TrianglesPerUpperBlock = null }).Valid);
        Check(!(trial with { FullRateLayers = 0 }).Valid && !(trial with { TrianglesPerUpperBlock = -1 }).Valid);
        Check(Plan("cover", 1, .2f) is { Blocks: 1, Cap: 1000 });
        Check(Plan("tree", 1, 2f).Cap == 8000 && Plan("tree", 1, MathF.BitIncrement(2f)).Cap == 8500);
        Check(Plan("tree", 1, 2.5f) is { Tall: false, Blocks: 10, Cap: 9000 });
        Check(Plan("obstacle", 2, 2.5f) is { Layers: 10, Blocks: 20, Cap: 18000 });
        Check(Plan("site", 2, 2.5f).Cap == 27000 && Plan("site", 1, 2.25f).Cap == 12750);
        var uniform = trial with { FullRateLayers = null, TrianglesPerUpperBlock = null };
        Check(uniform.Valid && uniform.Estimate(new("tree", "test", Vector3.One), 2.5f).Cap == 10000);
        Check(Plan("pickup", 1, .25f).Cap == 1500 && Plan("pickup", 1, MathF.BitIncrement(.25f)).Cap == 3000);
        Check(Plan("scenery", 6, 1.5f) is { Layers: 6, Blocks: 36, Cap: 36000 });
        Check(Plan("site", 6, 1.5f).Cap == 54000 && Plan("town", 45, 4).Cap == 810000);
        var flat = new CellBudgets(133, 20, TrianglesPerCell: 6000, TallHeight: 2.05f, TallPercent: 133);
        Check(flat.Valid && !(flat with { FullRateLayers = 8, TrianglesPerUpperBlock = 500 }).Valid);
        Check(flat.Estimate(new("site", "test", Vector3.One, Cells: 6), 2.05f)
            is { Tall: true, Blocks: null, Cap: 63680 });
        Check(CellBudgets.Includes("pickup") && !CellBudgets.Includes("guard")
            && !CellBudgets.Includes("artifact") && !CellBudgets.Includes("source"));
        var skipped = peer.ReviewCsv(null).Split(',');
        Check(skipped.Length == Result.ReviewHeader.Split(',').Length && skipped[^9..].All(string.IsNullOrEmpty));
        var placements = new Placements();
        var building = new Geometry(null, [Vector3.Zero, new(1, 4, 0), new(0, 0, 1)], [0, 1, 2], 1);
        var tree = Result.Measure("test", building, new("tree", "test", new(.4f), Lift: 2));
        Check(trial.Strictest([tree]).Layers == 7 && tree.FittedHeight == 1.6f);
        var yard = placements.For("objects/object_mine_gold.glb", building).Single();
        Check(yard.Cells == 6 && trial.Estimate(yard, 1).Cap == 36000);
        Check(placements.For("objects/object_town_haven.glb", building).Single().Cells == 45);
        Check(placements.For("objects/object_dwelling_haven_radiant-spirit.glb", building).Single().Cells == 6);
        Check(placements.For("objects/object_dwelling_haven_archer.glb", building).Single().Cells == 4);
        var hall = placements.For("towns/haven/town-hall_1.glb", building).Single();
        Check(hall.Group == "town-screen" && hall.Target == (2560, 1440) && !CellBudgets.Includes(hall.Group));
        Check(hall.Use == "town-hall" && hall.Town!.Name == "haven");
        var plot = Result.Measure("test", building, hall, review: true);
        Check(plot.Far == plot.Travel && plot.Play!.Side == plot.Side && Math.Abs(plot.Close.Side * .56 - plot.Side) < .001);
        Check(TownView.PlotTriangles([plot, plot with { Triangles = 10 }, plot with { Pose = hall with { Use = "fort" } }]) == 11);
        Check(TownView.Fits(3_904_000) && !TownView.Fits(3_904_001));
        Check(Budget.Cap(71.99, hall.Group) == 6000 && Budget.Cap(72, hall.Group) == 24_000);
        Check(Budget.Cap(109.99, hall.Group) == 24_000 && Budget.Cap(110, hall.Group) == 36_000);
        Check(Budget.Cap(159.99, hall.Group) == 36_000 && Budget.Cap(160, hall.Group) == 48_000);
        // A metre square at 10 m spans 72 px at 90° vertical FOV. The right edge recedes or
        // approaches by sin(25°) metres on the two turns around its offset lower left corner.
        var probe = new TownView("test", Matrix4x4.CreateTranslation(2, 0, 0),
            Matrix4x4.CreateTranslation(-2, 0, -10), new(2, 0, 0), 90);
        var triangle = new Geometry(null, [Vector3.Zero, Vector3.UnitX, Vector3.UnitY], [0, 1, 2], 1);
        Check(Math.Abs(probe.Project(triangle, 1440).Side - 69.72674) < .001);
        var wide = r with { Pose = r.Pose with { Cells = 2 } };
        Check(trial.Strictest([wide, larger]).Cells == 1);
        var plan = trial.Strictest([flagged]);
        Check(flagged.Over && !plan.Over(flagged.Triangles) && plan.Over(1001) && !plan.Over(1000));
        Check(review.ReviewCsv(plan).Split(',').Length == Result.ReviewHeader.Split(',').Length);
        Check((trial with { TrianglesPerBlock = 750 }).Strictest([flagged]).Over(flagged.Triangles));
        Check(flagged.Cap == 256 && approval.Matches(pickup));
        Console.WriteLine("Geometry checks passed.");
    }
}
