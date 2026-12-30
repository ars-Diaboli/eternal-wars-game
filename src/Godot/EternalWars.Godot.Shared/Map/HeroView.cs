using System.Collections.Generic;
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
/// Mounted hero with its faction's standard in the owner's colour.
/// Each <see cref="HeroMoved"/> appends one step to a queue played on the context's clock, so a move plays step by
/// step, whether the rules made it at once or a step at a time (ADR-761), the rider turning towards each step as the mount strides;
/// the walk speeds up over its first step and slows down over its last (<see cref="StepEasing"/>, ADR-485), with terrain reactions for witnessed
/// steps (ADR-645). <see cref="HeroTeleported"/> jumps once the queue reaches it. Hidden on other levels and, through the context, when the viewer cannot see the hero.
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

    /// <summary>Where a hero looks before it walks: towards the viewer, a little to the right (the figures face +X; −90° is south).</summary>
    private const float RestingTurn = -50f;

    /// <summary>The longest a turn towards the next step takes, in seconds (a step shorter than twice this turns in half of it).</summary>
    private const float TurnSeconds = 0.14f;

    /// <summary>How far the rider leans into its walk as it speeds up or slows down, in degrees.</summary>
    private const float LeanDegrees = 6f;

    private readonly Node3D _selection = new() { Visible = false };
    private RiderFigure _body = null!;
    private Hero _hero = null!;
    private MapViewContext? _context;

    /// <summary>The steps still to play, the one being walked first.</summary>
    private readonly Queue<Stride> _strides = new();

    /// <summary>The last step walked; null when the hero jumped since.</summary>
    private Stride? _before;

    /// <summary>When the queue ends, on the context's clock.</summary>
    private double _queueEnd;

    /// <summary>Where the hero is in the animation (catches up with the core position as the queue plays).</summary>
    private MapPosition _shownPosition;

    /// <summary>Where the hero will be once the queue has played.</summary>
    private MapPosition _queuedPosition;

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
            _body?.SetSelected(value);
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
        SetProcess(false);
        Place(OnGround(hero.Position), hero.Position.Level);
        var color = Palette.ForPlayer(context.State, hero.Owner);
        _body = new RiderFigure { Name = "Figure" };
        _body.Bind(context.State, hero, color);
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
                var distance = (e.FlightPath?.Count ?? 0) + 1;
                // An opponent's intermediate cells may have been withheld under fog.
                var hidden = e.FlightPath is null && (System.Math.Abs(e.To.X - e.From.X) > 1 || System.Math.Abs(e.To.Y - e.From.Y) > 1);
                var flown = Mathf.Min(distance, FlightProgress);
                EndFlightPreview(restore: false);
                Enqueue(e.To, hidden ? 0 : StepLength(e.To) * (distance - flown), e.Passing && e.RemainingMovementPoints > 0, e.FlightPath, flown);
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
            if (area.Touches(_shownPosition) && _strides.Count == 0)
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
    public float StepLength(MapPosition to)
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

    public bool Moving => _strides.Count > 0;

    private Tween? _flightPreview;
    public float FlightProgress { get; private set; }

    // Play the airborne part up to the final approach. The actual HeroMoved supplies
    // the landing and continues from this fraction of the route (ADR-770).
    public void BeginFlightPreview(MapPosition[] route, Action approach)
    {
        _body.Rest();
        var from = _queuedPosition;
        var through = route[..^1];
        var step = MapSpace.ToWorld(route[0]) - MapSpace.ToWorld(from);
        var heading = Mathf.RadToDeg(Mathf.Atan2(-step.Z, step.X));
        var start = _body.RotationDegrees.Y;
        _flightPreview = CreateTween();
        _flightPreview.TweenMethod(Callable.From<float>(progress =>
        {
            FlightProgress = progress;
            var lift = StepEasing.Smooth(Mathf.Min(1, progress));
            var arc = Vector3.Up * (Mathf.Min(2.5f, route.Length * 0.9f) * lift);
            Place(AirPosition(from, route[^1], through, progress / route.Length) + arc, from.Level);
            _body.RotationDegrees = new Vector3(0, StepEasing.Turn(start, heading, lift), 0);
        }), 0f, through.Length, StepLength(route[0]) * through.Length);
        _flightPreview.TweenCallback(Callable.From(approach));
    }

    public void EndFlightPreview(bool restore = true)
    {
        if (_flightPreview is null) return;
        if (_flightPreview.IsValid()) _flightPreview.Kill();
        _flightPreview = null;
        FlightProgress = 0;
        if (restore) Place(OnGround(_queuedPosition), _queuedPosition.Level);
    }

    /// <summary>
    /// The step to <paramref name="to"/> plays after those queued, and after other heroes' booked before it. <paramref name="goesOn"/>: the hero
    /// means to walk on after it, with a step that has not come yet.
    /// </summary>
    private void Enqueue(MapPosition to, float seconds, bool goesOn = false, IReadOnlyList<MapPosition>? flight = null, float flown = 0)
    {
        var context = _context!;
        var start = context.Schedule(_hero, Math.Max(context.Now, _queueEnd), seconds);
        _queueEnd = start + seconds;

        // A later step can reveal a place before this one plays. Capture the witness now.
        PlayerId? witness = seconds > 0 && context.Viewer is { } viewer && MapReactions.WitnessedStep(context.State, viewer, _hero, _queuedPosition, to)
            ? viewer : null;
        _strides.Enqueue(new Stride(_queuedPosition, to, start, seconds, goesOn, witness) { Flight = flight, Flown = flown });
        _queuedPosition = to;
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        while (_strides.TryPeek(out var stride) && Play(stride))
        {
            _strides.Dequeue();
        }

        // A continuous route can finish one step and start the next in this frame.
        // Settle only when standing still, including time booked for another hero.
        if (!_strides.TryPeek(out var current) || !current.Begun) _body.Rest();
        SetProcess(_strides.Count > 0);
    }

    /// <summary>Shows <paramref name="stride"/> as the clock stands; true once it has been walked.</summary>
    private bool Play(Stride stride)
    {
        var now = _context!.Now;
        if (now < stride.Start)
        {
            return false; // other heroes' steps play first
        }

        if (!stride.Begun)
        {
            stride.Begun = true;
            _context.ShowStep(_hero, stride.To);
            if (stride.Seconds > 0)
            {
                SetOff(stride);
            }
        }

        if (stride.Seconds > 0)
        {
            var t = (float)Math.Min(1, (now - stride.Start) / stride.Seconds);
            Pose(stride, t);
            if (t < 1)
            {
                return false;
            }

            _body.RotationDegrees = new Vector3(0, stride.TurnTo, 0);
        }
        else
        {
            _body.Rest();
            Place(OnGround(stride.To), stride.To.Level);
        }

        _before = stride.Seconds > 0 ? stride : null;
        _shownPosition = stride.To;
        UpdateVisibility();
        return true;
    }

    /// <summary>A walking step starts: whether it starts or ends the walk, and where the rider turns.</summary>
    private void SetOff(Stride stride)
    {
        var context = _context!;

        // Straight on from a step that meant to go on, which may have come a moment late (a LAN game); after a longer rest it is a new walk.
        stride.First = _before is not { Last: false } before || stride.Start - (before.Start + before.Seconds) > stride.Seconds;
        stride.Last = !_strides.Any(s => !s.Begun && s.Seconds > 0) && !(context.WalksOn?.Invoke(_hero.Id) ?? stride.GoesOn);
        var step = MapSpace.ToWorld(stride.To) - MapSpace.ToWorld(stride.From);
        stride.TurnFrom = _body.RotationDegrees.Y;
        stride.TurnTo = step.LengthSquared() > 0.0001f ? Mathf.RadToDeg(Mathf.Atan2(-step.Z, step.X)) : stride.TurnFrom; // the figure faces +X
        if (stride.Flight is null && stride.Witness is { } witness && context.Viewer == witness && Visible)
        {
            context.ShowTrail(stride.From, stride.To);
        }
    }

    /// <summary>
    /// The rider a share <paramref name="t"/> into the step: along the ground, so the hero walks over a slope rather than through it; eased at the
    /// walk's ends, turning towards the step over its start. The gait follows the eased distance along the ground.
    /// </summary>
    private void Pose(Stride stride, float t)
    {
        var turning = Math.Min(TurnSeconds, stride.Seconds / 2) / stride.Seconds;
        if (stride.Flight is { } flight)
        {
            _body.Rest();
            var tiles = flight.Count + 1;
            var progress = Mathf.Lerp(stride.Flown, tiles, StepEasing.Smooth(t));
            var lift = StepEasing.Smooth(Mathf.Min(1f, Mathf.Min(progress, tiles - progress)));
            var arc = Vector3.Up * (Mathf.Min(2.5f, tiles * 0.9f) * lift);
            Place(AirPosition(stride.From, stride.To, flight, progress / tiles) + arc, stride.To.Level);
            _body.RotationDegrees = new Vector3(0, StepEasing.Turn(stride.TurnFrom, stride.TurnTo, StepEasing.Smooth(t / turning)), 0);
            return;
        }

        var at = Between(stride.From, stride.To, StepEasing.Along(t, stride.First, stride.Last));
        var turn = StepEasing.Turn(stride.TurnFrom, stride.TurnTo, StepEasing.Smooth(t / turning));
        if (_body.Skinned)
        {
            var delta = at - Position;
            _body.Walk(new Vector2(delta.X, delta.Z).Length(), stride.Seconds, t);
            _body.RotationDegrees = new Vector3(0, turn, 0);
        }
        else
        {
            // The fallback sketch has no leg or body joints.
            var lean = stride.First && !stride.Last ? 1f - t : !stride.First && stride.Last ? -t : 0f;
            _body.Position = new Vector3(0, BodyHeight + (HopHeight * StepEasing.Bob(t)), 0);
            _body.RotationDegrees = new Vector3(0, turn, lean * -LeanDegrees);
        }

        Place(at, stride.To.Level);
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

    private Vector3 AirPosition(MapPosition from, MapPosition to, IReadOnlyList<MapPosition>? flight, float t)
    {
        if (flight is null)
        {
            return OnGround(from).Lerp(OnGround(to), t);
        }

        var progress = t * (flight.Count + 1);
        var index = Mathf.Min(Mathf.FloorToInt(progress), flight.Count);
        var a = index == 0 ? from : flight[index - 1];
        var b = index == flight.Count ? to : flight[index];
        var point = MapSpace.ToWorld(a).Lerp(MapSpace.ToWorld(b), progress - index);
        point.Y = Mathf.Lerp(OnGround(from).Y, OnGround(to).Y, t);
        return point;
    }

    private Vector3 OnGround(MapPosition position) => MapSpace.ToGround(_context!.State.Map, position);

    /// <summary>One step in the queue: when it plays, and once it has begun its place in the walk and how the rider turns over it.</summary>
    private sealed class Stride(MapPosition from, MapPosition to, double start, float seconds, bool goesOn, PlayerId? witness)
    {
        public IReadOnlyList<MapPosition>? Flight { get; init; }
        public float Flown { get; init; }
        public MapPosition From => from;

        public MapPosition To => to;

        public double Start => start;

        /// <summary>How long it takes; 0 = the hero jumps there.</summary>
        public float Seconds => seconds;

        public bool GoesOn => goesOn;

        public PlayerId? Witness => witness;

        public bool Begun { get; set; }

        public bool First { get; set; }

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
