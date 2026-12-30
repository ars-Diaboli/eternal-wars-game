using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Art;

/// <summary>One skinned rider and mount, facing +X. Each instance has its own idle and pennant colour.</summary>
internal static class MountedHero
{
    private static ShaderMaterial? _paint;

    internal static Node3D? Create(GameState state, Hero hero, Color colour, bool combat, bool travel = false)
    {
        var source = Scene(state, hero, combat ? "combat" : travel ? "travel" : "lod0");
        if (source is null) return null;

        var actor = source.Instantiate<Node3D>();
        // Keep Godot's scene cache warm only as long as a rider of this kind is present.
        actor.SetMeta("mounted_source", source);
        var mesh = MeshOf(actor);
        mesh.MaterialOverride = _paint ??= Paint();
        FigureMesh.Side(mesh, colour);

        var player = PlayerOf(actor);
        player.GetAnimation("Idle").LoopMode = Animation.LoopModeEnum.Linear;
        player.GetAnimation("Move").LoopMode = Animation.LoopModeEnum.Linear;
        player.Autoplay = "Idle";
        player.SpeedScale = .9f + .02f * (hero.Id.Value % 11);
        actor.VisibilityChanged += () => player.Active = actor.IsVisibleInTree();
        return actor;
    }

    internal static MeshInstance3D MeshOf(Node3D actor) =>
        (MeshInstance3D)actor.FindChildren("*", nameof(MeshInstance3D), owned: false).Single();

    internal static AnimationPlayer PlayerOf(Node3D actor) =>
        (AnimationPlayer)actor.FindChildren("*", nameof(AnimationPlayer), owned: false).Single();

    /// <summary>All map tiers share bind poses and bone indices. Keep the active animation during a zoom.</summary>
    internal static Mesh? CloseMesh(GameState state, Hero hero, bool middle = false)
    {
        var actor = Scene(state, hero, middle ? "lod1" : "lod0")?.Instantiate<Node3D>();
        if (actor is null) return null;
        try
        {
            return MeshOf(actor).Mesh;
        }
        finally
        {
            actor.Free();
        }
    }

    private static PackedScene? Scene(GameState state, Hero hero, string tier)
    {
        var roster = state.HeroRoster;
        var town = ProgressionService.TownOf(state, hero);
        if (town is null && hero.PortraitHero is { } portrait && roster.Contains(portrait))
            town = roster.Get(portrait).Town;
        if (town is null && state.HasPlayer(hero.Owner)) town = state.GetPlayer(hero.Owner).StartTown;
        var faction = town?.Value ?? TownIds.Haven;
        var type = faction switch
        {
            TownIds.Conflux => "magic",
            TownIds.DragonUtopia => "might",
            _ => hero.Class == HeroClass.Mage ? "magic" : "might",
        };
        var figure = roster.FigureOf(hero) == HeroFigure.Female ? "female" : "male";
        var path = $"res://shared/scenes/mounted-heroes/{tier}/{faction}-{type}-{figure}.glb";
        return ResourceLoader.Exists(path) ? GD.Load<PackedScene>(path) : null;
    }

    private static ShaderMaterial Paint()
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/mounted_hero.gdshader") };
        material.SetShaderParameter("grain", GD.Load<Texture2D>("res://shared/textures/mounted_hero_grain.png"));
        material.SetShaderParameter("relief", GD.Load<Texture2D>("res://shared/textures/mounted_hero_normal.png"));
        return material;
    }
}
