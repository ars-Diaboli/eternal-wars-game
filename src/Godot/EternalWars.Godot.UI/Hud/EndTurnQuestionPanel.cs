using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// End turn's question in the middle of the screen (ADR-309), while a hero can still move: "Mara and Aldric can still move. End the turn?",
/// End the turn or Cancel; hidden until <see cref="Ask"/>.
/// </summary>
internal sealed partial class EndTurnQuestionPanel : PanelContainer
{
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
        var confirm = new Button { Text = "End the turn" }.WithIcon(UiIcon.EndTurn, keepText: true);
        confirm.Pressed += () =>
        {
            Visible = false;
            Confirmed?.Invoke();
        };
        var cancel = new Button { Text = "Cancel" }.WithIcon(UiIcon.Close, keepText: true);
        cancel.Pressed += () => Visible = false;
        box.AddChild(Screens.ButtonRow(confirm, cancel));
    }

    /// <summary>End the turn was pressed (the question is hidden by then).</summary>
    public event Action? Confirmed;

    /// <summary>Shows the question.</summary>
    public void Ask(string question)
    {
        _text.Text = question;
        Visible = true;
    }
}
