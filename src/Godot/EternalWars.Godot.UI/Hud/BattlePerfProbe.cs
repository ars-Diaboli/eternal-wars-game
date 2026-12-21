using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared;
using EternalWars.Godot.Shared.Battle;
using EternalWars.Godot.Shared.Effects;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>Real-time field and siege runs. Each yield names the frame about to be drawn.
/// Keep reporting and sorting off the measured path. All gameplay goes through the session.</summary>
public partial class BattlePerfProbe : Node
{
    private readonly record struct Sample(int Cycle, string Phase, ulong Frame, double Ms, double Cpu, double Gpu,
        RenderLoad Load, long Resources, ulong Textures, ulong Buffers, PipelineCounts Compiled, bool FirstDamage);
    private PipelineCounts _pipelines;
    private bool _firstDamage;
    private readonly List<Sample> _samples = new(8192);
    private readonly List<string> _spellNotes = [];
    private IEnumerator<string> _steps = null!;
    private Action<string> _writeReport = null!;
    private Action<string, byte[]> _writeCapture = null!;
    private string _description = "";
    private Action<int> _quit = null!;
    private ulong _last;
    private int _cycle;

    public void Bind(Action<string> writeReport, Action<string, byte[]> writeCapture, string fixture, Action start, Func<bool> loading,
        Func<(GameSession Session, BattleView3D View)> game, Action leave, Action<int> quit)
    {
        _quit = quit;
        _writeReport = writeReport;
        _writeCapture = writeCapture;
        _steps = Run(fixture, start, loading, game, leave).GetEnumerator();
        Engine.MaxFps = 0;
        ProcessPriority = int.MinValue;
        var size = GameTimings.OutputSize(LaunchArguments.PerfProfile) ?? (2560, 1440);
        var window = GetWindow();
        window.ContentScaleSize = new Vector2I(size.Width, size.Height);
        window.ContentScaleAspect = Window.ContentScaleAspectEnum.Keep;
        window.ContentScaleMode = Window.ContentScaleModeEnum.Viewport;
        RenderLoads.MeasureRenderTimes(GetViewport());
    }

    public override void _Process(double delta)
    {
        try
        {
            var now = Time.GetTicksUsec();
            var pipelines = PipelineCounts.Now();
            if (_last != 0 && _steps.Current.Length > 0)
            {
                var viewport = GetViewport();
                var (gpu, cpu) = RenderLoads.RenderTimes(viewport);
                _samples.Add(new(_cycle, _steps.Current, Engine.GetProcessFrames() - 1, (now - _last) / 1000d,
                    cpu, gpu, RenderLoads.Sample(0, viewport), (long)Performance.GetMonitor(Performance.Monitor.ObjectResourceCount),
                    RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed),
                    RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.BufferMemUsed), pipelines - _pipelines, _firstDamage));
            }
            _firstDamage = false;
            _pipelines = pipelines;
            _last = now;
            if (_steps.MoveNext()) return;
            _writeCapture("frames.csv", System.Text.Encoding.UTF8.GetBytes(string.Join(System.Environment.NewLine, Trace())));
            _writeReport(string.Join(System.Environment.NewLine, Lines()) + System.Environment.NewLine);
            End(0);
        }
        catch (Exception e)
        {
            GD.PrintErr(e);
            End(4);
        }
    }

    private void End(int code)
    {
        SetProcess(false);
        _steps.Dispose();
        ViewportTiming.Set(GetViewport().GetViewportRid(), ViewportTiming.Consumer.Probe, false);
        _quit(code);
    }

    private IEnumerable<string> Run(string fixture, Action start, Func<bool> loading,
        Func<(GameSession Session, BattleView3D View)> game, Action leave)
    {
        var spells = fixture.Equals("Spells", StringComparison.OrdinalIgnoreCase);
        var siege = spells || fixture.Equals("Siege", StringComparison.OrdinalIgnoreCase);
        for (_cycle = 1; _cycle <= LaunchArguments.PerfRestarts; _cycle++)
        {
            for (var i = 0; i < 30; i++) yield return "";
            start();
            for (var i = 0; i < 60 || loading(); i++) yield return "";
            var (session, view) = game();
            foreach (var phase in Cycle(fixture, siege, spells, session, view)) yield return phase;
            leave();
            for (var i = 0; i < 60; i++) yield return "";
            yield return "menu";
        }
    }

    private IEnumerable<string> Cycle(string fixture, bool siege, bool spells, GameSession session, BattleView3D view)
    {
        var exit = LaunchArguments.PerfBattleExit;
        var player = session.State.CurrentPlayer.Id;
        void Execute(GameCommand command) => session.Execute(command).ThrowIfRejected();
        _description = $"profile     {LaunchArguments.PerfProfile}, {fixture}, {GetViewport().GetVisibleRect().Size}, seed {LaunchArguments.Seed}, exit {exit}";
        var mapCamera = GetViewport().GetCamera3D();
        // In the verification run only the local script plays, independently of the observer.
        var views = view.Watching ? new BattleViews(view, session, _writeCapture) : null;
        if (views is not null) _description += ", read-only camera verification (includes frame capture)";
        for (var i = 0; i < 60; i++) yield return "map";
        if (exit == "map") yield break;
        Execute(new StepHeroCommand(player, new HeroId(1), siege ? Direction.North : Direction.East));
        if (fixture.Equals("Deployment", StringComparison.OrdinalIgnoreCase))
        {
            _description += OS.GetCmdlineUserArgs().Contains("--no-battle-prefetch") ? ", prefetch off" : ", prefetch on";
            yield return "prompt";
            if (view.IsOpen || view.Seats.WidthChooser != player) throw new InvalidOperationException("Missing Tactics choice.");
            var until = Time.GetTicksMsec() + 500;
            do { yield return "choice"; } while (Time.GetTicksMsec() < until);
            Execute(new ChooseBattleWidthCommand(player, 34));
        }
        yield return "entry";
        if (!view.IsOpen || session.State.Battle is not { } battle || siege != (battle.Siege is not null))
            throw new InvalidOperationException("The scripted step did not open the expected battle.");
        while (view.IsBusy) yield return "opening";
        for (var i = 0; i < 60; i++) yield return "settle";
        for (var i = 0; i < 180; i++) yield return "idle";
        views?.Check(view, _cycle, "opening");
        if (exit == "entry") yield break;

        var action = spells ? Spells(battle, view, player, Execute) : Fight(battle, view, views?.Script, player, Execute);
        foreach (var phase in action) yield return phase;
        views?.Check(view, _cycle, "hit");
        if (exit == "shot") yield break;

        foreach (var phase in Finish(view, views, player, Execute, mapCamera, spells ? battle : null)) yield return phase;
    }

    private IEnumerable<string> Finish(BattleView3D view, BattleViews? views, PlayerId player,
        Action<GameCommand> execute, Camera3D mapCamera, BattleState? spells)
    {
        var exit = LaunchArguments.PerfBattleExit;
        // Exercise the same reconstruction used on loading an ongoing battle.
        view.Restore();
        views?.Restore();
        yield return "restore";
        if (!view.IsOpen || view.IsBusy || (views?.Script.Commander ?? view.Commander) != player) throw new InvalidOperationException("Restore lost command.");
        for (var i = 0; i < 60; i++) yield return "restored";
        views?.Check(view, _cycle, "restore");
        if (spells is not null)
        {
            CheckSpells(spells, view);
            if (OS.GetCmdlineUserArgs().Contains("--spell-frames"))
            {
                // Allow the battle reveal to finish even at uncapped frame rates.
                var until = Time.GetTicksMsec() + 400;
                while (Time.GetTicksMsec() < until) yield return "";
                Capture(view, $"spells-{_cycle}-restore.png", _writeCapture);
            }
        }
        if (exit == "restore") yield break;
        execute(new AutoResolveBattleCommand(player));
        if (view.Watching) view.FinishAnimations();
        do { yield return "resolve"; } while (view.IsBusy);
        if (view.Result is null) throw new InvalidOperationException("Missing combat result.");
        views?.Check(view, _cycle, "result");
        if (exit == "result") yield break;
        view.Close();
        yield return "return";
        if (GetViewport().GetCamera3D() != mapCamera || view.Camera.Current) throw new InvalidOperationException("Map camera not restored.");
        for (var i = 0; i < 90; i++) yield return "after";
        views?.Check(view, _cycle, "return");
    }

    private IEnumerable<string> Spells(BattleState battle, BattleView3D view, PlayerId player, Action<GameCommand> execute)
    {
        var capture = OS.GetCmdlineUserArgs().Contains("--spell-frames");
        if (capture) _description += ", includes frame capture";
        if (view.Speed != AnimationSpeed.Normal) throw new InvalidOperationException("Spell timings require normal battle speed.");
        var target = battle.LivingUnits.First(u => u.Side == BattleSide.Defender && !u.IsMachine).Position;
        (string Phase, string Spell, CellPosition Cell)[] casts =
        [
            ("meteor", "chaos.meteor-shower", target),
            ("summon", "nature.summon-pack", new(10, 12)),
            ("fire", "chaos.fire-wall", new(13, 9)),
            ("thorns", "nature.thornwall", new(17, 15)),
            ("darkness", "shadow.darkness", new(21, 8)),
        ];
        foreach (var (phase, spell, cell) in casts)
        {
            if (battle.HasCastThisRound(BattleSide.Attacker))
            {
                foreach (var frame in AdvanceRound(battle, view, player, execute)) yield return frame;
                for (var i = 0; i < 30; i++) yield return "advance";
            }
            var command = new BattleCastCommand(player, new SpellId(spell), battle.UnitAt(cell)?.Id, cell);
            foreach (var frame in Cast(view, phase, command, execute, capture))
                yield return frame;
        }

        CheckSpells(battle, view);
        if (capture) Capture(view, $"spells-{_cycle}-zones.png", _writeCapture);
        var until = Time.GetTicksMsec() + (ulong)(LaunchArguments.PerfSeconds * 1000);
        for (var i = 0; i < 180 || Time.GetTicksMsec() < until; i++) yield return "zones";
    }

    private static void CheckSpells(BattleState battle, BattleView3D view)
    {
        var units = view.GetNode<Node3D>("Field").GetChildren().OfType<BattleUnitView>();
        if (!battle.LivingUnits.Any(u => u.IsSummoned && units.Any(v => v.Unit == u.Id && v.IsVisibleInTree())) ||
            battle.Zones.Count != 3 || battle.Zones.Any(z => !view.ShowsZone(z.Id)))
            throw new InvalidOperationException($"Expected a live summon and three mounted zones in round {battle.Round}.");
    }

    private static IEnumerable<string> AdvanceRound(BattleState battle, BattleView3D view, PlayerId player, Action<GameCommand> execute)
    {
        // Skip animations only while defending between measured casts.
        var speed = view.Speed;
        try
        {
            view.Speed = AnimationSpeed.Instant;
            var round = battle.Round;
            for (var i = 0; battle.Round == round || view.Commander != player; i++)
            {
                if (i >= 60 || view.Result is not null || !view.IsOpen)
                    throw new InvalidOperationException($"Cannot advance round {round}: round={battle.Round}, busy={view.IsBusy}, active={battle.ActiveUnit?.Id}.");
                // Automatic responses can finish on a later tick even at Instant speed.
                if (view.Commander == player) execute(new BattleDefendCommand(player));
                else yield return "advance";
            }
        }
        finally { view.Speed = speed; }
    }

    private IEnumerable<string> Cast(BattleView3D view, string phase, BattleCastCommand command, Action<GameCommand> execute, bool capture)
    {
        var before = PipelineCounts.Now();
        ulong? impact = null;
        void Played(IEvent e)
        {
            if (impact is not null || e is not BattleUnitSpellDamaged hit || hit.Spell != command.Spell) return;
            impact = Time.GetTicksUsec();
            _firstDamage = true;
        }
        view.Played += Played;
        try
        {
            var start = Time.GetTicksUsec();
            execute(command);
            var elapsed = Time.GetTicksUsec() - start;
            yield return phase + "-cast";
            var captured = false;
            var landed = false;
            do
            {
                if (capture && !landed && impact is not null)
                {
                    Capture(view, $"spells-{_cycle}-impact.png", _writeCapture);
                    landed = true;
                }
                if (capture && !captured && Time.GetTicksUsec() - start >= (phase == "meteor" ? 185_000UL : 100_000UL))
                {
                    Capture(view, $"spells-{_cycle}-{phase}.png", _writeCapture);
                    captured = true;
                }
                yield return phase;
            } while (view.IsBusy || Time.GetTicksUsec() - start < 1_000_000);
            if (phase == "meteor" && (impact is null || impact - start < 150_000))
                throw new InvalidOperationException("Meteor Shower missed or applied damage before landing.");
            var timing = impact is { } hit ? $", first damage {(hit - start) / 1000d:F2} ms" : "";
            _spellNotes.Add(FormattableString.Invariant(
                $"cycle {_cycle} {phase} pipelines: {PipelineCounts.Now() - before}{timing}, command {elapsed / 1000d:F2} ms"));
        }
        finally { view.Played -= Played; }
    }

    private static IEnumerable<string> Fight(BattleState battle, BattleView3D view, BattleSeats? script, PlayerId player, Action<GameCommand> execute)
    {
        // Use the ordinary zoom input. Start and finish at the default distance.
        foreach (var direction in new[] { -4, 10, -6 })
        {
            using var wheel = new InputEventMouseButton
            {
                Pressed = true, ButtonIndex = direction < 0 ? MouseButton.WheelUp : MouseButton.WheelDown,
            };
            for (var step = 0; step < Math.Abs(direction); step++)
            {
                view._UnhandledInput(wheel);
                for (var i = 0; i < 5; i++) yield return "zoom";
            }
        }

        for (var turn = 0; ; turn++)
        {
            if (turn >= 8 || battle.ActiveUnit is not { } active || (script?.Commander ?? view.Commander) != player)
                throw new InvalidOperationException("No controllable shot in fixture.");
            var shot = false;
            if (battle.Siege is { } fort && active.Machine == WarMachineKind.Ballista)
            {
                execute(new BattleShootStructureCommand(player, fort.Gate.Id));
                shot = true;
            }
            else if (battle.Siege is null && battle.LivingUnits.FirstOrDefault(u => BattleGrid.CanShoot(battle, active, u, out _)) is { } target)
            {
                execute(new BattleShootCommand(player, target.Id));
                shot = true;
            }
            else execute(new BattleDefendCommand(player));
            do { yield return shot ? "shot" : "fight"; } while (view.IsBusy);
            if (shot) break;
        }

        if (battle.Siege?.Gate.IsStanding == true) throw new InvalidOperationException("Expected a gate breach.");
        for (var i = 0; i < 45; i++) yield return "after-hit";
    }

    private sealed class BattleViews
    {
        private readonly BattleView3D _hidden = new() { PlaysHere = _ => false };
        private readonly Action<string, byte[]> _save;
        private int _attached;
        private bool _sawShot;
        public BattleSeats Script { get; }

        public BattleViews(BattleView3D view, GameSession session, Action<string, byte[]> save)
        {
            _save = save;
            // A second view on the same live event stream represents a host where
            // neither combatant has a seat. Catch even transient construction.
            Script = session.Queries.Seats();
            view.GetParent().AddChild(_hidden);
            _hidden.Bind(session);
            _hidden.GetNode<Node3D>("Field").ChildEnteredTree += _ => _attached++;
            view.Played += e =>
            {
                if (session.State.Battle?.Siege is null ? e is BattleUnitAttacked { Kind: BattleAttackKind.Ranged } : e is SiegeStructureShot)
                    _sawShot = view.Camera.Current && view.Visible;
            };
        }

        public void Restore() => _hidden.Restore();

        public void Check(BattleView3D view, int cycle, string phase)
        {
            if (_attached != 0 || _hidden.IsOpen || _hidden.Visible || _hidden.Camera.Current || _hidden.Result is not null)
                throw new InvalidOperationException($"Hidden battle at {phase}: {_attached} field nodes attached.");
            if (phase == "opening") _sawShot = false;
            if (phase == "hit" && !_sawShot)
                throw new InvalidOperationException("The spectator camera missed the live shot. Use animated combat.");
            if (view.Seats.Commander is not null || view.Seats.Deployer is not null || view.Seats.WidthChooser is not null ||
                view.Seats.QuickCombatPlayer is not null || view.PlayedHere.Count != 0)
                throw new InvalidOperationException($"Spectator received control at {phase}.");
            if (phase != "return" && (!view.IsOpen || !view.Visible || !view.Camera.Current))
                throw new InvalidOperationException($"Spectator lost the battle camera at {phase}.");
            Capture(view, $"view-{cycle}-{phase}.png", _save);
            GD.Print($"Battle views: {phase}, hidden attachments={_attached}, camera={view.GetViewport().GetCamera3D().Name}");
        }
    }

    private IEnumerable<string> Trace()
    {
        yield return "cycle,phase,frame,ms,cpu_ms,gpu_ms,canvas,mesh,surface,draw,specialization,first_damage";
        foreach (var s in _samples)
        {
            var p = s.Compiled;
            yield return FormattableString.Invariant(
                $"{s.Cycle},{s.Phase},{s.Frame},{s.Ms:F3},{s.Cpu:F3},{s.Gpu:F3},{p.Canvas},{p.Mesh},{p.Surface},{p.Draw},{p.Specialization},{(s.FirstDamage ? 1 : 0)}");
        }
    }

    private static void Capture(BattleView3D view, string file, Action<string, byte[]> save)
    {
        using var image = view.GetViewport().GetTexture().GetImage();
        var png = image.SavePngToBuffer();
        if (png.Length == 0) throw new IOException($"Could not encode {file}.");
        save(file, png);
    }

    private IEnumerable<string> Lines()
    {
        yield return _description;
        foreach (var note in _spellNotes) yield return note;
        yield return "cycle phase frames total-ms fps frame-p50/p95 worst-ms@frame cpu-p50/p95 gpu-p50/p95 peak-draws shadows primitives shadow-primitives MiB nodes orphans resources textures-MiB buffers-MiB";
        foreach (var group in _samples.GroupBy(s => (s.Cycle, s.Phase)))
        {
            var worst = group.MaxBy(s => s.Ms);
            var peak = group.Select(s => s.Load).Aggregate((a, b) => a.Max(b));
            var frame = FrameStats.Of(group.Select(s => s.Ms).ToArray());
            var cpu = FrameStats.Of(group.Select(s => s.Cpu).ToArray());
            var gpu = FrameStats.Of(group.Select(s => s.Gpu).ToArray());
            yield return FormattableString.Invariant(
                $"{group.Key.Cycle} {group.Key.Phase,-10} {frame.Frames} {group.Sum(s => s.Ms):F2} {frame.MeanFps:F1} {frame.P50Ms:F2}/{frame.P95Ms:F2} {worst.Ms:F2}@{worst.Frame} {cpu.P50Ms:F2}/{cpu.P95Ms:F2} {gpu.P50Ms:F2}/{gpu.P95Ms:F2} {peak.DrawCalls} {peak.ShadowDrawCalls} {peak.Primitives} {peak.ShadowPrimitives} {peak.VideoMemoryBytes / 1048576d:F1} {peak.Nodes} {peak.OrphanNodes} {group.Max(s => s.Resources)} {group.Max(s => s.Textures) / 1048576d:F2} {group.Max(s => s.Buffers) / 1048576d:F2}");
        }
    }
}
