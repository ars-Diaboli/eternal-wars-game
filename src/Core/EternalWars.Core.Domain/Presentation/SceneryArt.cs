using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>What a nature model is (ADR-554): it decides how large it is drawn and whether it sways in the wind.</summary>
public enum SceneryRole
{
    /// <summary>A living tree.</summary>
    Tree,

    /// <summary>A leafless tree, standing or fallen.</summary>
    DeadTree,

    /// <summary>A shrub or small tree: bushes and a forest's undergrowth.</summary>
    Shrub,

    /// <summary>A rock, plant or relic about a tile across: its own scenery row.</summary>
    Obstacle,

    /// <summary>A plant or bit of litter a few hands across: the ground clutter, and a flower bed's flowers.</summary>
    Clutter,
}

/// <summary>Which ways a model may be turned (ADR-554).</summary>
public enum SceneryFacing
{
    /// <summary>Any way: it looks right from every side.</summary>
    Any,

    /// <summary>Within <see cref="SceneryDressing.FrontJitter"/> of the way it lies: it is made to be seen from its front (+Z).</summary>
    Front,
}

/// <summary>How a model stands on its tile (ADR-561).</summary>
public enum ScenerySeat
{
    /// <summary>Its lowest point on the ground (on water, where a wading thing stands).</summary>
    Ground,

    /// <summary>
    /// Its origin at the water's surface, what lies under it below the waterline (roots, stones, posts): made for shallow water. On dry ground
    /// its origin is on the ground, the rest hidden in it.
    /// </summary>
    Waterline,
}

/// <summary>
/// One model of the nature catalog (<c>src/Core/data/scenery-models.csv</c>, ADR-554): its file (<see cref="Model"/>, without the extension, in
/// <see cref="Folder"/>), its <see cref="Role"/>, the scenery row it is the model of (<see cref="Row"/>, an obstacle's), what it may stand for
/// in the pieces it does not own (<see cref="Dresses"/>: <c>tree</c>, <c>pine</c>, <c>dead-tree</c>, <c>bush</c>, <c>undergrowth</c>,
/// <c>accent</c>, <c>dead-accent</c>, <c>mushrooms</c>, <c>bones</c>, and the clutter's <c>tuft</c>, <c>flower</c>, <c>reed</c>, <c>litter</c>,
/// <c>pebbles</c>),
/// the grounds it suits (<see cref="Terrains"/>, always two or more; a row's model takes its row's), how it may be turned, how often it is
/// chosen among the models that fit (<see cref="Weight"/>), for a model drawn at a size of its own, how many tiles a metre of it is
/// (<see cref="Scale"/>: a large obstacle's footprint is its outline at that size; null: its role's size), and how it stands (<see cref="Seat"/>).
/// </summary>
public sealed record SceneryArtModel(
    string Model,
    SceneryRole Role,
    string? Row,
    IReadOnlySet<string> Dresses,
    IReadOnlyList<TerrainType> Terrains,
    SceneryFacing Facing,
    int Weight,
    string Notes,
    float? Scale = null,
    ScenerySeat Seat = ScenerySeat.Ground)
{
    /// <summary>The models folder it is in: <c>clutter</c> for the clutter, <c>nature</c> for the rest.</summary>
    public string Folder => Role == SceneryRole.Clutter ? "clutter" : "nature";

    /// <summary>Whether it bends in the wind (ADR-489): trees, shrubs and plants; not rocks, relics, logs, litter or stony clutter.</summary>
    public bool Sways => Role is SceneryRole.Tree or SceneryRole.Shrub
        || Model.StartsWith("wild_pine_", StringComparison.Ordinal)
        || Model is "wild_under_fern" or "wild_under_bracken" or "wild_under_stool"
        || Model is "farm_apple_tree" or "farm_cherry_tree" or "farm_wheat" or "farm_sunflowers"
        || Model is "cropland_bloom" or "cropland_pear" or "cropland_russet" or "cropland_split"
            or "cropland_shoots" or "cropland_rye" or "cropland_lodged"
        || (Role == SceneryRole.Clutter && !Dresses.Contains(SceneryArt.Litter) && !Dresses.Contains(SceneryArt.Pebbles));

    /// <summary>Uniform growth after fitting. Some freestanding trees dress obstacle rows.
    /// Leave deadwood and mixed rock, building and garden assemblies at their own fit.</summary>
    public float TreeGrowth => Role == SceneryRole.Tree
        || Model.StartsWith("wild_pine_", StringComparison.Ordinal)
        || Model is "farm_apple_tree" or "farm_cherry_tree" or "farm_orchard"
            or "cropland_bloom" or "cropland_pear" or "cropland_russet" or "cropland_split"
            or "obstacle_date_palm" or "obstacle_fan_palm" or "obstacle_joshua_fork"
            or "obstacle_thorn_matriarch" or "obstacle_gale_cedar" or "obstacle_flat_top"
            or "obstacle_salt_tamarisk" or "obstacle_wind_juniper" or "obstacle_flag_juniper"
            or "obstacle_weeping_willow" or "obstacle_curtain_willow" or "obstacle_willow_stool"
            or "obstacle_moss_matriarch" or "obstacle_red_mangrove" or "obstacle_stilt_thicket"
            or "obstacle_mangrove_islet" or "obstacle_bald_cypress" or "obstacle_copper_cypress"
            or "obstacle_strangler_fig" or "obstacle_knuckle_hornbeam" or "obstacle_mourning_broom"
            or "obstacle_pine_scour" or "obstacle_ember_copse" or "obstacle_birch_fan" or "obstacle_amber_larch"
        ? 1.1f : 1f;

    public bool Suits(TerrainType terrain) => Terrains.Contains(terrain);
}

/// <summary>
/// The nature catalog (<c>src/Core/data/scenery-models.csv</c>, ADR-554) in the <see cref="CsvTable"/> conventions:
/// <c>model, role, row, dresses, terrains, facing, weight, scale, seat, notes</c>. Every model is listed with the grounds it suits, never one ground alone, so
/// the map editor and the generator's maps draw each ground from a mix. Drawing only: nothing a rule, the AI or a save reads.
/// </summary>
public sealed class SceneryArt
{
    public const string ModelColumn = "model";
    public const string RoleColumn = "role";
    public const string RowColumn = "row";
    public const string DressesColumn = "dresses";
    public const string TerrainsColumn = "terrains";
    public const string FacingColumn = "facing";
    public const string WeightColumn = "weight";
    public const string ScaleColumn = "scale";
    public const string SeatColumn = "seat";
    public const string NotesColumn = "notes";

    /// <summary>What a living tree stands for.</summary>
    public const string Tree = "tree";

    /// <summary>A conifer: what a pine row prefers.</summary>
    public const string Pine = "pine";

    public const string DeadTree = "dead-tree";
    public const string Bush = "bush";
    public const string Undergrowth = "undergrowth";

    /// <summary>A log, stump or mossy stone at a living tree's foot.</summary>
    public const string Accent = "accent";

    /// <summary>A snag, stump or tangle at a dead tree's foot.</summary>
    public const string DeadAccent = "dead-accent";

    public const string Mushrooms = "mushrooms";
    public const string Bones = "bones";

    /// <summary>Ground clutter standing for a <see cref="ClutterKind.Tuft"/>.</summary>
    public const string Tuft = "tuft";

    /// <summary>Ground clutter standing for a <see cref="ClutterKind.Flower"/>, and a flower bed's flowers.</summary>
    public const string Flower = "flower";

    /// <summary>Ground clutter standing for a <see cref="ClutterKind.Reed"/>.</summary>
    public const string Reed = "reed";

    /// <summary>Ground clutter that lies still in the wind (leaves, twigs, logs, cones).</summary>
    public const string Litter = "litter";

    /// <summary>Ground clutter standing for a <see cref="ClutterKind.Pebbles"/>: stones of the grounds it suits (ADR-561).</summary>
    public const string Pebbles = "pebbles";

    /// <summary>The words a model may dress (a misspelt one would make a pool nobody asks for).</summary>
    public static IReadOnlySet<string> DressWords { get; } = new HashSet<string>(
        [Tree, Pine, DeadTree, Bush, Undergrowth, Accent, DeadAccent, Mushrooms, Bones, Tuft, Flower, Reed, Litter, Pebbles], StringComparer.Ordinal);

    public const string ResourceName = "EternalWars.SceneryModels.csv";

    /// <summary>The columns of the shipped table, in order.</summary>
    public static IReadOnlyList<string> Columns { get; } =
        [ModelColumn, RoleColumn, RowColumn, DressesColumn, TerrainsColumn, FacingColumn, WeightColumn, ScaleColumn, SeatColumn, NotesColumn];

    private static readonly Lazy<SceneryArt> Shipped = new(() => Parse(EmbeddedTable(), MapObjectCatalog.Default.OfKind(MapObjectKind.Scenery)));

    private readonly Dictionary<string, SceneryArtModel> _byRow = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Dress, TerrainType Terrain), SceneryArtModel[]> _dressing = [];
    private readonly Dictionary<string, SceneryArtModel[]> _anywhere = new(StringComparer.Ordinal);

    private SceneryArt(IReadOnlyList<SceneryArtModel> models)
    {
        Models = models;
        foreach (var model in models.Where(m => m.Row is not null))
        {
            _byRow[model.Row!] = model;
        }

        // Every pool is worked out here, once: the map's views dress pieces on the thread pool, so the lookups only read.
        foreach (var dress in models.SelectMany(m => m.Dresses).Distinct(StringComparer.Ordinal))
        {
            _anywhere[dress] = [.. models.Where(m => m.Dresses.Contains(dress))];
            foreach (var terrain in Enum.GetValues<TerrainType>())
            {
                _dressing[(dress, terrain)] = [.. _anywhere[dress].Where(m => m.Suits(terrain))];
            }
        }
    }

    /// <summary>The shipped catalog, its rows' models given their rows' terrains from the shipped scenery table.</summary>
    public static SceneryArt Default => Shipped.Value;

    /// <summary>Every model, in the table's order.</summary>
    public IReadOnlyList<SceneryArtModel> Models { get; }

    /// <summary>The model of a scenery row (an obstacle's), or null when the row has none of its own.</summary>
    public SceneryArtModel? OfRow(string rowId) => _byRow.GetValueOrDefault(rowId);

    /// <summary>The models that may stand for <paramref name="dress"/> on <paramref name="terrain"/>, in the table's order (none: an empty list).</summary>
    public IReadOnlyList<SceneryArtModel> Dressing(string dress, TerrainType terrain) =>
        _dressing.TryGetValue((dress, terrain), out var models) ? models : [];

    /// <summary>Every model that may stand for <paramref name="dress"/>, whatever its ground: what a piece on a ground none suits draws from.</summary>
    public IReadOnlyList<SceneryArtModel> Dressing(string dress) => _anywhere.TryGetValue(dress, out var models) ? models : [];

    /// <summary>Text of the embedded catalog (what the build shipped).</summary>
    public static string EmbeddedTable()
    {
        using var stream = typeof(SceneryArt).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException($"The nature catalog '{ResourceName}' is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>
    /// Reads the catalog. A row's model takes its row's terrains from <paramref name="scenery"/> (and fails when the row is not there); every
    /// other model lists its own.
    /// </summary>
    public static SceneryArt Parse(string text, IEnumerable<MapObjectDefinition> scenery)
    {
        var rows = scenery.ToDictionary(d => d.Id, StringComparer.Ordinal);
        var models = CsvTable.Parse(text, "Scenery models", [ModelColumn, RoleColumn, TerrainsColumn])
            .Read(row => row.Text(ModelColumn) is { Length: > 0 } ? Read(row, rows) : null)
            .OfType<SceneryArtModel>()
            .ToList();
        var twice = models.GroupBy(m => m.Model, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (twice is not null)
        {
            throw new FormatException($"The model '{twice.Key}' is listed twice.");
        }

        return new SceneryArt(models);
    }

    private static SceneryArtModel Read(CsvTable.Row row, Dictionary<string, MapObjectDefinition> rows)
    {
        var role = row.Text(RoleColumn) switch
        {
            "tree" => SceneryRole.Tree,
            "deadtree" => SceneryRole.DeadTree,
            "shrub" => SceneryRole.Shrub,
            "obstacle" => SceneryRole.Obstacle,
            "clutter" => SceneryRole.Clutter,
            var other => throw row.Error(RoleColumn, $"'{other}' is not a role (tree, deadtree, shrub, obstacle, clutter)"),
        };
        var rowId = row.Optional(RowColumn);
        IReadOnlyList<TerrainType> terrains;
        if (rowId is not null)
        {
            terrains = rows.TryGetValue(rowId, out var definition)
                ? definition.Terrains
                : throw row.Error(RowColumn, $"'{rowId}' is not a scenery row");
        }
        else
        {
            terrains = [.. row.List(TerrainsColumn).Select(t => Enum.TryParse<TerrainType>(t.Replace("-", "", StringComparison.Ordinal), ignoreCase: true, out var terrain)
                ? terrain
                : throw row.Error(TerrainsColumn, $"'{t}' is not a terrain"))];
        }

        if (terrains.Count < 2)
        {
            throw row.Error(TerrainsColumn, "a model suits two grounds or more (ADR-554)");
        }

        var facing = row.Optional(FacingColumn) switch
        {
            null or "any" => SceneryFacing.Any,
            "front" => SceneryFacing.Front,
            var other => throw row.Error(FacingColumn, $"'{other}' is not a facing (any, front)"),
        };
        var weight = row.Optional(WeightColumn) is null ? 10 : row.Int(WeightColumn);
        if (weight <= 0)
        {
            throw row.Error(WeightColumn, "a weight is above 0");
        }

        float? scale = null;
        if (row.Optional(ScaleColumn) is { } scaleText)
        {
            scale = float.TryParse(scaleText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var value) && value > 0
                ? value
                : throw row.Error(ScaleColumn, $"'{scaleText}' is not a size above 0");
        }

        var seat = row.Optional(SeatColumn) switch
        {
            null or "ground" => ScenerySeat.Ground,
            "waterline" => ScenerySeat.Waterline,
            var other => throw row.Error(SeatColumn, $"'{other}' is not a seat (ground, waterline)"),
        };

        var dresses = row.List(DressesColumn).ToHashSet(StringComparer.Ordinal);
        if (dresses.FirstOrDefault(d => !DressWords.Contains(d)) is { } unknown)
        {
            throw row.Error(DressesColumn, $"'{unknown}' is not a dress word ({string.Join(", ", DressWords)})");
        }

        if (role == SceneryRole.Clutter && !dresses.Overlaps([Tuft, Flower, Reed, Litter, Pebbles]))
        {
            throw row.Error(DressesColumn, "a clutter model dresses tuft, flower, reed, litter or pebbles");
        }

        if (role == SceneryRole.Clutter && seat != ScenerySeat.Ground)
        {
            throw row.Error(SeatColumn, "a clutter model stands on the ground");
        }

        return new SceneryArtModel(
            row.Text(ModelColumn),
            role,
            rowId,
            dresses,
            terrains,
            facing,
            weight,
            row.Optional(NotesColumn) ?? "",
            scale,
            seat);
    }
}
