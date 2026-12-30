using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>
/// The battlefield's live pieces under <paramref name="field"/> (the stacks' models, where each will stand once the queue has played, a
/// siege's structures, field zones) and the steps <see cref="BattleView3D"/> queues for battle events: each handler turns its event into an
/// animation and an end state passed to <paramref name="step"/>, whose end state raises the event's log line (<paramref name="narrator"/>)
/// through <paramref name="narrate"/>. It builds the field with <see cref="BattleFieldBuilder"/> and animates with <see cref="BattleAnimations"/>.
/// </summary>
public sealed class BattleStage(
    Node3D field,
    Func<GameState> state,
    BattleNarrator narrator,
    Func<BattleSide, Color> sideColor,
    Action<Action<Tween>?, Action> step,
    Action<string> narrate)
{
    private readonly Dictionary<int, BattleUnitView> _units = [];
    private readonly Dictionary<BattleSide, AnimationPlayer> _commanders = [];

    /// <summary>A siege's structures by id (ADR-106).</summary>
    private readonly Dictionary<int, (CellRect Rect, BattleFortification Node)> _structures = [];

    /// <summary>Where each unit will stand once the queue has played: the geometry of steps queued after a move.</summary>
    private readonly Dictionary<int, CellRect> _planned = [];

    /// <summary>The spells' field zones on the field (ADR-149), by zone id.</summary>
    private readonly Dictionary<int, Node3D> _zones = [];

    private readonly BattleFieldBuilder _builder = new(field);
    private readonly Dictionary<BattleSide, RankSpacing> _spacing = [];
    private BattleAnimations? _animations;

    /// <summary>The stacks' models by unit id; those destroyed stay, hidden.</summary>
    public IReadOnlyDictionary<int, BattleUnitView> Units => _units;

    internal bool ShowsZone(int id) => _zones.TryGetValue(id, out var zone) && zone.IsVisibleInTree();

    /// <summary>The field's cell grid; null before the field is built.</summary>
    public BattleGridSurface? Grid { get; private set; }

    /// <summary>Where each unit will stand once the queue has played.</summary>
    public IReadOnlyDictionary<int, CellRect> Planned => _planned;

    /// <summary>The cells of a siege's structures by id (ADR-106).</summary>
    public IEnumerable<CellRect> StructureRects => _structures.Values.Select(s => s.Rect);

    private BattleAnimations Animations => _animations ??= new BattleAnimations(_builder);

    /// <summary>The cells of the siege structure <paramref name="id"/>, if the field has it.</summary>
    public bool TryGetStructure(int id, out CellRect rect)
    {
        var found = _structures.TryGetValue(id, out var structure);
        rect = structure.Rect;
        return found;
    }

    /// <summary>Builds the field of <paramref name="e"/>: ground, grid, obstacles, a siege's fortifications and the stacks as they start.</summary>
    internal void Build(BattleStarted e, BattleState battle, GraphicsLevel graphics, SceneryModels? reuse)
    {
        var timer = LaunchArguments.PerfBattle is null ? null : System.Diagnostics.Stopwatch.StartNew();
        var land = new BattleLandscape(battle.Terrain, battle.Location, e.Width, e.IsAmbush, e.Siege, e.Obstacles);
        _builder.Begin();
        _builder.Scenery = new BattleScenery(field, land, graphics, reuse);
        _builder.Scenery.Build(e.Width, e.Height);
        var ground = timer?.Elapsed.TotalMilliseconds ?? 0;
        Grid = new BattleGridSurface(field, e.Width, e.Height, land.BrightColumns);
        foreach (var obstacle in e.Obstacles)
        {
            _builder.Obstacle(obstacle);
        }

        if (e.Siege is { } layout)
        {
            foreach (var (structure, node) in _builder.Siege(layout))
            {
                _structures[structure.Structure] = (structure.Rect, node);
            }
        }

        var structures = timer?.Elapsed.TotalMilliseconds ?? 0;
        _spacing.Clear();
        foreach (var side in new[] { BattleSide.Attacker, BattleSide.Defender })
        {
            _spacing[side] = BattleMotion.Spacing(battle, side);
            PlaceCommander(battle, side);
        }

        foreach (var info in e.Units)
        {
            var unit = battle.GetUnit(info.Unit);
            var view = CreateUnit(info, unit.Creature, unit.Owner);
            view.Visible = info.Count > 0;
            view.SetHealth(unit.TopHealth);
            if (unit.InKeep) view.SetKeepProtection(true);
        }

        if (timer is not null)
            GD.Print($"Battle build ms: ground={ground:F2} structures={structures - ground:F2} actors={timer.Elapsed.TotalMilliseconds - structures:F2}");

        if (OS.IsDebugBuild() && LaunchArguments.AutoInput is not null)
        {
            GD.Print($"Battle field: {e.Width}x{e.Height} fort={land.Fort} textures={graphics.ModelTextures}");
            if (e.Siege?.Structures.FirstOrDefault(s => s.Kind == SiegeStructureKind.Gate) is { } gate)
                GD.Print($"Battle gate: {(_structures[gate.Structure].Node.IsBreach ? "breached" : "standing")}");
            foreach (var unit in _units.Values.Where(u => u.Machine is null))
                GD.Print($"Battle actor: {unit.Creature.Id.Value} {unit.ModelKind}");
        }
    }

    // The flat apron outside each army has room between the far forecourt and the keep.
    // Keep commanders separate from units so they never enter picking, deployment or the turn queue.
    private void PlaceCommander(BattleState battle, BattleSide side)
    {
        var game = state();
        if (battle.Participant(side).Hero is not { } id || game.FindHero(id) is not { } hero ||
            MountedHero.Create(game, hero, SideColor(side), combat: true) is not { } rider) return;

        var left = side == BattleSide.Attacker;
        const float setback = 2.55f; // clear the outermost stack's health bar
        rider.Name = $"{side}Commander";
        rider.Position = BattleSpace.ToWorld(left ? -setback : battle.Width + setback, 6.8f);
        rider.RotationDegrees = new Vector3(0, left ? -9f : -171f, 0);
        field.AddChild(rider);
        _commanders[side] = MountedHero.PlayerOf(rider);
    }

    internal void SetAtmosphere(global::Godot.Environment environment, bool atmosphere, GraphicsLevel graphics)
    {
        if (_builder.Scenery is not { } scenery) return;
        var enabled = atmosphere && graphics != GraphicsLevel.Low;
        scenery.SetAtmosphere(enabled);
        AtmosphereView.BattleEnvironment(environment, enabled, graphics, scenery.Terrain);
    }

    internal void SetGraphics(GraphicsLevel graphics)
    {
        if (_builder.Scenery is not { } scenery)
        {
            return;
        }

        scenery.SetGraphics(graphics);
        foreach (var unit in _units.Values)
        {
            if (unit.Machine is null && unit.Rig == CreatureRig.None && scenery.Guard(unit.Creature.Id.Value) is { } model)
            {
                unit.ChangeGuard(model);
            }
        }
    }

    internal SceneryModels? Models => _builder.Scenery?.Models;

    /// <summary>Frees every piece of the field.</summary>
    public void Clear()
    {
        _builder.Scenery?.Release();
        field.ClearChildren();
        Grid = null;
        _builder.End();

        _units.Clear();
        _commanders.Clear();
        _structures.Clear();
        _planned.Clear();
        _zones.Clear();
    }

    internal void Effects(IEvent e)
    {
        if (_builder.Effects is { } effects) BattleEffects.Play(effects, e, this, state().Spells);
    }

    internal void StopEffects()
    {
        _builder.Effects?.ClearChildren();
        foreach (var unit in _units.Values) unit.ResetPose();
        foreach (var structure in _structures.Values) structure.Node.Scale = Vector3.One;
    }

    // Only consult planned cells after the queue has caught up with them.
    internal void FitReadouts()
    {
        foreach (var unit in _units.Values)
        {
            if (!unit.CloseRanks || !unit.HasModel || !unit.Visible) continue;
            var strip = BattleMotion.ReadoutStrip(_planned[unit.Unit], unit.Side);
            unit.KeepReadoutOnPlate(Occupied(strip));
        }

        bool Occupied(CellRect strip)
        {
            foreach (var (id, rect) in _planned)
            {
                if (strip.Intersects(rect) && _units[id].Visible) return true;
            }

            return false;
        }
    }

    /// <summary>Rings the active stack (or none).</summary>
    public void SetActive(int? unit)
    {
        foreach (var view in _units.Values)
        {
            view.Active = view.Unit == unit;
        }
    }

    /// <summary>A field zone (ADR-149) on the field, kept by id until it expires.</summary>
    public void AddZone(int id, string spell, CellRect rect)
    {
        _zones[id] = BattleZoneView.Build(field, id, spell, rect);
        if (OS.IsDebugBuild() && LaunchArguments.AutoInput is not null)
            GD.Print($"Battle zones: {_zones.Count} after {spell}");
    }

    /// <summary>A summon's creatures appear at their placement, or an own summoned stack grows (ADR-120).</summary>
    public void OnSummoned(BattleUnitSummoned e) => Arrival(e, e.Unit);
    public void OnCopied(BattleUnitCopied e) => Arrival(e, e.Unit);
    public void OnRaised(BattleUnitRaised e) => Arrival(e, e.Unit);
    public void OnSplit(BattleUnitSplit e) => Arrival(e, e.Unit);

    // Register the destination immediately. A subsequent event may already address this stack
    // while an earlier shot is playing. Reveal it only when its own event reaches the queue.
    private void Arrival(IEvent e, BattleUnitInfo info)
    {
        if (!_units.TryGetValue(info.Unit, out var view))
        {
            view = CreateUnit(info, state().Creatures.Get(info.Creature), info.Side, arrival: true);
            view.Visible = false;
        }

        Step(null, Then(e, () =>
        {
            if (e is BattleUnitSplit split && _units.TryGetValue(split.From, out var from))
            {
                from.SetCount(split.FromCount);
            }

            view.SetCount(info.Count);
            view.Visible = true;
        }));
    }

    public void OnZoneCreated(BattleZoneCreated e) => Step(null, Then(e, () => AddZone(e.Zone, e.Spell.Value, e.Rect)));

    /// <summary>Rubble a spell left (Meteor Shower III, ADR-177) stands on the field from now on.</summary>
    public void OnRubbleFell(BattleRubbleFell e) => Step(null, Then(e, () =>
    {
        foreach (var rubble in e.Rubble)
        {
            _builder.Obstacle(rubble);
        }
    }));

    public void OnZoneExpired(BattleZoneExpired e) => Step(null, Then(e, () =>
    {
        if (_zones.Remove(e.Zone, out var node))
        {
            node.QueueFree();
        }
    }));

    public void OnLeftKeep(BattleUnitLeftKeep e) => Step(null, Then(e, () =>
    {
        if (_units.TryGetValue(e.Unit, out var view)) view.SetKeepProtection(false);
    }));

    /// <summary>A stack taken over or let go (ADR-150) takes its new side's colour.</summary>
    public void OnSideChanged(BattleUnitSideChanged e) => Step(null, Then(e, () =>
    {
        if (_units.TryGetValue(e.Unit, out var view))
        {
            view.SetSide(e.Side, SideColor(e.Side));
        }
    }));

    /// <summary>The end state <paramref name="apply"/> followed by <paramref name="e"/>'s log line (taken now, raised when the step plays).</summary>
    public Action Then(IEvent e, Action apply)
    {
        var line = Line(e);
        return () =>
        {
            apply();
            Narrate(line);
        };
    }

    /// <summary>The log line of <paramref name="e"/>; every event the view narrates has one.</summary>
    public string Line(IEvent e) => narrator.Line(e) ?? string.Empty;

    public void OnMoved(BattleUnitMoved e)
    {
        if (!_units.TryGetValue(e.Unit, out var view))
        {
            return;
        }

        var rect = new CellRect(e.To.X, e.To.Y, view.Width, view.Height);
        _planned[e.Unit] = rect;
        var cells = Math.Max(Math.Abs(e.To.X - e.From.X), Math.Abs(e.To.Y - e.From.Y));
        var from = BattleSpace.Center(new CellRect(e.From.X, e.From.Y, view.Width, view.Height));
        var to = BattleSpace.Center(rect);
        Step(
            t => Animations.Travel(t, view, from, to, Mathf.Clamp(cells * 0.05f, 0.15f, 0.6f)),
            () =>
            {
                view.Position = to;
                view.ResetPose();
                SceneryBatch.Refresh(field.GetViewport());
            });
    }

    /// <summary>A stack a move spell took (ADR-151) sinks out of sight and rises at its new place.</summary>
    public void OnTeleported(BattleUnitTeleported e)
    {
        if (!_units.TryGetValue(e.Unit, out var view))
        {
            return;
        }

        var rect = new CellRect(e.To.X, e.To.Y, view.Width, view.Height);
        var from = BattleSpace.Center(_planned[e.Unit]);
        _planned[e.Unit] = rect;
        var line = Line(e);
        Step(
            t => Animations.Transit(t, view, from, BattleSpace.Center(rect)),
            () =>
            {
                view.ResetPose();
                view.Position = BattleSpace.Center(rect);
                SceneryBatch.Refresh(field.GetViewport());
                Narrate(line);
            });
    }

    /// <summary>A stack placed elsewhere during deployment jumps there.</summary>
    public void OnDeployed(BattleUnitDeployed e)
    {
        if (!_units.TryGetValue(e.Unit, out var view))
        {
            return;
        }

        var rect = new CellRect(e.To.X, e.To.Y, view.Width, view.Height);
        _planned[e.Unit] = rect;
        Step(null, () =>
        {
            view.Position = BattleSpace.Center(rect);
            SceneryBatch.Refresh(field.GetViewport());
        });
    }

    public void OnAttacked(BattleUnitAttacked e)
    {
        if (!_units.TryGetValue(e.Attacker, out var attacker) || !_units.TryGetValue(e.Target, out var target))
        {
            return;
        }

        var from = BattleSpace.Center(_planned[e.Attacker]);
        var to = BattleSpace.Center(_planned[e.Target]);
        var line = Line(e);
        Step(
            t =>
            {
                var direction = (to - from).Normalized();
                if (e.Kind is BattleAttackKind.Ranged or BattleAttackKind.RangedRetaliation)
                {
                    var launch = from + attacker.Launch(direction);
                    Animations.Shot(t, launch, to + target.CenterOffset, Mathf.Clamp(from.DistanceTo(to) * 0.05f, 0.15f, 0.45f), attacker, direction);
                }

                var striker = e.Kind is BattleAttackKind.Melee or BattleAttackKind.Retaliation ? attacker : null;
                var caption = e.Luck switch { HitLuck.Lucky => Texts.Line("map.battle-stage.lucky", ("killed", e.Killed)),
                    HitLuck.Unlucky => Texts.Line("map.battle-stage.unlucky", ("killed", e.Killed)), _ => $"-{e.Killed}" };
                Animations.Hit(t, target, caption, to, direction, striker);
            },
            () =>
            {
                target.SetCount(e.RemainingCount);
                target.SetHealth(e.TopHealth);
                Narrate(line);
            });
    }

    /// <summary>The healing tent: a green number over the healed stack and a log line.</summary>
    public void OnHealed(BattleUnitHealed e)
    {
        if (!_units.TryGetValue(e.Unit, out var view))
        {
            return;
        }

        var at = BattleSpace.Center(_planned[e.Unit]) + (Vector3.Up * ((view.BodyHeight * 2) + 0.4f));
        var line = Line(e);
        Step(
            t => Animations.Caption(t, $"+{e.Healed}", at, 0.3f, 0.1f, new Color(0.45f, 1f, 0.45f)),
            () =>
            {
                view.SetHealth(e.TopHealth);
                Narrate(line);
            });
    }

    /// <summary>The siege engine's shot at a structure (ADR-106): a projectile and a shudder, or a miss; a destroyed structure falls to rubble.</summary>
    public void OnStructureShot(SiegeStructureShot e)
    {
        if (!_units.TryGetValue(e.Machine, out var machine) || !_structures.TryGetValue(e.Structure, out var structure))
        {
            return;
        }

        var from = BattleSpace.Center(_planned[e.Machine]) + machine.Launch(Vector3.Right);
        var to = BattleSpace.Center(structure.Rect) + (Vector3.Up * 0.5f);
        var line = Line(e);
        Step(
            t =>
            {
                var impact = e.Hit ? to : to + (Vector3.Up * 1.8f) + (Vector3.Right * 1.6f);
                Animations.Shot(t, from, impact, Mathf.Clamp(from.DistanceTo(to) * 0.05f, 0.2f, 0.5f), machine);
                if (e.Hit)
                {
                    t.TweenCallback(Callable.From(() => BattleEffects.Land(_builder.Effects!, BattleSpace.Center(structure.Rect), e.Health == 0)));
                    BattleAnimations.Shudder(t, structure.Node, new Vector3(1.08f, 0.92f, 1.08f));
                }
            },
            () =>
            {
                structure.Node.ShowHealth(e.Health);

                Narrate(line);
            });
    }

    /// <summary>A stack's blow at the gate or Earthquake's shake of a wall section (ADR-120): a shudder; a destroyed structure falls to rubble.</summary>
    public void OnStructureDamaged(SiegeStructureDamaged e)
    {
        if (!_structures.TryGetValue(e.Structure, out var structure))
        {
            return;
        }

        var line = Line(e);
        Step(
            t => BattleAnimations.Shudder(t, structure.Node, new Vector3(1.06f, 0.94f, 1.06f)),
            () =>
            {
                structure.Node.ShowHealth(e.Health);

                Narrate(line);
            });
    }

    /// <summary>A tower's shot at a stack or the moat's damage to one that entered it (ADR-106).</summary>
    public void OnSiegeDamaged(BattleUnitSiegeDamaged e)
    {
        if (!_units.TryGetValue(e.Unit, out var target))
        {
            return;
        }

        var to = BattleSpace.Center(_planned[e.Unit]);
        var tower = e.Structure is { } id && _structures.TryGetValue(id, out var found) ? found : ((CellRect Rect, BattleFortification Node)?)null;
        var line = Line(e);
        Step(
            t =>
            {
                if (tower is { } shooter)
                {
                    Animations.Shot(t, shooter.Node.FiringPort, to + target.CenterOffset, 0.35f);
                }

                Animations.Hit(t, target, $"-{e.Killed}", to);
            },
            () =>
            {
                target.SetCount(e.RemainingCount);
                target.SetHealth(e.TopHealth);
                Narrate(line);
            });
    }

    public void OnSpellCast(BattleSpellCast e, Action release)
    {
        // Sample the clip on the battle clock, including changes of speed during the gesture.
        // Only a hero's cast raises this event. Creature abilities never move the commander.
        const float releaseTime = .45f;
        var caster = _commanders.GetValueOrDefault(e.Side);
        Step(t =>
        {
            if (caster is not null)
            {
                t.TweenCallback(Callable.From(() => caster.Play("Cast", customSpeed: 0f)));
                t.TweenMethod(Callable.From<float>(u => caster.Seek(u, update: true)), 0f, releaseTime, releaseTime);
            }
            t.TweenCallback(Callable.From(release));
            if (caster is not null)
                t.TweenMethod(Callable.From<float>(u => caster.Seek(u, update: true)), releaseTime, 1f, 1f - releaseTime);

            // Land at the end of recovery so damage and rubble still follow the impact.
            if (e is { Spell.Value: "chaos.meteor-shower", Cell: { } cell })
                BattleEffects.Meteors(caster is null ? t : t.Parallel(), _builder.Effects!, BattleSpace.ToWorld(cell),
                    caster is null ? .25f : 1f - releaseTime);
        }, Then(e, () =>
        {
            // A flush can end the gesture early. Settle the arms before resuming idle.
            if (caster?.AssignedAnimation != "Cast") return;
            caster.Seek(1, update: true);
            caster.Play("Idle");
        }));
    }

    /// <summary>A spell's damage to a stack (ADR-110): the stack flashes and shows its losses.</summary>
    public void OnSpellDamaged(BattleUnitSpellDamaged e)
    {
        if (!_units.TryGetValue(e.Unit, out var target))
        {
            return;
        }

        var to = BattleSpace.Center(_planned[e.Unit]);
        var line = Line(e);
        Step(
            t => Animations.Hit(t, target, $"-{e.Killed}", to),
            () =>
            {
                target.SetCount(e.RemainingCount);
                target.SetHealth(e.TopHealth);
                Narrate(line);
            });
    }

    /// <summary>Morale shows as a caption over the unit and a log line.</summary>
    public void OnMorale(BattleMoraleTriggered e)
    {
        if (!_units.TryGetValue(e.Unit, out var view))
        {
            return;
        }

        var caption = e.Effect switch
        {
            MoraleEffect.ExtraAction => Texts.Line("map.battle-stage.morale"),
            MoraleEffect.Haste => Texts.Line("map.battle-stage.eager"),
            MoraleEffect.SkipTurn => Texts.Line("map.battle-stage.freezes"),
            MoraleEffect.Slow => Texts.Line("map.battle-stage.hesitant"),
            _ => string.Empty,
        };
        var line = Line(e);
        var at = BattleSpace.Center(_planned[e.Unit]) + (Vector3.Up * ((view.BodyHeight * 2) + 0.6f));
        Step(t => Animations.Caption(t, caption, at, 0.5f, 0.2f), () => Narrate(line));
    }

    private BattleUnitView CreateUnit(BattleUnitInfo info, Core.Domain.Creatures.CreatureDefinition creature, BattleSide owner, bool arrival = false)
    {
        var timer = arrival && LaunchArguments.PerfBattle is not null ? System.Diagnostics.Stopwatch.StartNew() : null;
        var rig = info.Machine is null ? CreaturePose.RigFor(info.Creature.Value) : CreatureRig.None;
        var guard = info.Machine is null && rig == CreatureRig.None ? _builder.Scenery?.Guard(info.Creature.Value) : null;
        var lookup = timer?.Elapsed.TotalMilliseconds ?? 0;
        var view = new BattleUnitView
        {
            Guard = guard,
            Rig = rig,
            Spacing = _spacing[owner],
        };
        view.Bind(info.Unit, info.Side, creature, info.Count, info.Width, info.Height, SideColor(info.Side), info.Machine);
        view.Position = BattleSpace.Center(info.Rect);
        field.AddChild(view);
        _units[info.Unit] = view;
        _planned[info.Unit] = info.Rect;
        if (timer is not null)
            GD.Print($"Battle arrival ms: creature={info.Creature.Value} guard={lookup:F2} mount={timer.Elapsed.TotalMilliseconds - lookup:F2}");
        return view;
    }

    /// <summary>A martyr takes its share of a blow (Martyrdom, ADR-152): it flashes and shows its losses.</summary>
    public void OnShielded(BattleUnitShielded e)
    {
        if (!_units.TryGetValue(e.Martyr, out var martyr))
        {
            return;
        }

        var line = Line(e);
        Step(
            t => BattleAnimations.Flash(t, martyr),
            () =>
            {
                martyr.SetCount(e.RemainingCount);
                martyr.SetHealth(e.TopHealth);
                Narrate(line);
            });
    }

    /// <summary>A Phoenix rises from its ashes (ADR-120).</summary>
    public void OnReborn(BattleUnitReborn e) => Rise(e, e.Unit, e.Count, null);

    public void OnRevived(BattleUnitRevived e) => Rise(e, e.Unit, e.Count, e.TopHealth);

    private void Rise(IEvent e, int id, int count, int? health)
    {
        if (!_units.TryGetValue(id, out var view)) return;
        Step(
            t =>
            {
                t.TweenCallback(Callable.From(() =>
                {
                    view.HideReadout();
                    view.Visible = true;
                    if (health is null) view.Scale = Vector3.One * 0.30f;
                }));
                t.TweenProperty(view, TweenPaths.Scale, Vector3.One, 0.3f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                t.Parallel().TweenMethod(Callable.From<float>(u =>
                {
                    view.Pose(Vector3.Up * (0.32f * BattleMotion.Arc(u)), 0, beat: CreaturePose.Wingbeat(u, 0.30f));
                    var strength = Math.Min(u, 1 - u) * 6;
                    if (view.Creature.IsFlying)
                        view.Animate(new CreatureTravel(view.Style, u, 0, .30f, true), strength);
                    else
                        view.Animate(new CreatureReaction(view.Style, 1 - u, false), strength);
                }), 0f, 1f, 0.30f);
            },
            Then(e, () =>
            {
                view.Visible = true;
                view.ResetPose();
                view.SetCount(count);
                view.SetHealth(health ?? view.Creature.Health);
            }));
    }

    public void OnDied(BattleUnitDied e)
    {
        if (!_units.TryGetValue(e.Unit, out var view))
        {
            return;
        }

        var line = Line(e);
        Step(
            t =>
            {
                t.TweenCallback(Callable.From(view.HideReadout));
                t.TweenMethod(Callable.From<float>(view.Fall), 0f, 1f, 0.3f);
            },
            () =>
            {
                view.Visible = false;
                view.ResetPose();
                view.Scale = Vector3.One * 0.25f;
                Narrate(line);
            });
    }

    private void Step(Action<Tween>? animate, Action apply) => step(animate, apply);

    private void Narrate(string line) => narrate(line);

    private Color SideColor(BattleSide side) => sideColor(side);
}
