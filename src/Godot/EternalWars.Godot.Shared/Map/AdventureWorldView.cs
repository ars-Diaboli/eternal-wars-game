using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The whole adventure map as seen through a <see cref="MapViewContext"/>: terrain + roads, ground clutter, objects and fog per
/// level (only the context's level is shown, with the other level's terrain faintly through its ground while the context ghosts it),
/// hero markers, and the path preview. Used by the game and the
/// editor; heroes appearing or leaving (editor placement, undo, defeat) get or lose their view automatically.
/// </summary>
public partial class AdventureWorldView : Node3D
{
    private readonly Dictionary<HeroId, HeroView> _heroes = [];
    private readonly List<Node3D> _levels = [];
    private readonly List<AdventureMapView> _grounds = [];
    private readonly List<GroundClutterView> _clutter = [];
    private readonly List<MapObjectsView> _objects = [];
    private MapViewContext _context = null!;

    public PathPreview PathPreview { get; } = new() { Name = "Path" };

    public void Bind(MapViewContext context)
    {
        _context = context;
        var state = context.State;
        for (var level = 0; level < state.Map.Levels; level++)
        {
            var root = new Node3D { Name = $"Level{level}" };
            AddChild(root);
            _levels.Add(root);

            var map = new AdventureMapView { Name = "Terrain" };
            root.AddChild(map);
            map.Bind(context, level);
            _grounds.Add(map);

            var clutter = new GroundClutterView { Name = "Clutter" };
            root.AddChild(clutter);
            clutter.Bind(context, level);
            _clutter.Add(clutter);

            var objects = new MapObjectsView { Name = "Objects" };
            root.AddChild(objects);
            objects.Bind(context, level);
            _objects.Add(objects);

            var fog = new FogView { Name = "Fog" };
            root.AddChild(fog);
            fog.Bind(context, level);
        }

        var grail = new GrailView { Name = "Grail" }; // the holes (and in the editor the buried Grail) on the shown level
        AddChild(grail);
        grail.Bind(context);
        AddChild(PathPreview);
        PathPreview.Bind(state.Map);
        foreach (var hero in state.Heroes)
        {
            AddHero(hero.Id);
        }

        this.SubscribeWhileInTree<HeroPlaced>(context.Events, e => AddHero(e.Hero));
        this.SubscribeWhileInTree<HeroRemoved>(context.Events, e => RemoveHero(e.Hero));
        this.SubscribeWhileInTree<HeroDefeated>(context.Events, e => RemoveHero(e.Hero));
        this.SubscribeWhileInTree<HeroDismissed>(context.Events, e => RemoveHero(e.Hero));
        this.SubscribeWhileInTree<HeroEnteredGarrison>(context.Events, e => RemoveHero(e.Hero));
        this.SubscribeWhileInTree<HeroLeftGarrison>(context.Events, e => AddHero(e.Hero));
        // A hero that joins the map in play (ADR-465): hired in a tavern, freed from a prison, given by a map event. AddHero skips one it has.
        this.SubscribeWhileInTree<HeroHired>(context.Events, e => AddHero(e.Hero));
        this.SubscribeWhileInTree<HeroFreed>(context.Events, e => AddHero(e.Hero));
        this.SubscribeWhileInTree<MapEventHeroGiven>(context.Events, e => AddHero(e.Hero));
        this.WhileInTree(
            () =>
            {
                context.LevelChanged += ShowLevel;
                context.GhostOtherLevelChanged += ShowLevel;
            },
            () =>
            {
                context.LevelChanged -= ShowLevel;
                context.GhostOtherLevelChanged -= ShowLevel;
            });
        ShowLevel();
    }

    /// <summary>The context's clock runs on the frame time, like the hero views' tweens.</summary>
    public override void _Process(double delta) => _context?.Advance(delta);

    public HeroView? HeroViewOf(HeroId hero) => _heroes.GetValueOrDefault(hero);

    /// <summary>How many pieces of ground clutter are drawn on every level (for the editor's timing).</summary>
    public int ClutterPieces => _clutter.Sum(c => c.PieceCount);

    /// <summary>How long building the ground clutter has taken on every level in all, in milliseconds (for the editor's timing).</summary>
    public double ClutterBuildMs => _clutter.Sum(c => c.BuildMs);

    /// <summary>
    /// How many objects the levels' object views drew again and kept as they were at their last change of viewer, summed (for the game's timing,
    /// ADR-472).
    /// </summary>
    public (int Redrawn, int Kept) LastObjectRebuild =>
        (_objects.Sum(o => o.LastRebuild.Redrawn), _objects.Sum(o => o.LastRebuild.Kept));

    /// <summary>How many batches the levels' object views draw with, summed (for the timing reports, ADR-521).</summary>
    public int ObjectBatches => _objects.Sum(o => o.BatchCount);

    /// <summary>Highlights one hero (or none).</summary>
    public void Select(HeroId? hero)
    {
        foreach (var (id, view) in _heroes)
        {
            view.Selected = id == hero;
        }
    }

    private void AddHero(HeroId id)
    {
        if (_heroes.ContainsKey(id) || _context.State.MapHero(id) is not { } hero)
        {
            return;
        }

        var view = new HeroView();
        AddChild(view);
        view.Bind(hero, _context);
        _heroes[id] = view;
    }

    private void RemoveHero(HeroId id)
    {
        if (_heroes.Remove(id, out var view))
        {
            view.QueueFree();
        }
    }

    private void ShowLevel()
    {
        for (var level = 0; level < _levels.Count; level++)
        {
            _levels[level].Visible = level == _context.Level;
            _grounds[level].Ghost(level == _context.Level && _context.GhostLevel is { } ghost ? _grounds[ghost].TerrainTexture : null);
        }
    }
}
