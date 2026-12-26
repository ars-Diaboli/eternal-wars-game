using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Battle;

/// <summary>One layout for the offer, forecast and final result. Large armies and loot scroll above the actions (ADR-684).</summary>
public partial class BattleReport : PanelContainer
{
    private readonly Label _title = new() { ThemeTypeVariation = UiTheme.HeadingLabel, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Label _reason = Wrapped();
    private readonly Label _hint = Wrapped();
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private readonly VBoxContainer _body = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    public HBoxContainer Actions { get; } = new() { Alignment = BoxContainer.AlignmentMode.End };

    public BattleReport()
    {
        UiFrames.Bevel(this, BevelKind.Panel, padding: UiSpacing.Section).OwnOpacity = 1f;
        var rows = new VBoxContainer { CustomMinimumSize = UiSizes.Width(672) };
        rows.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(rows);
        _title.AddThemeFontSizeOverride("font_size", UiFonts.TitleSize);
        rows.AddChild(_title);
        _reason.HorizontalAlignment = HorizontalAlignment.Center;
        rows.AddChild(_reason);
        rows.AddChild(_scroll);
        _scroll.AddChild(_body);
        _body.MinimumSizeChanged += () => _scroll.CustomMinimumSize = UiSizes.Height(Math.Min(336, _body.GetCombinedMinimumSize().Y));
        rows.AddChild(new HSeparator());
        rows.AddChild(_hint);
        rows.AddChild(Actions);
    }

    public void Prompt(string title, string reason, string hint)
    {
        _title.Text = title;
        _reason.Text = reason;
        _hint.Text = hint;
        _hint.Visible = hint.Length > 0;
        _scroll.Visible = false;
        _body.ClearChildren(detach: true);
    }

    public void Display(GameState state, BattleSummary summary, bool preview)
    {
        Prompt(summary.Title, summary.Reason, preview ? Texts.Key("battle.preview.control") : "");
        _scroll.Visible = true;
        _scroll.ScrollVertical = 0;
        _body.AddChild(BattleLossRow.Header());
        foreach (var side in summary.Losses)
        {
            _body.AddChild(new HSeparator());
            _body.AddChild(BattleLossRow.Losses(state, side));
        }

        _body.AddChild(new HSeparator());
        _body.AddChild(new Label
        {
            Text = Texts.Line("battle.report.rewards", ("winner", summary.Winner)), ThemeTypeVariation = UiTheme.HeadingLabel,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        if (summary.Experience > 0)
        {
            _body.AddChild(Wrapped(Texts.Line("battle.report.experience", ("amount", summary.Experience))));
        }

        if (summary.Raised.Count > 0)
        {
            _body.AddChild(BattleLossRow.Raised(state, summary.Raised));
        }

        if (summary.Artifacts.Count > 0)
        {
            var names = summary.Artifacts.Select(id => state.Artifacts.TryGet(id, out var item) ? Texts.Shown(item.Name) : id.Value);
            _body.AddChild(Wrapped(Texts.Line(preview ? Texts.Key("battle.preview.loot") : Texts.Key("battle.report.loot"),
                ("items", string.Join(", ", names)))));
        }

        if (summary.Experience == 0 && summary.Raised.Count == 0 && summary.Artifacts.Count == 0)
        {
            _body.AddChild(new Label { Text = Texts.Key("battle.report.none"), ThemeTypeVariation = UiTheme.QuietLabel });
        }
    }

    private static Label Wrapped(string text = "") => new() { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
}
