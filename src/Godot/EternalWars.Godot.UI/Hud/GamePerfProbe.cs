using System.Diagnostics;
using System.Globalization;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>What the <see cref="GamePerfProbe"/> drives in the game (ADR-472).</summary>
/// <param name="Start">Starts the game on the timed map, every colour played by a person here (hot-seat).</param>
/// <param name="Contents">What the map holds, for the report: its size, levels, objects and the ground clutter drawn.</param>
/// <param name="Look">Turns the camera to a point of the map, given as a fraction of its width and height (0 to 1).</param>
/// <param name="EndTurn">Ends the current person's turn, as End turn does once answered; false when the game refused it.</param>
/// <param name="LastRebuild">How many objects the map view drew again and kept at its last change of viewer, every level summed.</param>
/// <param name="Batches">How many batches the map's object views draw with, every level summed.</param>
/// <param name="Busy">Whether the game still prepares in the background what it keeps (the town layouts, ADR-558): the settling waits for it.</param>
/// <param name="Switches">How many turns to hand over.</param>
/// <param name="Leave">Return to the menu between measurements.</param>
/// <param name="Quit">Shut down the game with the probe's exit code.</param>
/// <param name="Graphics">Active graphics preset for the video memory budget, including custom settings.</param>
public sealed record GamePerfHost(
    Action Start,
    Func<string> Contents,
    Action<Vector2> Look,
    Func<bool> EndTurn,
    Func<(int Redrawn, int Kept)> LastRebuild,
    Func<int> Batches,
    Func<bool> Busy,
    Action<int> Quit,
    Action Leave,
    GraphicsQuality Graphics,
    int Switches = 8);

/// <summary>
/// Times the game on a large map played hot-seat (ADR-472, <c>tools/perf-game.ps1</c>): starts it, lets it settle, times idle frames, glides the
/// camera over the map, then ends <see cref="GamePerfHost.Switches"/> turns one after another, timing each hand-over to the end of the frame that shows the next
/// person's map and the frames after it. Writes <see cref="GameTimings"/> to the report file and quits.
/// </summary>
public partial class GamePerfProbe : Node
{
    private const int StartFrames = 10;
    private const int SettleFrames = 60;
    private const int IdleFrames = 120;
    private const int PanFrames = 300;
    private const int AfterFrames = 30;
    private const int HandlersShown = 8; // the dearest handlers named on a switch's log line
    private const double DrawTimeoutMs = 60_000;

    private readonly List<double> _restarts = [];
    private readonly List<double> _menus = [];
    private readonly List<double> _idle = [];
    private readonly List<double> _panning = [];
    private readonly List<double> _switches = [];
    private readonly List<double> _after = [];
    private readonly List<double> _idleGpu = [];
    private readonly List<double> _idleCpu = [];
    private readonly List<double> _panGpu = [];
    private readonly List<double> _panCpu = [];
    private readonly Stopwatch _clock = new();
    private GamePerfHost _host = null!;
    private string _report = "";
    private Phase _phase;
    private int _frame;
    private int _inPhase;
    private ulong _lastTicks;
    private double _startedAt;
    private double _startMs;
    private float _idleScale;
    private float _panMinScale = float.MaxValue;
    private float _panMaxScale;
    private double _switchedAt;
    private double _commandMs;
    private Action? _waitingFor;
    private long _kept;
    private long _redrawn;
    private RenderLoad? _idleLoad;
    private RenderLoad? _panningPeak;
    private RenderLoad? _endLoad;

    private enum Phase
    {
        Start,
        Starting,
        Settling,
        Idle,
        Panning,
        Switching,
        After,
        Leaving,
        Restarting,
        Done,
    }

    /// <summary>Times the game <paramref name="host"/> starts and writes the report to <paramref name="report"/>.</summary>
    public void Bind(GamePerfHost host, string report)
    {
        _host = host;
        _report = report;
        if (GameTimings.OutputSize(LaunchArguments.PerfProfile) is { } output)
        {
            // A small desktop can clamp the game window. Freeze the reference output
            // while retaining the preset's own internal 3D scale and the real HUD.
            var window = GetWindow();
            window.ContentScaleSize = new Vector2I(output.Width, output.Height);
            window.ContentScaleAspect = Window.ContentScaleAspectEnum.Keep;
            window.ContentScaleMode = Window.ContentScaleModeEnum.Viewport;
        }
        Engine.MaxFps = 0; // as fast as it goes: the frame times are the work's (vsync is off on the command line)
        ProcessPriority = int.MinValue; // first in the frame: a frame's time runs from one start of a frame to the next
        _clock.Start();
    }

    public override void _Process(double delta)
    {
        var ticks = Time.GetTicksUsec();
        var frameMs = _lastTicks == 0 ? 0 : (ticks - _lastTicks) / 1000.0;
        _lastTicks = ticks;
        _frame++;
        _inPhase++;
        switch (_phase)
        {
            case Phase.Leaving when _inPhase >= SettleFrames:
                _menus.Add(RenderLoads.Sample(0, GetViewport()).VideoMemoryBytes / 1048576.0);
                Enter(Phase.Restarting);
                _startedAt = Now;
                try
                {
                    _host.Start();
                }
                catch (Exception e)
                {
                    Fail($"restarting the game threw {e.GetType().Name}: {e.Message}");
                }

                break;
            case Phase.Restarting when Now - _startedAt > DrawTimeoutMs:
                Fail("new game did not settle");
                break;
            case Phase.Restarting when _inPhase >= SettleFrames && !_host.Busy():
                _restarts.Add(RenderLoads.Sample(_host.Batches(), GetViewport()).VideoMemoryBytes / 1048576.0);
                if (_restarts.Count < LaunchArguments.PerfRestarts)
                {
                    Enter(Phase.Leaving);
                    _host.Leave();
                    break;
                }

                Finish();
                break;
            case Phase.Start when _frame >= StartFrames:
                RenderLoads.MeasureRenderTimes(GetViewport()); // the idle frames' drawing timed on the GPU and the CPU
                Enter(Phase.Starting);
                _startedAt = Now;
                try
                {
                    _host.Start();
                }
                catch (Exception e)
                {
                    Fail($"starting the game threw {e.GetType().Name}: {e.Message}");
                    return;
                }

                Await(Started);
                break;
            case Phase.Starting or Phase.Switching when Now - (_phase == Phase.Starting ? _startedAt : _switchedAt) > DrawTimeoutMs:
                Fail("no frame was drawn after starting the game or ending a turn");
                break;
            case Phase.Settling when _inPhase >= SettleFrames && !_host.Busy():
                Enter(Phase.Idle);
                break;
            case Phase.Idle:
                _idle.Add(frameMs);
                var (gpuMs, cpuMs) = RenderLoads.RenderTimes(GetViewport());
                _idleGpu.Add(gpuMs);
                _idleCpu.Add(cpuMs);
                if (_idle.Count >= IdleFrames && Now - _phaseStart >= LaunchArguments.PerfSeconds * 1000.0)
                {
                    _idleLoad = RenderLoads.Sample(_host.Batches(), GetViewport());
                    _idleScale = GetViewport().Scaling3DScale;
                    Enter(Phase.Panning);
                }

                break;
            case Phase.Panning:
                _panning.Add(frameMs);
                var (panGpuMs, panCpuMs) = RenderLoads.RenderTimes(GetViewport());
                _panGpu.Add(panGpuMs);
                _panCpu.Add(panCpuMs);
                var load = RenderLoads.Sample(_host.Batches(), GetViewport());
                var scale = GetViewport().Scaling3DScale;
                _panMinScale = Math.Min(scale, _panMinScale);
                _panMaxScale = Math.Max(scale, _panMaxScale);
                _panningPeak = _panningPeak?.Max(load) ?? load;
                _host.Look(PanPoint(_panning.Count));
                if (_panning.Count >= PanFrames && Now - _phaseStart >= LaunchArguments.PerfSeconds * 1000.0)
                {
                    Switch();
                }

                break;
            case Phase.After:
                if (_inPhase > 1)
                {
                    _after.Add(frameMs); // the first one ran from the switch's frame: the switch's own time, counted there
                }

                if (_inPhase >= AfterFrames)
                {
                    if (_switches.Count >= _host.Switches)
                    {
                        _endLoad = RenderLoads.Sample(_host.Batches(), GetViewport());
                        _contents = _host.Contents();
                        Enter(Phase.Leaving);
                        _host.Leave();
                    }
                    else
                    {
                        Switch();
                    }
                }

                break;
        }
    }

    private double Now => _clock.Elapsed.TotalMilliseconds;

    /// <summary>The first frame that shows the started game is drawn.</summary>
    private void Started()
    {
        StopWaiting();
        _startMs = Now - _startedAt;
        Enter(Phase.Settling);
    }

    /// <summary>Ends the current person's turn; the switch lasts until the frame that shows the next one's map is drawn.</summary>
    private void Switch()
    {
        Enter(Phase.Switching);
        HandlerTimes.Start(); // the views' handlers until the next map is drawn, each timed: the log says where a switch went
        _switchedAt = Now;
        bool ended;
        try
        {
            ended = _host.EndTurn();
        }
        catch (Exception e)
        {
            Fail($"ending a turn threw {e.GetType().Name}: {e.Message}");
            return;
        }

        if (!ended)
        {
            Fail("the game refused to end a turn");
            return;
        }

        _commandMs = Now - _switchedAt;
        Await(Switched);
    }

    /// <summary>The frame that shows the next person's map is drawn: the switch is over, and the map view has changed its viewer.</summary>
    private void Switched()
    {
        StopWaiting();
        _switches.Add(Now - _switchedAt);
        var handlers = HandlerTimes.Stop();
        var (redrawn, kept) = _host.LastRebuild();
        (_redrawn, _kept) = (_redrawn + redrawn, _kept + kept);
        GD.Print($"switch {_switches.Count}: {_switches[^1]:0.0} ms, {_commandMs:0.0} ms of it in End turn and its events; {kept} objects kept, {redrawn} drawn again");

        // Where it went: the views' handlers by their own time (the rules' work and the frame's drawing are what is left of the switch).
        var total = handlers.Sum(h => h.Milliseconds);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"  views' handlers {total:0.0} ms: ") + string.Join("; ", handlers
            .Where(h => h.Milliseconds >= 1).Take(HandlersShown)
            .Select(h => string.Create(CultureInfo.InvariantCulture, $"{h.Handler} {h.Milliseconds:0.0} ms{(h.Calls > 1 ? $" ({h.Calls} calls)" : "")}"))));
        Enter(Phase.After);
    }

    /// <summary>Calls <paramref name="drawn"/> at the end of the next frame drawn.</summary>
    private void Await(Action drawn)
    {
        _waitingFor = drawn;
        RenderingServer.FramePostDraw += drawn;
    }

    private void StopWaiting()
    {
        RenderingServer.FramePostDraw -= _waitingFor;
        _waitingFor = null;
    }

    private double _phaseStart;

    private void Enter(Phase phase)
    {
        _phaseStart = Now;
        _phase = phase;
        _inPhase = 0;
    }

    /// <summary>Where the camera looks on a frame of the pan: a slow loop round the map's middle, so new ground comes into view all the time.</summary>
    private static Vector2 PanPoint(int step)
    {
        var angle = Mathf.Tau * step / PanFrames;
        return new Vector2(0.5f + (0.35f * Mathf.Cos(angle)), 0.5f + (0.35f * Mathf.Sin(angle)));
    }

    /// <summary>A run that cannot be timed: the reason as the report, and the game closed with a failure.</summary>
    private void Fail(string reason)
    {
        if (_waitingFor is { } waiting)
        {
            RenderingServer.FramePostDraw -= waiting;
        }

        _phase = Phase.Done;
        var text = $"FAILED: {reason}";
        GD.PrintErr(text);
        try
        {
            File.WriteAllText(_report, text + "\n");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"Could not write {_report}: {e.Message}");
        }

        _host.Quit(4);
    }

    private string _contents = "";

    private void Finish()
    {
        _phase = Phase.Done;
        try
        {
            var timings = new GameTimings(
                _contents, _startMs, FrameStats.Of(_idle), FrameStats.Of(_panning), FrameStats.Of(_switches), FrameStats.Of(_after), _kept, _redrawn)
            {
                Profile = LaunchArguments.PerfProfile,
                Graphics = _host.Graphics,
                IdleLoad = _idleLoad, PanningPeak = _panningPeak, EndLoad = _endLoad, IdleRender = (FrameStats.Of(_idleGpu), FrameStats.Of(_idleCpu)),
                PanRender = (FrameStats.Of(_panGpu), FrameStats.Of(_panCpu)),
            };
            var text = timings.Text();
            text += FormattableString.Invariant($"\n3D scale    end of idle {_idleScale:P1}, pan {_panMinScale:P1} to {_panMaxScale:P1}");
            for (var i = 0; i < _restarts.Count; i++)
            {
                text += FormattableString.Invariant($"\nafter Leave   {_menus[i]:F1} MiB video\nnew game      {_restarts[i]:F1} MiB video");
            }

            var budget = timings.FrameBudgetMs;
            text += FormattableString.Invariant($"\nframes over {budget:0.00} ms: idle {_idle.Count(f => f > budget)}/{_idle.Count}, pan {_panning.Count(f => f > budget)}/{_panning.Count}");
            File.WriteAllText(_report, text + "\n");
            GD.Print(text);
            _host.Quit(timings.Misses().Count == 0 ? 0 : 3);
        }
        catch (Exception e)
        {
            Fail($"the report threw {e.GetType().Name}: {e.Message}");
        }
    }
}
