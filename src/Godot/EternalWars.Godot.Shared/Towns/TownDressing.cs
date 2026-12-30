using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Battle;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// The town's streets fill with houses as its hall grows. The fort flies the owner's colours (ADR-844).
/// </summary>
internal sealed class TownDressing
{
    private readonly string _townType;
    private readonly SiegeLook _look;
    // House markers occupy a few metres each. Share the smaller exterior textures across the street.
    private readonly SceneryModels _houses;
    private readonly Dictionary<Settlement, Node3D> _streets = [];
    private ShaderMaterial? _cloth;

    private static (string, string) Houses(string town) => town switch
    {
        TownIds.Haven => ("hearth-cottage", "weaver-house"),
        TownIds.Sylvan => ("woodcutter-lodge", "dyer-cottage"),
        TownIds.Academy => ("alpine-home", "weaver-house"),
        TownIds.Necropolis => ("ivy-shell", "derelict-croft"),
        TownIds.Inferno => ("fire-damaged-inn", "charcoal-hut"),
        TownIds.Dungeon => ("corbel-huts", "charcoal-hut"),
        TownIds.Stronghold => ("clay-house", "turf-longhouse"),
        TownIds.SwampBestiary => ("reed-farmstead", "fisher-stilts"),
        _ => ("hearth-cottage", "weaver-house"),
    };

    // Hints only. Missing hints (including new scenery) still load normally.
    public static SceneryModels RequestScenery(string type)
    {
        string[] props = type switch
        {
            TownIds.Necropolis => ["forsaken_arch", "forsaken_graves", "deadtree_charred_oak", "deadtree_split_ash",
                "obstacle_leaning_graves", "obstacle_riven_tomb", "wild_curse_root"],
            TownIds.Sylvan => ["tree_eastern_hemlock", "tree_rowan", "tree_pedunculate_oak", "obstacle_old_root",
                "obstacle_moss_twins", "obstacle_fern_ledge", "wild_under_bracken", "wild_under_fern"],
            TownIds.SwampBestiary => ["tree_subalpine_fir", "tree_bald_cypress", "obstacle_weeping_willow",
                "obstacle_flooded_arch", "obstacle_cypress_knees", "obstacle_lily_shoal", "obstacle_swamp_arum", "tidal_arrowhead"],
            TownIds.Inferno => ["obstacle_basalt_fangs", "obstacle_basalt_pipes", "tor_caldera", "obstacle_volcanic_teeth",
                "regional_lava_flow", "obstacle_obsidian_scree", "cinder_vent", "wild_lava_skylight"],
            TownIds.Stronghold => ["obstacle_fortress_mesa", "obstacle_sandstone_wave", "obstacle_ochre_hoodoos",
                "obstacle_sandstone_steps", "dryland_pillars", "obstacle_desert_sage", "obstacle_yucca_bells", "dryland_plum"],
            TownIds.Dungeon => ["peak_cavern", "tor_cavern", "obstacle_basalt_pipes", "wild_fungi_inkcaps",
                "wild_fungi_antlers", "wild_fungi_trumpets"],
            TownIds.Haven or TownIds.Academy => ["tree_engelmann_spruce"],
            _ => [],
        };
        var houses = new SceneryModels(ModelTextureSets.Light);
        var (first, second) = Houses(type);
        houses.RequestTown(props.Concat(new[] { first, second, "faction-" + type }
            .Select(id => SceneryArt.Default.OfRow("scenery.hamlet." + id)?.Model).OfType<string>()));
        return houses;
    }

    public TownDressing(Node3D layout, string townType, bool landscape, SceneryModels houses)
    {
        _houses = houses;
        var approach = TownApproach.Prepare(layout, townType);
        var ridges = landscape ? TownRidges.Prepare(townType) : null;
        var ground = landscape ? TownGround.Prepare(layout, townType) : null;
        _townType = townType;
        Finishes = new TownFinishes(layout, townType);
        Shadows = new TownShadows(layout);
        _look = SiegeLook.Of(townType);
        TownWoodland.Dress(layout, townType, _houses);
        approach?.Invoke();
        // The fort plot carries all visible fortifications. Leave the town edges open (ADR-809).
        TownWilds.Dress(layout, townType, _houses);
        TownHollows.Dress(layout, townType, _houses);
        TownBadlands.Dress(layout, townType, _houses);
        if (layout.FindChild("Streets", recursive: true, owned: false) is Node3D streets)
        {
            foreach (var step in new[] { Settlement.Village, Settlement.Town, Settlement.City })
            {
                if (streets.GetNodeOrNull<Node3D>(step.ToString()) is { } group)
                {
                    _streets[step] = group;
                    Dress(group);
                }
            }
        }

        if (ridges is not null)
        {
            ridges.GetAwaiter().GetResult()(layout);
            TownCascades.Dress(layout, townType);
            ground?.Invoke(_houses);
        }
    }

    public TownFinishes Finishes { get; }
    public TownShadows Shadows { get; }

    public void FlyFlags(Node3D fort, int level)
    {
        _cloth ??= TownFlags.Cloth(_townType);
        TownFlags.Attach(fort, _townType, level, _cloth);
    }

    public void Show(Settlement settlement, Color colour)
    {
        _cloth?.SetShaderParameter("dye", colour);
        foreach (var (step, group) in _streets)
        {
            group.Visible = settlement >= step;
        }
    }

    private void Dress(Node3D group)
    {
        foreach (var marker in group.FindChildren("House*", nameof(Marker3D), recursive: true, owned: false).OfType<Marker3D>())
        {
            var name = marker.Name.ToString();
            if (marker.GetChildCount() > 0)
            {
                continue; // built already, or the layout's own art
            }

            var size = (Vector3)marker.GetMeta("size", new Vector3(4, 3, 4));
            var (first, second) = Houses(_townType);
            var house = (name[^1] & 1) == 0 ? first : second;
            marker.AddChild(Residence(house, size) ?? SceneryKit.House(_look, Vector3.Zero, size));
        }
    }

    /// <summary>A closed line at Capitol level becomes a cluster of the faction's homes.</summary>
    public Node3D Homes(Vector2 footprint) =>
        Residence("faction-" + _townType, new Vector3(footprint.X, 4.5f, footprint.Y)) ?? SceneryKit.Homes(_look, footprint);

    private Node3D? Residence(string row, Vector3 size)
    {
        if (SceneryArt.Default.OfRow("scenery.hamlet." + row) is not { } art || _houses.FindArt(art) is not { } model)
        {
            return null;
        }

        var bounds = model.Bounds;
        var fit = size / bounds.Size;
        var scale = Mathf.Min(fit.X, Mathf.Min(fit.Y, fit.Z));
        var centre = bounds.GetCenter();
        var foot = new Vector3(centre.X, art.Seat == ScenerySeat.Waterline ? 0 : bounds.Position.Y, centre.Z);
        var homes = new Node3D { Name = "Homes" };
        var place = new Transform3D(Basis.Identity.Scaled(Vector3.One * scale), -foot * scale);
        foreach (var (mesh, transform) in model.Parts)
        {
            // These are background buildings. Use the reviewed scenery indices and a single
            // shadow volume so fine roof trim doesn't get redrawn into every sun cascade.
            homes.AddChild(new MeshInstance3D
            {
                Mesh = mesh, MaterialOverride = model.Material, Transform = place * transform,
                LodBias = Mathf.Max(.001f, SceneryLod.BiasOf(mesh) * .35f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }

        var shadow = SceneryKit.Box("HouseShadow", Vector3.Zero, bounds.Size * scale * new Vector3(.66f, .60f, .68f), _look.Stone);
        shadow.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
        homes.AddChild(shadow);
        return homes;
    }
}
