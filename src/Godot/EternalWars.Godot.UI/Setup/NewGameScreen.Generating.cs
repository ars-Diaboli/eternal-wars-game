using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Generation;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// A random map is made off the main thread (ADR-540): "Start" hands the template's request to a task and the loading screen says the
/// map is being made, with the seconds so far and Cancel; nothing under it takes the pointer, so nothing starts a second map or changes
/// the settings meanwhile (a setting changed from the keyboard gives the map up). The screen reads the task's result each frame
/// (<see cref="BackgroundJob{T}"/>); a map given up (Cancel, a change, the screen closed) is dropped when it comes. A map without
/// problems starts at once; one with problems is shown, and "Start anyway" starts it; a refused setup or a failure is said under Start.
/// </summary>
public partial class NewGameScreen
{
    /// <summary>The random map being made, and its inbox.</summary>
    private readonly BackgroundJob<RandomMapResult> _generation = new();

    /// <summary>The loading screen while a map is made; null when none is.</summary>
    private LoadingScreen? _generatingBox;
    private GenerationProfile _profile = new();

    private Label? _generatingLine;

    /// <summary>When the map being made was asked for (<see cref="Time.GetTicksMsec"/>).</summary>
    private ulong _generatingSince;

    public override void _Ready() => SetProcess(false);

    /// <summary>The screen is closed: a map being made is given up.</summary>
    public override void _ExitTree() => CancelGeneration();

    /// <summary>While a map is made: its seconds so far, and its result once it has come.</summary>
    public override void _Process(double delta)
    {
        if (!_generation.Running)
        {
            HideGenerating();
            return;
        }

        if (_generation.TryTake(out var outcome))
        {
            HideGenerating();
            Generated(outcome);
            return;
        }

        var stages = _profile.Stages;
        var count = stages.GroupBy(s => s.AttemptSeed).Select(group => group.Count()).DefaultIfEmpty().Max();
        var stage = count switch
        {
            < 2 => Texts.Line("loading.land"),
            < 4 => Texts.Line("loading.mines"),
            < 7 => Texts.Line("loading.roads"),
            < 11 => Texts.Line("loading.guards"),
            < 13 => Texts.Line("loading.forests"),
            < 15 => Texts.Line("loading.check"),
            _ => Texts.Line("loading.choose"),
        };
        _generatingBox!.Stage(stage, (count + 1) / 34f);
        _generatingLine!.Text = Texts.Line("generate.working", ("seconds", (Time.GetTicksMsec() - _generatingSince) / 1000));
    }

    /// <summary>Starts the map shown for its problems, else makes the template's map on a task.</summary>
    private void StartRandom(RandomMapChoice template, GameOptions options)
    {
        if (_generated is { } shown)
        {
            Started?.Invoke(shown.State);
            return;
        }

        var request = _random.Request(template, options); // read here, on the main thread: the task gets it by value
        var profile = _profile = new GenerationProfile();
        if (!_generation.Start(() =>
        {
            RandomMapResult? result = null;
            profile.Measure(() => result = template.Create(request));
            return result!;
        }))
        {
            return;
        }

        _status.Text = "";
        _generatingSince = Time.GetTicksMsec();
        ShowGenerating(template.Name, request.Size);
    }

    /// <summary>The map that came: started, shown with its problems, or the reason it was refused.</summary>
    private void Generated(JobOutcome<RandomMapResult> outcome)
    {
        if (outcome.Failure is { } failure)
        {
            _start.SetLabel(Texts.Key("generate.retry"));
            if (failure is ArgumentException or InvalidOperationException)
            {
                _status.Text = Texts.Line("generate.refused.retry", ("reason", failure.Message)); // a setup the generator refuses (too many humans, a hero picked twice, ...)
            }
            else
            {
                GD.PushError($"Generating the map failed: {failure}");
                _status.Text = Texts.Line("generate.failed.retry", ("reason", failure.Message));
            }

            return;
        }

        var result = outcome.Result!;
        if (TournamentRules.WhyNot(result.State) is { } notATournament)
        {
            _start.SetLabel(Texts.Key("generate.retry"));
            _status.Text = Texts.Line("generate.refused.retry", ("reason", notATournament));
            return;
        }

        if (result.Problems.Count == 0)
        {
            Started?.Invoke(result.State);
            return;
        }

        _generated = result;
        _start.SetLabel(Texts.Key("generate.start-anyway"));
        var advisory = result.Advisories.Count == 0 ? "" : " " + Texts.Line("generate.advisory", ("notes", string.Join(" ", result.Advisories)));
        _status.Text = Texts.Line("generate.problems", (
            "problems", string.Join(" ", result.Problems)),
            ("advisory", advisory),
            ("change", Texts.Line(GameOptionsForm.ShowsSeed ? "generate.change-seed" : "generate.change-settings")));
    }

    /// <summary>Gives up the map being made, if one is: its result is dropped when it comes.</summary>
    private void CancelGeneration()
    {
        if (!_generation.Running)
        {
            return;
        }

        _generation.Cancel();
        HideGenerating();
        _status.Text = Texts.Key("generate.cancelled");
    }

    /// <summary>The loading screen: what is being made, the seconds so far and Cancel (which has the focus, so Enter cancels too).</summary>
    private void ShowGenerating(string name, int size)
    {
        _generatingBox = new LoadingScreen();
        AddChild(_generatingBox);
        _generatingBox.Begin(name, $"{size} × {size}   ·   {_options.Difficulty.Name()}", generating: true);
        _generatingBox.Stage(Texts.Line("loading.land"), 1f / 34);
        var shield = new Control { AnchorRight = 1, AnchorBottom = 1 };
        _generatingBox.AddChild(shield);
        var rows = new HBoxContainer
        {
            AnchorTop = 1, AnchorBottom = 1, AnchorRight = 1, OffsetTop = -98, OffsetBottom = -54,
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        shield.AddChild(rows);
        _generatingLine = new Label { Text = Texts.Line("generate.working", ("seconds", 0)), HorizontalAlignment = HorizontalAlignment.Center };
        rows.AddChild(_generatingLine);
        var cancel = new Button { Text = Texts.Key("generate.cancel"), TooltipText = Texts.Key("generate.cancel.tip") }.WithIcon(UiIcon.Close, keepText: true);
        cancel.Pressed += () =>
        {
            CancelGeneration();
            _start.GrabFocus();
        };
        rows.AddThemeConstantOverride("separation", UiSpacing.Padding);
        rows.AddChild(cancel);
        cancel.CallDeferred(Control.MethodName.GrabFocus);
        SetProcess(true);
    }

    private void HideGenerating()
    {
        SetProcess(false);
        if (_generatingBox is not null)
        {
            _generatingBox.Hide();
            _generatingBox.QueueFree();
            (_generatingBox, _generatingLine) = (null, null);
        }
    }
}
