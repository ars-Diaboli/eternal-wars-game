using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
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
        RenderLoad Load, long Resources, ulong Textures, ulong Buffers);
    private readonly List<Sample> _samples = new(8192);
    private IEnumerator<string> _steps = null!;
    private Action<string> _writeReport = null!;
    private string _description = "";
    private Action<int> _quit = null!;
    private ulong _last;
    private int _cycle;

    public void Bind(Action<string> writeReport, string fixture, Action start, Func<bool> loading,
        Func<(GameSession Session, BattleView3D View)> game, Action leave, Action<int> quit)
    {
        _quit = quit;
        _writeReport = writeReport;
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
            if (_last != 0 && _steps.Current.Length > 0)
            {
                var viewport = GetViewport();
                var (gpu, cpu) = RenderLoads.RenderTimes(viewport);
                _samples.Add(new(_cycle, _steps.Current, Engine.GetProcessFrames() - 1, (now - _last) / 1000d,
                    cpu, gpu, RenderLoads.Sample(0, viewport), (long)Performance.GetMonitor(Performance.Monitor.ObjectResourceCount),
                    RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed),
                    RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.BufferMemUsed)));
            }
            _last = now;
            if (_steps.MoveNext()) return;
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
        var siege = fixture.Equals("Siege", StringComparison.OrdinalIgnoreCase);
        for (_cycle = 1; _cycle <= LaunchArguments.PerfRestarts; _cycle++)
        {
            for (var i = 0; i < 30; i++) yield return "";
            start();
            for (var i = 0; i < 60 || loading(); i++) yield return "";
            var (session, view) = game();
            foreach (var phase in Cycle(fixture, siege, session, view)) yield return phase;
            leave();
            for (var i = 0; i < 60; i++) yield return "";
            yield return "menu";
        }
    }

    private IEnumerable<string> Cycle(string fixture, bool siege, GameSession session, BattleView3D view)
    {
        var exit = LaunchArguments.PerfBattleExit;
        var player = session.State.CurrentPlayer.Id;
        void Execute(GameCommand command) => session.Execute(command).ThrowIfRejected();
        _description = $"profile     {LaunchArguments.PerfProfile}, {fixture}, {GetViewport().GetVisibleRect().Size}, seed {LaunchArguments.Seed}, exit {exit}";
        for (var i = 0; i < 60; i++) yield return "map";
        if (exit == "map") yield break;
        Execute(new StepHeroCommand(player, new HeroId(1), siege ? Direction.North : Direction.East));
        yield return "entry";
        if (!view.IsOpen || session.State.Battle is not { } battle || siege != (battle.Siege is not null))
            throw new InvalidOperationException("The scripted step did not open the expected battle.");
        while (view.IsBusy) yield return "opening";
        for (var i = 0; i < 60; i++) yield return "settle";
        for (var i = 0; i < 180; i++) yield return "idle";
        if (exit == "entry") yield break;

        foreach (var phase in Fight(battle, view, player, Execute)) yield return phase;
        if (exit == "shot") yield break;

        // Exercise the same reconstruction used on loading an ongoing battle.
        view.Restore();
        yield return "restore";
        if (!view.IsOpen || view.IsBusy || view.Commander != player) throw new InvalidOperationException("Restore lost command.");
        for (var i = 0; i < 60; i++) yield return "restored";
        if (exit == "restore") yield break;
        Execute(new AutoResolveBattleCommand(player));
        do { yield return "resolve"; } while (view.IsBusy);
        if (view.Result is null) throw new InvalidOperationException("Missing combat result.");
        if (exit == "result") yield break;
        view.Close();
        yield return "return";
        if (!GetViewport().GetCamera3D().Current || view.Camera.Current) throw new InvalidOperationException("Battle camera still active.");
        for (var i = 0; i < 90; i++) yield return "after";
    }

    private static IEnumerable<string> Fight(BattleState battle, BattleView3D view, PlayerId player, Action<GameCommand> execute)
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
            if (turn >= 8 || battle.ActiveUnit is not { } active || view.Commander != player)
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

    private IEnumerable<string> Lines()
    {
        yield return _description;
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
