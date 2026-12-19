using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Placeholder hero: a rider in its owner's colour (<see cref="PlaceholderFigure.Hero"/>: a warrior's helmet, lance and shield or a mage's hat
/// and staff, and a banner). Each <see cref="HeroMoved"/> appends one step to a tween queue, so a multi-step move plays step by step, the rider
/// turning smoothly towards each step and bobbing as it walks; the walk speeds up over its first step and slows down over its last
/// (<see cref="StepEasing"/>, ADR-485), with terrain reactions for witnessed steps (ADR-645). <see cref="HeroTeleported"/>
/// jumps once the queue reaches it. Hidden on other levels and, through the context, when the viewer cannot see the hero.
/// </summary>
/// <remarks>
/// With a context, a step's length follows the speed settings (ADR-090, UI-1): a human player's hero at the own-heroes speed, a computer
/// player's at the computer speed, and at once when computer heroes are not shown or the viewer sees neither end of the step. Steps of all
/// heroes are booked on the context one after another, so a computer turn plays back hero by hero.
/// </remarks>
public partial class HeroView : Node3D
{
    private const float StepSeconds = 0.15f;
    private const float BodyHeight = 0f;
    private const float HopHeight = 0.08f;

    /// <summary>The rider's size on a tile: its banner a little taller than a tile is wide.</summary>
    private const float FigureScale = 1.2f;

    /// <summary>Where a hero looks before it walks: towards the viewer, a little to the right (the figures face +X; −90° is south).</summary>
    private const float RestingTurn = -50f;

    /// <summary>The longest a turn towards the next step takes, in seconds (a step shorter than twice this turns in half of it).</summary>
    private const float TurnSeconds = 0.14f;

    /// <summary>How far the rider leans into its walk as it speeds up or slows down, in degrees.</summary>
    private const float LeanDegrees = 6f;

    private readonly Node3D _selection = new() { Visible = false };
    private readonly Dictionary<FigurePaint, StandardMaterial3D> _paints = [];
    private Node3D _body = null!;
    private Hero _hero = null!;
    private MapViewContext? _context;
    private Tween? _queue;

    /// <summary>When the queue ends, on the context's clock.</summary>
    private double _queueEnd;

    /// <summary>Where the hero is in the animation (catches up with the core position as the queue plays).</summary>
    private MapPosition _shownPosition;

    /// <summary>Where the hero will be once the queue has played.</summary>
    private MapPosition _queuedPosition;

    /// <summary>Whether the last step queued walks (the next one carries on the walk rather than starting it).</summary>
    private bool _walking;

    /// <summary>Walking steps queued that have not started yet: the one starting when none is left after it ends the walk.</summary>
    private int _stepsAhead;

    // At most one selected map figure owns this shader input. Old worlds may be
    // freed after a loaded game's first selection has already taken its place.
    private static readonly StringName Sight = "hero_sight";
    private static ulong _sightOwner;

    private void UpdateSight()
    {
        if (Selected && IsVisibleInTree())
        {
            _sightOwner = GetInstanceId();
            var p = GlobalPosition;
            RenderingServer.GlobalShaderParameterSet(Sight, new Vector4(p.X, p.Y + 0.53f, p.Z, 1f));
        }
        else
        {
            ClearSight();
        }
    }

    private void ClearSight()
    {
        if (_sightOwner != GetInstanceId()) return;
        _sightOwner = 0;
        RenderingServer.GlobalShaderParameterSet(Sight, Vector4.Zero);
    }

    public bool Selected
    {
        get => _selection.Visible;
        set
        {
            _selection.Visible = value;
            UpdateSight();
            foreach (var (paint, material) in _paints)
            {
                if (paint is not (FigurePaint.Glow or FigurePaint.Side))
                {
                    material.EmissionEnergyMultiplier = value ? 0.38f : 0f;
                }
            }
        }
    }

    public void Bind(Hero hero, MapViewContext context)
    {
        var events = context.Events;
        _hero = hero;
        _context = context;
        _shownPosition = hero.Position;
        _queuedPosition = hero.Position;
        Name = $"Hero_{hero.Id.Value}";
        Place(OnGround(hero.Position), hero.Position.Level);
        var color = Palette.ForPlayer(context.State, hero.Owner);
        _body = PlaceholderFigure.Build(PlaceholderFigure.Hero(hero.Class), FigureScale, paint =>
            _paints.TryGetValue(paint, out var made) ? made : _paints[paint] = PlaceholderFigure.Material(paint, color, color.Lightened(0.25f)));
        // Keep the rider legible in a gate's shadow without changing the map light.
        foreach (var (paint, material) in _paints)
        {
            if (paint != FigurePaint.Glow)
            {
                material.EmissionEnabled = true;
                material.Emission = material.AlbedoColor;
                material.EmissionEnergyMultiplier = paint == FigurePaint.Side ? 0.85f : 0f;
            }
        }

        _body.Position = new Vector3(0, BodyHeight, 0);
        _body.RotationDegrees = new Vector3(0, RestingTurn, 0);
        AddChild(_body);
        _selection.AddChild(HeroSelection.Create(ProgressionService.TownOf(context.State, hero), color));
        AddChild(_selection);
        var cue = new MeshInstance3D
        {
            Mesh = OcclusionCue.Create(context, null, rider: true),
            Position = Vector3.Up * 0.56f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _selection.AddChild(cue);
        void HideCue(bool hide) => cue.Visible = !hide;
        this.WhileInTree(
            () =>
            {
                context.AnnotationsHiddenChanged += HideCue;
                HideCue(context.AnnotationsHidden);
            },
            () => context.AnnotationsHiddenChanged -= HideCue);
        VisibilityChanged += UpdateSight;
        TreeExiting += ClearSight;

        this.SubscribeWhileInTree<HeroMoved>(events, e =>
        {
            if (e.Hero == hero.Id)
            {
                Enqueue(e.To, StepLength(e.To));
            }
            else
            {
                UpdateVisibility(); // Veil III hides a hero from other players whose heroes are not close (GameState.CanSee)
            }
        });
        this.SubscribeWhileInTree<HeroTeleported>(events, e =>
        {
            if (e.Hero == hero.Id)
            {
                Enqueue(e.To, 0);
            }
        });
        this.SubscribeWhileInTree<HeroPlaced>(events, e =>
        {
            if (e.Hero == hero.Id)
            {
                Enqueue(e.Position, 0);
            }
        });
        this.SubscribeWhileInTree<HeroRepositioned>(events, e =>
        {
            if (e.Hero == hero.Id)
            {
                Enqueue(e.To, 0); // the editor moved it: it stands there at once
            }
        });
        this.SubscribeWhileInTree<SightChanged>(events, _ => UpdateVisibility());
        // The editor reshaped the ground: a hero standing there moves with it (one walking takes the new ground as it goes).
        void FollowGround(CornerArea area)
        {
            if (area.Touches(_shownPosition) && (_queue is not { } queue || !queue.IsValid() || !queue.IsRunning()))
            {
                Place(OnGround(_shownPosition), _shownPosition.Level);
            }
        }

        this.SubscribeWhileInTree<TerrainPainted>(events, e =>
            FollowGround(ReliefSurface.ReachOfPaint(e.Positions.Where(p => p.Level == _shownPosition.Level))));
        this.SubscribeWhileInTree<GroundHeightsChanged>(events, e =>
        {
            if (e.Level == _shownPosition.Level)
            {
                FollowGround(ReliefSurface.Reach(e.Area));
            }
        });
        // A veil gained or lost: the same re-check.
        this.SubscribeWhileInTree<HeroStatusGained>(events, e => UpdateVisibility());
        this.SubscribeWhileInTree<HeroStatusesExpired>(events, e => UpdateVisibility());
        this.WhileInTree(
            () =>
            {
                context.ViewerChanged += UpdateVisibility;
                context.LevelChanged += UpdateVisibility;
                context.HiddenChanged += UpdateVisibility;
            },
            () =>
            {
                context.ViewerChanged -= UpdateVisibility;
                context.LevelChanged -= UpdateVisibility;
                context.HiddenChanged -= UpdateVisibility;
            });

        UpdateVisibility();
    }

    /// <summary>How long a walking step to <paramref name="to"/> takes; 0 = the hero jumps there.</summary>
    private float StepLength(MapPosition to)
    {
        if (_context is null)
        {
            return StepSeconds;
        }

        var speeds = _context.Speeds;
        var human = _context.State.GetPlayer(_hero.Owner).IsHuman;
        var shown = human || (speeds.ShowComputerHeroes && (_context.IsInSight(_queuedPosition) || _context.IsInSight(to)));
        return shown ? (float)SpeedSettings.Seconds(speeds.ForHeroOf(human), StepSeconds) : 0;
    }

    private void Enqueue(MapPosition to, float seconds)
    {
        var now = _context?.Now ?? 0;
        if (_queue is null || !_queue.IsValid() || !_queue.IsRunning())
        {
            _queue = CreateTween();
            _queueEnd = now;
            _walking = false; // the queue had played out: this step starts a walk
            _stepsAhead = 0;
        }

        var earliest = Math.Max(now, _queueEnd);
        var start = _context?.Schedule(earliest, seconds, computer: seconds > 0 && !_context.State.GetPlayer(_hero.Owner).IsHuman) ?? earliest;
        if (start > earliest + 0.001)
        {
            _queue.TweenInterval(start - earliest); // other heroes' steps play first
        }

        _queueEnd = start + seconds;
        var from = _queuedPosition;
        _queuedPosition = to;
        if (_context is { } context)
        {
            context.LatestWalk = _queue;
            _queue.TweenCallback(Callable.From(() => context.ShowStep(_hero, to)));
        }

        if (seconds > 0)
        {
            // A later step can reveal a place before the first tween runs. Capture the witness now.
            PlayerId? witness = _context is { Viewer: { } viewer } map &&
                MapReactions.WitnessedStep(map.State, viewer, _hero, from, to) ? viewer : null;
            var step = MapSpace.ToWorld(to) - MapSpace.ToWorld(from);
            var turned = step.LengthSquared() > 0.0001f;
            var turn = turned ? Mathf.RadToDeg(Mathf.Atan2(-step.Z, step.X)) : 0f; // the figure faces +X
            var walk = new Stride(First: !_walking);
            _walking = true;
            _stepsAhead++;
            _queue.TweenCallback(Callable.From(() =>
            {
                _stepsAhead = Math.Max(0, _stepsAhead - 1);
                walk.Last = _stepsAhead == 0; // nothing queued after it: the walk ends here
                walk.TurnFrom = _body.RotationDegrees.Y;
                walk.TurnTo = turned ? turn : walk.TurnFrom;
                if (witness.HasValue && _context?.Viewer == witness && Visible && IsInsideTree())
                {
                    _context.ShowTrail(from, to);
                }
            }));

            // Along the ground, sampled every frame, so the hero walks over a slope rather than through it; eased at the walk's ends, turning
            // towards the step over its start, bobbing once a step and leaning into a change of pace.
            var turning = Math.Min(TurnSeconds, seconds / 2) / seconds;
            _queue.TweenMethod(Callable.From<float>(t =>
            {
                Place(Between(from, to, StepEasing.Along(t, walk.First, walk.Last)), to.Level);
                var lean = walk.First && !walk.Last ? 1f - t : !walk.First && walk.Last ? -t : 0f;
                _body.Position = new Vector3(0, BodyHeight + (HopHeight * StepEasing.Bob(t)), 0);
                _body.RotationDegrees = new Vector3(0, StepEasing.Turn(walk.TurnFrom, walk.TurnTo, StepEasing.Smooth(t / turning)), lean * -LeanDegrees);
            }), 0f, 1f, seconds);
            _queue.TweenCallback(Callable.From(() => _body.RotationDegrees = new Vector3(0, walk.TurnTo, 0)));
        }
        else
        {
            _walking = false;
            _queue.TweenCallback(Callable.From(() => Place(OnGround(to), to.Level)));
        }

        _queue.TweenCallback(Callable.From(() =>
        {
            _shownPosition = to;
            UpdateVisibility();
        }));
    }

    private void UpdateVisibility() =>
        Visible = _context is null || (_shownPosition.Level == _context.Level && _context.CanSee(_hero) && _context.Shows(MapLayer.Heroes));

    // Keep the rider upright while the selection effect follows the rolling surface (ADR-573).
    private void Place(Vector3 at, int level)
    {
        Position = at;
        if (Selected) UpdateSight();
        var normal = MapSpace.GroundNormal(_context!.State.Map, level, at.X, at.Z);
        _selection.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, normal)), normal * 0.065f);
    }

    private Vector3 OnGround(MapPosition position) => MapSpace.ToGround(_context!.State.Map, position);

    /// <summary>One walking step's place in its walk: whether it starts it, ends it, and how the rider turns over it.</summary>
    private sealed class Stride(bool First)
    {
        public bool First { get; } = First;

        public bool Last { get; set; }

        public float TurnFrom { get; set; }

        public float TurnTo { get; set; }
    }

    /// <summary>The ground a fraction <paramref name="t"/> of the way along a step (a step never changes level).</summary>
    private Vector3 Between(MapPosition from, MapPosition to, float t)
    {
        var at = MapSpace.ToWorld(from).Lerp(MapSpace.ToWorld(to), t);
        return at with { Y = MapSpace.GroundY(_context!.State.Map, to.Level, at.X, at.Z) };
    }
}
