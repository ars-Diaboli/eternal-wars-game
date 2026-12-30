using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Battle;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// What a town layout shows besides its plots, as the town has it (the town screen plan's step 3, task 3, ADR-301; <see cref="TownScenery"/>):
/// <list type="bullet">
/// <item><b>Streets</b>: <c>Streets/Village</c>, <c>Streets/Town</c> and <c>Streets/City</c> appear as the settlement grows.
/// Their <c>House*</c> markers carry houses (metadata <c>size</c>, a <c>Vector3</c>), their <c>Banner*</c> markers a banner.</item>
/// <item><b>Banners</b> in the owner's colour (grey for a neutral town) with the faction's charge (ADR-211), and the garrison hero's banner, bigger
/// and with the charge of the hero's own town type, on the keep (TOWN-22): at the layout's <c>HeroBanner</c> marker, else on top of the town
/// hall's plot.</item>
/// </list>
/// A marker with children of its own is the layout's art and shows as it is. Everything is built when the layout loads and shown or hidden as the
/// town changes.
/// </summary>
internal sealed class TownDressing
{
    private readonly string _townType;
    private readonly SiegeLook _look;
    // House markers occupy a few metres each. Share the smaller exterior textures across the street.
    private readonly SceneryModels _houses;
    private readonly Dictionary<Settlement, Node3D> _streets = [];
    private readonly Marker3D? _heroMarker;
    private Color? _colour;
    private Node3D? _heroBanner;
    private (Core.Domain.Common.HeroId Hero, Core.Domain.Common.TownTypeId? Town, Color Colour, Aabb Keep)? _heroShown;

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
                }
            }
        }

        if (ridges is not null)
        {
            ridges.GetAwaiter().GetResult()(layout);
            TownCascades.Dress(layout, townType);
            ground?.Invoke(_houses);
        }

        _heroMarker = layout.FindChild("HeroBanner", recursive: true, owned: false) as Marker3D;
    }

    public TownFinishes Finishes { get; }
    public TownShadows Shadows { get; }

    /// <summary>
    /// Shows the town's <paramref name="scenery"/> with banners of <paramref name="colour"/>; <paramref name="keep"/> is the town hall's plot, whose
    /// top carries the garrison hero's banner when the layout has no <c>HeroBanner</c> marker.
    /// </summary>
    public void Show(TownScenery scenery, Color colour, TownPlot? keep)
    {
        var recolour = _colour != colour;
        _colour = colour;
        var charge = IconLibrary.Charge(_townType);
        foreach (var (step, group) in _streets)
        {
            group.Visible = scenery.Settlement >= step;
            if (recolour)
            {
                Dress(group, colour, charge);
            }
        }

        ShowHeroBanner(scenery, colour, keep);
    }

    /// <summary>Builds the street group's empty markers (once) and colours its banners.</summary>
    private void Dress(Node3D group, Color colour, Texture2D? charge)
    {
        foreach (var marker in group.FindChildren("*", nameof(Marker3D), recursive: true, owned: false).OfType<Marker3D>())
        {
            var name = marker.Name.ToString();
            if (name.StartsWith("Banner", StringComparison.Ordinal))
            {
                if (marker.GetNodeOrNull("Built") is { } old)
                {
                    marker.RemoveChild(old);
                    old.QueueFree();
                }
                else if (marker.GetChildCount() > 0)
                {
                    continue; // the layout's own banner
                }

                var banner = SceneryKit.Banner("Built", Vector3.Zero, colour, charge);
                if (marker.Position.Y > 0)
                {
                    // A borrowed roof may sit lower than the original marker.
                    banner.AddChild(SceneryKit.Box("Foot", Vector3.Down * marker.Position.Y,
                        new Vector3(.13f, marker.Position.Y, .13f), _look.Gate));
                }
                marker.AddChild(banner);
                continue;
            }

            if (marker.GetChildCount() > 0)
            {
                continue; // built already, or the layout's own art
            }

            if (name.StartsWith("House", StringComparison.Ordinal))
            {
                var size = (Vector3)marker.GetMeta("size", new Vector3(4, 3, 4));
                var (first, second) = Houses(_townType);
                var house = (name[^1] & 1) == 0 ? first : second;
                marker.AddChild(Residence(house, size) ?? SceneryKit.House(_look, Vector3.Zero, size));
            }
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

    /// <summary>The garrison hero's banner on the keep, or none.</summary>
    private void ShowHeroBanner(TownScenery scenery, Color colour, TownPlot? keep)
    {
        var flies = scenery.GarrisonHero is { } hero && (_heroMarker is not null || keep is { IsShown: true })
            ? (hero, scenery.GarrisonHeroTown, colour, keep?.ShownBounds ?? default)
            : ((Core.Domain.Common.HeroId, Core.Domain.Common.TownTypeId?, Color, Aabb)?)null;
        if (flies == _heroShown)
        {
            return; // nothing changed
        }

        _heroShown = flies;
        if (_heroBanner is not null)
        {
            _heroBanner.GetParent()?.RemoveChild(_heroBanner);
            _heroBanner.QueueFree();
            _heroBanner = null;
        }

        if (flies is null)
        {
            return;
        }

        var charge = IconLibrary.Charge(scenery.GarrisonHeroTown?.Value ?? _townType);
        _heroBanner = SceneryKit.Banner("GarrisonHeroBanner", Vector3.Zero, colour, charge, 1.8f);
        if (_heroMarker is not null)
        {
            _heroMarker.AddChild(_heroBanner);
        }
        else if (keep is not null)
        {
            var bounds = keep.ShownBounds;
            _heroBanner.Position = new Vector3(bounds.GetCenter().X, bounds.End.Y - 1.5f, bounds.GetCenter().Z);
            keep.Marker.AddChild(_heroBanner);
        }
    }
}
