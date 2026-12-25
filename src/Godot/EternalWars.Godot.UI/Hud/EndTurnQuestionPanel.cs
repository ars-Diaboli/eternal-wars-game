using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// End turn's question in the middle of the screen (ADR-309), while a hero can still move: "Mara and Aldric can still move. End the turn?",
/// End the turn or Cancel; hidden until <see cref="Ask"/>.
/// </summary>
internal sealed partial class EndTurnQuestionPanel : PanelContainer
{
    private readonly HFlowContainer _heroes = new();
    public event Action<HeroId>? HeroSelected;

    private readonly Label _text = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.DialogTextWidth) };

    public EndTurnQuestionPanel()
    {
        Name = "EndTurnQuestion";
        Visible = false;
        this.UseOpaqueBackground();
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(box);
        box.AddChild(_text);
        box.AddChild(_heroes);
        var confirm = new Button { Text = Texts.Key("hud.end-turn-question.end-turn") }.WithIcon(UiIcon.EndTurn, keepText: true);
        confirm.Pressed += () =>
        {
            Visible = false;
            Confirmed?.Invoke();
        };
        var cancel = new Button { Text = Texts.Key("common.cancel") }.WithIcon(UiIcon.Close, keepText: true);
        cancel.Pressed += () => Visible = false;
        box.AddChild(Screens.ButtonRow(cancel, confirm));
    }

    /// <summary>End the turn was pressed (the question is hidden by then).</summary>
    public event Action? Confirmed;

    /// <summary>Shows the question.</summary>
    public void Ask(string question, IReadOnlyList<Hero> heroes)
    {
        _heroes.ClearChildren();
        foreach (var hero in heroes)
        {
            var jump = new Button { Text = Texts.Line("turn.jump", ("hero", hero.Name), ("points", hero.MovementPoints)) };
            jump.Pressed += () =>
            {
                Visible = false;
                HeroSelected?.Invoke(hero.Id);
            };
            _heroes.AddChild(jump);
        }

        _text.Text = question;
        Visible = true;
    }
}
