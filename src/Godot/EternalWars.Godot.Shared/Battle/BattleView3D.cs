using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>
/// The battle scene of the 3D game: ground textured with the terrain the battle is fought on, a cell grid, obstacles
/// and units (<see cref="BattleUnitView"/>), with its own camera. It opens on <see cref="BattleStarted"/>
/// and builds everything from that event (<see cref="BattleFieldBuilder"/>); later battle events become steps of one animation queue
/// (<see cref="BattleAnimationQueue"/>: moves, lunges, projectiles, hit flashes, deaths), so a whole AI turn that the core resolved at once
/// plays in order. Each step's combat log line (<see cref="BattleNarrator"/>) is raised as <see cref="Narrated"/> when it plays. Quick combat
/// and battles without a human side skip the animation; <see cref="Speed"/> plays it slower, faster or not at all (ADR-090). While the queue plays the view is <see cref="IsBusy"/>;
/// once it catches up with the core state it shows where a human-commanded active unit can go and raises
/// <see cref="Idle"/>. After <see cref="BattleEnded"/> has played, <see cref="Finished"/> is raised and the view stays
/// open until <see cref="Close"/>. Input is mapped by the app: <see cref="PickPoint"/> and <see cref="ShowIntent"/>.
/// During the deployment step (ADR-072) the zone is shaded in the deploying side's colour, <see cref="Pick"/> marks the stack being placed, <see cref="Carry"/> holds it under the pointer while it is dragged and
/// <see cref="ShowPlacement"/> previews where it would go. A siege (ADR-106) adds the wall sections, the gate and the moat on the field and the
/// keep and towers beside it; destroyed structures fall to rubble.
/// </summary>
public partial class BattleView3D : Node3D
{
    private const float TiltDegrees = 38f;
    internal static readonly Vector3 ScreenUp = Vector3.Up.Rotated(Vector3.Left, Mathf.DegToRad(90 - TiltDegrees));
    private const float MinZoom = 0.55f;
    private const float MaxZoom = 1.6f;

    private static readonly Color ReachColor = new(0.74f, 0.94f, 0.91f, 0.058f);
    private static readonly Color MoveColor = new(0.30f, 0.90f, 0.30f, 0.45f);
    private static readonly Color AttackColor = new(0.95f, 0.25f, 0.20f, 0.50f);
    private static readonly Color ShootColor = new(0.95f, 0.60f, 0.15f, 0.50f);
    /// <summary>How strongly the deployment zone takes the deploying side's colour.</summary>
    private const float ZoneAlpha = 0.22f;

    private readonly Dictionary<BattleSide, Color> _sideColors = [];
    private readonly Node3D _field = new() { Name = "Field" };
    private readonly Camera3D _camera = new() { Name = "BattleCamera", Fov = 45, Environment = new global::Godot.Environment() };
    private readonly MeshInstance3D _ghost = Overlay("Ghost");
    private readonly MeshInstance3D _target = Overlay("Target");
    private readonly MeshInstance3D _lit = Overlay("Lit");
    private readonly BattleAnimationQueue _queue;
    private readonly BattleNarrator _narrator;
    private readonly BattleStage _stage;
    private readonly List<string> _widthArt = [];
    private IEnumerator<string>? _widthRequests;
    private ulong _promptFrame;
    private GameSession _session = null!;
    private bool _instant;
    private bool _skipping;

    /// <summary>The turn whose battle the scene shows (<see cref="GameState.SlotPlayer"/>): a simultaneous day's person, or null for the shared one.</summary>
    private PlayerId? _slot;
    private bool _showGrid = true;
    private bool _showReach = true;
    private int _width;
    private float _zoom = 1f;

    public BattleView3D()
    {
        _queue = new BattleAnimationQueue(this, RefreshReach, OnIdle); // busy: no reach overlay or preview while the queue plays
        _narrator = new BattleNarrator(() => _session.State);
        _stage = new BattleStage(_field, () => _session.State, _narrator, SideColor, Step, Narrate);
    }

    /// <summary>The scene was built for a new battle (the app hides the adventure map and shows the battle HUD).</summary>
    public event Action? Opened;

    /// <summary>The battle camera owns its ambient light while sharing the adventure map's sun.</summary>
    public bool Atmosphere
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            _stage.SetAtmosphere(_camera.Environment, value, Graphics);
        }
    } = true;

    /// <summary>
    /// A battle event's step began to play, as it is seen (its animation's start, or its end state when it has none): the app's sounds hang on it
    /// (ADR-486), the spells' effects too (ADR-487). Not raised in quick combat or at instant speed.
    /// </summary>
    public event Action<IEvent>? Played;

    /// <summary>The animation caught up with the core state.</summary>
    public event Action? Idle;

    /// <summary>A combat log line, raised when its step plays.</summary>
    public event Action<string>? Narrated;

    /// <summary>The battle's last step played; the result is <see cref="Result"/>.</summary>
    public event Action<BattleEnded>? Finished;

    /// <summary>The player left the result screen (the app returns to the adventure map).</summary>
    public event Action? Closed;

    /// <summary>Camera-space depth of the far row for the borrowed sun. Null restores the strategy camera's range.</summary>
    public event Action<float?>? ShadowDepthChanged;

    public bool IsOpen { get; private set; }

    public GraphicsLevel Graphics
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            _stage.SetGraphics(value);
            _stage.SetAtmosphere(_camera.Environment, Atmosphere, value);
        }
    } = GraphicsLevel.High;

    /// <summary>How fast the battle animations play (ADR-090, UI-1); instant shows each step's result at once. A change applies to the queue playing.</summary>
    public AnimationSpeed Speed
    {
        get => _queue.Speed;
        set
        {
            if (_queue.Speed == value) return;
            _queue.Speed = value;
            if (value == AnimationSpeed.Instant && IsOpen) FinishAnimations();
        }
    }

    /// <summary>The cell grid over the field (ADR-314, a combat setting); on by default.</summary>
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            _showGrid = value;
            ApplyGrid();
        }
    }

    /// <summary>The active stack's reach lit on the field (ADR-314, a combat setting); on by default. The deployment zone shows either way.</summary>
    public bool ShowReach
    {
        get => _showReach;
        set
        {
            _showReach = value;
            if (_session is not null && !IsBusy)
            {
                RefreshReach();
            }
        }
    }

    /// <summary>Animations are still playing; the shown battlefield is behind the core state.</summary>
    public bool IsBusy => _queue.IsBusy;

    public bool ShowsZone(int id) => _stage.ShowsZone(id);

    /// <summary>
    /// The replay viewer watches (ADR-164): nobody commands or deploys from this view, and every battle plays move by move at <see cref="Speed"/>,
    /// computer and quick ones too (<see cref="FinishAnimations"/> skips to the end).
    /// </summary>
    public bool Watching { get; init; }

    /// <summary>Stops the animations and shows the end of every queued step at once ("skip to the result" in the replay viewer).</summary>
    public void FinishAnimations()
    {
        _skipping = true;
        try
        {
            _queue.Flush();
            _stage.StopEffects();
        }
        finally
        {
            _skipping = false;
        }
        OnIdle();
    }

    public BattleEnded? Result { get; private set; }

    /// <summary>The displayed battle's rewards, delivered after its result even at instant speed.</summary>
    public BattleRewards Rewards { get; private set; } = null!;

    /// <summary>The sides of the open battle played at this screen, for the result's title (<see cref="BattleSummary.SidesPlayedHere"/>; none when watching).</summary>
    public IReadOnlySet<BattleSide> PlayedHere { get; private set; } = new HashSet<BattleSide>();

    public Camera3D Camera => _camera;

    /// <summary>
    /// A LAN game (ADR-195): whether a person commands their side at this computer. Only battles with a side commanded here open, and only those
    /// sides are commanded from this view. Null on one computer, where every person's side is.
    /// </summary>
    public Func<PlayerId, bool>? PlaysHere { get; init; }

    /// <summary>Whose sight the map is drawn with: a battle no person fights opens only where they see it (ADR-760). Null sees everything.</summary>
    public Func<PlayerId?> Viewer { get; init; } = () => null;

    /// <summary>The open battle's seats at this screen (ADR-452): <see cref="PlaysHere"/> and <see cref="Watching"/>, set when the view is bound.</summary>
    public BattleSeats Seats { get; private set; } = null!;

    /// <summary>Who may act now: the commander of the active unit once the view has caught up, if they play here; else null.</summary>
    public PlayerId? Commander => IsOpen && !IsBusy && Result is null ? Seats.Commander : null;

    /// <summary>The commander of the active unit when they play on another computer (the view waits for their move); else null.</summary>
    public PlayerId? WaitingFor => IsOpen && Result is null ? Seats.WaitingFor : null;

    /// <summary>Who places stacks now: the deployer's commander during the deployment step once the view has caught up, if they play here; else null.</summary>
    public PlayerId? Deployer => IsOpen && !IsBusy && Result is null ? Seats.Deployer : null;

    /// <summary>
    /// Who may hand the battle to quick combat: a person commanding a side here, when no side is commanded on another computer (a battle between
    /// two computers is fought by hand, ADR-195); else null.
    /// </summary>
    public PlayerId? QuickCombatPlayer => Result is not null ? null : Seats.QuickCombatPlayer;

    /// <summary>The stack picked for placing during the deployment step.</summary>
    public int? Picked { get; private set; }

    /// <summary>Marks the stack being placed (or none).</summary>
    public void Pick(int? unit)
    {
        Picked = unit;
        SetActive(unit);
    }

    /// <summary>
    /// Carries the picked stack's model under <paramref name="point"/> (a field point, see <see cref="PickPoint"/>), lifted a little, while
    /// it is dragged during deployment (ADR-155); null puts it back where it stands.
    /// </summary>
    public void Carry(Vector2? point)
    {
        if (Picked is not { } id || !_stage.Units.TryGetValue(id, out var view) || !_stage.Planned.TryGetValue(id, out var rect))
        {
            return;
        }

        view.Position = point is { } p
            ? BattleSpace.ToWorld(p.X, p.Y) + new Vector3(0, BattleSpace.CellSize * 0.35f, 0)
            : BattleSpace.Center(rect);
    }

    /// <summary>Previews a placement during deployment: green when allowed, red when refused; null hides it.</summary>
    public void ShowPlacement(CellRect? rect, bool allowed)
    {
        _target.Visible = false;
        _ghost.Visible = false;
        if (rect is { } r)
        {
            ShowOverlay(_ghost, r, allowed ? MoveColor : AttackColor);
        }
    }

    /// <summary>
    /// Lights the cells of the stack <paramref name="unit"/> in its side's colour (the battle HUD's timeline under the pointer, ADR-314); null, or a
    /// stack no longer on the field, puts the light out.
    /// </summary>
    public void Light(int? unit)
    {
        if (unit is { } id && IsOpen && _session.State.Battle?.FindUnit(id) is { IsAlive: true } lit)
        {
            ShowOverlay(_lit, lit.Rect, SideColor(lit.Side) with { A = 0.45f });
            return;
        }

        _lit.Visible = false;
    }

    public string SideName(BattleSide side) => _narrator.SideName(side);

    public Color SideColor(BattleSide side) => _sideColors.GetValueOrDefault(side, Palette.Neutral);

    public void Bind(GameSession session)
    {
        SetProcess(false);
        _session = session;
        Seats = session.Queries.Seats(PlaysHere, Watching);
        Name = "Battle";
        Visible = false;
        AddChild(_field);
        AddChild(_camera);
        AddChild(_ghost);
        AddChild(_target);
        AddChild(_lit);

        var events = session.Events;
        this.SubscribeWhileInTree<DecisionRequested>(events, e =>
        {
            if (e.Decision is BattleDecision) PrepareWidthChoice();
        });
        TreeExiting += () => CollectWidthArt();
        this.SubscribeWhileInTree<BattleStarted>(events, e =>
        {
            if (session.State.Battle is { } battle && CanOpen(battle)) Open(e);
        });
        Tell<BattleRoundStarted>(events);
        On<BattleTurnStarted>(events, e => Step(null, () => SetActive(e.Unit)));
        On<BattleUnitMoved>(events, _stage.OnMoved);
        On<BattleUnitTeleported>(events, _stage.OnTeleported);
        Tell<BattleUnitTurnRegained>(events);
        Tell<BattleDeploymentStarted>(events);
        On<BattleUnitDeployed>(events, _stage.OnDeployed);
        On<BattleDeploymentEnded>(events, e => Step(null, _stage.Then(e, () =>
        {
            Pick(null);
            ShowPlacement(null, false);
        })));
        On<BattleUnitAttacked>(events, _stage.OnAttacked);
        On<BattleUnitDied>(events, _stage.OnDied);
        On<BattleMoraleTriggered>(events, _stage.OnMorale);
        On<BattleUnitHealed>(events, _stage.OnHealed);
        On<SiegeStructureShot>(events, _stage.OnStructureShot);
        On<BattleUnitSiegeDamaged>(events, _stage.OnSiegeDamaged);
        On<SiegeStructureDamaged>(events, _stage.OnStructureDamaged);
        On<BattleUnitSummoned>(events, _stage.OnSummoned);
        On<BattleUnitCopied>(events, _stage.OnCopied);
        Tell<BattleCopyVanished>(events);
        On<BattleUnitRaised>(events, _stage.OnRaised);
        On<BattleUnitSplit>(events, _stage.OnSplit);
        On<BattleUnitShielded>(events, _stage.OnShielded);
        Tell<BattleManaGained>(events);
        Tell<BattleUnitActsAgain>(events);
        On<BattleUnitReborn>(events, _stage.OnReborn);
        On<BattleUnitRevived>(events, _stage.OnRevived);
        Tell<BattleSpellDispelled>(events);
        Tell<BattleUnitSpellbound>(events);
        Tell<BattleUnitStunned>(events);
        Tell<BattleCreatureCast>(events);
        On<BattleUnitLeftKeep>(events, _stage.OnLeftKeep);
        On<BattleSpellCast>(events, e =>
        {
            _current = null; // Play the spell's sound and effect at release, after the wind-up.
            _stage.OnSpellCast(e, () => Play(e));
        });
        On<BattleUnitSpellDamaged>(events, _stage.OnSpellDamaged);
        On<BattleZoneCreated>(events, _stage.OnZoneCreated);
        On<BattleZoneExpired>(events, _stage.OnZoneExpired);
        On<BattleRubbleFell>(events, _stage.OnRubbleFell);
        Tell<BattleManaStolen>(events);
        Tell<BattleManaChanneled>(events);
        Tell<BattleBlindingHit>(events);
        Tell<BattleSpellPowerSapped>(events);
        Tell<BattleSpellApplied>(events);
        On<BattleUnitSideChanged>(events, _stage.OnSideChanged);
        Tell<BattleSpellResisted>(events);
        Tell<BattleSpellExpired>(events);
        Tell<BattleRageGained>(events);
        Tell<BattleWarcryUsed>(events);
        Tell<BattleUnitTerrified>(events);
        Tell<BattleUnitWaited>(events);
        Tell<BattleUnitDefended>(events);
        On<UndeadRaised>(events, e => Rewards.Record(e));
        On<ArtifactGained>(events, e => Rewards.Record(e));
        On<BattleEnded>(events, e =>
        {
            Rewards.Record(e);
            var line = _stage.Line(e);
            Step(null, () =>
            {
                Result = e;
                SetActive(null);
                Narrate(line);
                Finished?.Invoke(e);
            });
        });
    }

    /// <summary>
    /// Opens the scene for a battle that is already under way (a loaded game, ADR-058): the field is built from the
    /// core state as it is now, nothing is animated. Does nothing before the field is set up; a battle still choosing
    /// its width opens on <see cref="BattleStarted"/> like any other.
    /// </summary>
    public void Restore()
    {
        PrepareWidthChoice();
        if (_session.State.Battle is not { Phase: BattlePhase.Fighting or BattlePhase.Deploying } battle || !CanOpen(battle))
        {
            return;
        }

        // Fallen stacks stay hidden until a resurrection refers to their original id.
        var units = battle.Units
            .Select(u => new BattleUnitInfo(u.Id, u.Side, u.Creature.Id, u.Count, u.Position, u.Width, u.Height, u.Machine))
            .ToList();
        Open(new BattleStarted(
            battle.Attacker.Hero, battle.Defender.Hero, battle.Defender.Guard, battle.Width, BattleState.Height, battle.IsAmbush,
            units, battle.Obstacles.ToList(), battle.Siege is { } siege ? SiegeLayout.Of(siege) : null), _stage.Models);
        foreach (var zone in battle.Zones)
        {
            _stage.AddZone(zone.Id, zone.Spell.Value, zone.Rect);
        }

        SetActive(battle.ActiveUnit?.Id);
        RefreshReach();
    }

    /// <summary>Hides the scene after the result has been seen.</summary>
    public void Close()
    {
        ReleaseResources();
        ShadowDepthChanged?.Invoke(null);
        Closed?.Invoke();
    }

    /// <summary>A session can leave during battle. Retire its batches without reopening the map
    /// or advancing the result flow. A restore instead keeps the scene's model cache.</summary>
    public void ReleaseResources()
    {
        CollectWidthArt();
        if (!IsOpen) return;
        _queue.Reset();
        IsOpen = false;
        Visible = false;
        _stage.Models?.ReleaseModels();
        Clear();
    }

    /// <summary>The ground point under the screen position, in cell units (fractions kept), or null off the field and a siege's structures.</summary>
    public Vector2? PickPoint(Vector2 screenPoint) =>
        IsOpen && BattleSpace.PickPoint(_camera, screenPoint) is { } point &&
        ((point.X >= 0 && point.Y >= 0 && point.X < _width && point.Y < BattleState.Height)
         || _stage.StructureRects.Any(r => r.Contains(BattleSpace.ToCell(point))))
            ? point
            : null;

    /// <summary>Previews what a click would do: the placement a move or attack ends on, the unit attacked or shot.</summary>
    public void ShowIntent(BattleAction? action)
    {
        _ghost.Visible = false;
        _target.Visible = false;
        if (action is null || _session.State.Battle is not { ActiveUnit: { } active } battle)
        {
            return;
        }

        switch (action)
        {
            case MoveAction move:
                ShowOverlay(_ghost, active.RectAt(move.To), MoveColor);
                break;
            case AttackAction attack:
                ShowOverlay(_target, battle.GetUnit(attack.Target).Rect, AttackColor);
                if (attack.From is { } from && from != active.Position)
                {
                    ShowOverlay(_ghost, active.RectAt(from), MoveColor);
                }

                break;
            case ShootAction shoot:
                ShowOverlay(_target, battle.GetUnit(shoot.Target).Rect, ShootColor);
                break;
            case ShootStructureAction aim when _stage.TryGetStructure(aim.Structure, out var structure):
                ShowOverlay(_target, structure, ShootColor);
                break;
            case AttackStructureAction hit when _stage.TryGetStructure(hit.Structure, out var gate):
                ShowOverlay(_target, gate, AttackColor);
                if (hit.From is { } stand && stand != active.Position)
                {
                    ShowOverlay(_ghost, active.RectAt(stand), MoveColor);
                }

                break;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsOpen)
        {
            return;
        }

        var zoom = Cameras.CameraActions.Zoom(@event) * 0.1f;
        if (zoom != 0f)
        {
            _zoom = Mathf.Clamp(_zoom + zoom, MinZoom, MaxZoom);
            UpdateCamera();
            GetViewport().SetInputAsHandled();
        }
    }

    private void PrepareWidthChoice()
    {
        if (IsOpen || _widthRequests is not null || _widthArt.Count != 0 || Seats.WidthChooser is null ||
            _session.State.Battle is not { } battle || !CanOpen(battle)) return;
        if (LaunchArguments.PerfBattle is not null && OS.GetCmdlineUserArgs().Contains("--no-battle-prefetch")) return;

        _widthRequests = BattleScenery.WidthRequests(battle, Graphics).GetEnumerator();
        _promptFrame = Engine.GetProcessFrames();
        SetProcess(true);
    }

    // Only while answering Tactics. Submit at most one independent source per
    // frame after the prompt draws, so the first frame does not pay for all uploads.
    public override void _Process(double delta)
    {
        if (Engine.GetProcessFrames() == _promptFrame) return;
        if (_widthRequests is not null && _widthRequests.MoveNext())
        {
            _widthArt.Add(_widthRequests.Current);
            return;
        }

        StopRequests();
    }

    private void StopRequests()
    {
        SetProcess(false);
        _widthRequests?.Dispose();
        _widthRequests = null;
    }

    private Resource[] CollectWidthArt()
    {
        if (_widthRequests is not null) StopRequests();
        if (_widthArt.Count == 0) return [];
        var timer = OS.IsDebugBuild() && LaunchArguments.AutoInput is not null ? System.Diagnostics.Stopwatch.StartNew() : null;
        var resources = _widthArt.Select(p => ResourceLoader.LoadThreadedGet(p)).ToArray();
        if (timer is not null)
            GD.Print($"Battle width choice: collected {resources.Length} sources in {timer.Elapsed.TotalMilliseconds:F2} ms");
        _widthArt.Clear();
        return resources;
    }

    // Reject a hidden restore before reconstructing even the actor and siege snapshots.
    private bool CanOpen(BattleState battle) =>
        Seats.Shows(battle, Viewer()) && (!IsOpen || _session.State.SlotPlayer == _slot);

    private void Open(BattleStarted e, SceneryModels? reuse = null)
    {
        var state = _session.State;
        var battle = state.Battle!;
        _slot = state.SlotPlayer;

        _queue.Reset();
        Clear();
        IsOpen = true;
        Result = null;
        Rewards = new BattleRewards(battle.Attacker.Hero, battle.Defender.Hero);
        PlayedHere = Seats.SidesPlayedHere(battle);
        _width = e.Width;
        _instant = !Watching && (battle.AutoResolve || (battle.IsComputerControlled(BattleSide.Attacker) && battle.IsComputerControlled(BattleSide.Defender)));
        var opening = _stage.Line(e);
        foreach (var side in new[] { BattleSide.Attacker, BattleSide.Defender })
        {
            _sideColors[side] = battle.Participant(side).Owner is { } owner ? Palette.ForPlayer(state, owner) : Palette.Neutral;
        }

        var art = CollectWidthArt();
        _stage.Build(e, battle, Graphics, reuse);
        _stage.SetAtmosphere(_camera.Environment, Atmosphere, Graphics);
        GC.KeepAlive(art);
        ApplyGrid();
        _zoom = 1f;
        Visible = true;
        UpdateCamera();
        _camera.MakeCurrent();
        Narrate(opening);
        Opened?.Invoke();
        if (!_instant && _queue.Speed != AnimationSpeed.Instant)
        {
            Played?.Invoke(e); // its opening sound (ADR-486); quick combat plays none
        }

        OnIdle();
    }

    /// <summary>
    /// Queues one step on <see cref="BattleAnimationQueue"/>: <paramref name="animate"/> adds its tweeners (skipped in quick combat), then
    /// <paramref name="apply"/> sets the end state. Quick combat applies everything queued at once.
    /// </summary>
    private void Step(Action<Tween>? animate, Action apply)
    {
        var played = _current;
        _current = null; // an event's first step carries it
        if (!IsOpen)
        {
            return;
        }

        if (!_instant && !Watching && _session.State.Battle?.AutoResolve == true)
        {
            _instant = true;
            _queue.Flush();
            _stage.StopEffects();
        }
        if (played is not null && !_instant && _queue.Speed != AnimationSpeed.Instant)
        {
            if (animate is null)
            {
                var then = apply;
                apply = () =>
                {
                    Play(played);
                    then();
                };
            }
            else
            {
                var then = animate;
                animate = t =>
                {
                    t.TweenCallback(Callable.From(() => Play(played)));
                    then(t);
                };
            }
        }

        _queue.Play(animate, apply, _instant);
    }

    /// <summary>The event whose handler runs now (its first step raises <see cref="Played"/> as it plays).</summary>
    private IEvent? _current;

    /// <summary>An event's step plays: its spell's effect (ADR-487), and word to the app (its sound, ADR-486).</summary>
    private void Play(IEvent e)
    {
        if (_skipping || _instant || _queue.Speed == AnimationSpeed.Instant) return;
        _stage.Effects(e);
        Played?.Invoke(e);
    }

    /// <summary>An event that only adds its log line: a step without animation that narrates it.</summary>
    private void Tell<T>(IEventSubscriber events)
        where T : IEvent =>
        On<T>(events, e => Step(null, _stage.Then(e, () => { })));

    /// <summary>
    /// A battle event, heard only from the turn whose battle the scene shows: on a simultaneous day each person fights their own battle, and every
    /// battle's events reach this computer (ADR-366).
    /// </summary>
    private void On<T>(IEventSubscriber events, Action<T> handler)
        where T : IEvent =>
        this.SubscribeWhileInTree<T>(events, e =>
        {
            if (IsOpen && _session.State.SlotPlayer == _slot)
            {
                _current = e;
                handler(e);
                _current = null;
            }
        });

    private void OnIdle()
    {
        if (!_instant) _stage.FitReadouts();
        RefreshReach();
        Idle?.Invoke();
    }

    private void Narrate(string line) => Narrated?.Invoke(line);

    private void SetActive(int? unit) => _stage.SetActive(unit);

    /// <summary>
    /// Every cell a human-commanded active unit can cover this turn, as a faint overlay; during the deployment step the
    /// deployer's zone instead.
    /// </summary>
    private void RefreshReach()
    {
        var cells = new HashSet<CellPosition>();
        var color = ReachColor;
        var zone = false;
        if (Deployer is not null && _session.State.Battle is { Deployer: { } deployingSide } deploying)
        {
            var from = deployingSide == BattleSide.Attacker ? 0 : deploying.Width - deploying.DeploymentColumns;
            cells.UnionWith(new CellRect(from, 0, deploying.DeploymentColumns, BattleState.Height).Cells());
            color = SideColor(deployingSide) with { A = ZoneAlpha }; // the deploying player's columns in their colour (ADR-314)
            zone = true;
        }
        else if (Commander is not null && _session.State.Battle is { ActiveUnit: { } active } battle)
        {
            foreach (var placement in BattleGrid.Reachable(battle, active).Keys)
            {
                cells.UnionWith(active.RectAt(placement).Cells());
            }
        }

        if (cells.Count == 0)
        {
            ShowIntent(null);
        }

        if (!ShowReach && !zone)
        {
            cells.Clear(); // the combat setting hides the reach; the deployment zone stays
        }

        _stage.Grid?.SetReach(cells, color, zone);
    }

    private void ApplyGrid() => _stage.Grid?.ShowLines(_showGrid);

    private void Clear()
    {
        _stage.Clear();
        _ghost.Visible = false;
        _target.Visible = false;
        _lit.Visible = false;
    }

    private (float Top, float Bottom, float Aspect) _frame = (0.09f, 0.70f, 16f / 9);

    /// <summary>Keep the field inside the HUD at normal zoom, including after layout and interface scale changes.</summary>
    public void FrameField(float top, float bottom, float aspect)
    {
        if (bottom - top < 0.25f || _frame == (top, bottom, aspect))
        {
            return;
        }

        _frame = (top, bottom, aspect);
        if (IsOpen)
        {
            UpdateCamera();
        }
    }

    private void UpdateCamera()
    {
        // Intersect the top and bottom rays with the play plane at unit orbit distance.
        var theta = Mathf.DegToRad(TiltDegrees);
        var span = 2 * Mathf.Tan(Mathf.DegToRad(_camera.Fov / 2));
        float Ground(float y)
        {
            var v = (y - 0.5f) * span;
            return v / (Mathf.Cos(theta) + (v * Mathf.Sin(theta)));
        }

        var depth = BattleState.Height * BattleSpace.CellSize;
        var near = Ground(_frame.Bottom);
        var far = Ground(_frame.Top);
        var fitHeight = (depth + 1.8f) / (near - far);
        var fitWidth = ((_width * BattleSpace.CellSize) + 2.6f) / (_frame.Aspect * span * (1 - (near * Mathf.Sin(theta))));
        var fit = Math.Max(fitWidth, fitHeight);
        var normal = Math.Max(depth / 2, depth + 0.15f - (fit * near));
        var center = Mathf.Lerp(depth / 2, normal, Mathf.Clamp((_zoom - MinZoom) / (1 - MinZoom), 0, 1));
        var focus = BattleSpace.Origin + new Vector3(_width * BattleSpace.CellSize / 2, 0, center);
        var distance = fit * _zoom;
        CameraOrbit.Look(_camera, focus, TiltDegrees, 0, distance); // square to the field, never turned (ADR-456)
        ShadowDepthChanged?.Invoke(distance + (center * Mathf.Sin(theta)));
        SceneryBatch.Refresh(GetViewport());
    }

    private static void ShowOverlay(MeshInstance3D overlay, CellRect rect, Color color)
    {
        var mesh = (BoxMesh)overlay.Mesh;
        mesh.Size = new Vector3(rect.Width * BattleSpace.CellSize * 0.96f, 0.02f, rect.Height * BattleSpace.CellSize * 0.96f);
        ((StandardMaterial3D)mesh.Material).AlbedoColor = color;
        overlay.Position = BattleSpace.Center(rect) + (Vector3.Up * 0.03f);
        overlay.Visible = true;
    }

    private static MeshInstance3D Overlay(string name) => new()
    {
        Name = name,
        Mesh = new BoxMesh { Material = OverlayMaterial() },
        Visible = false,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    private static StandardMaterial3D OverlayMaterial() => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        VertexColorUseAsAlbedo = true,
        AlbedoColor = Colors.White,
    };
}
