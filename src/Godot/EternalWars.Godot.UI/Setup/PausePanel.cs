using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Common;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>A colour a LAN game waits for, which the host may let the computer play.</summary>
public sealed record PausedColour(PlayerId Id, string Colour, string Reason);

/// <summary>
/// The pause card of a LAN game paused for a colour nobody plays (ADR-195, ADR-309), in the middle of the screen over the map and the battle,
/// the map dimmed behind it: "Game paused", why, and on the host one button per colour that lets the computer play it. No Resume: the game
/// goes on by itself once a player joins the colour. The chat stays usable meanwhile.
/// </summary>
public partial class PausePanel : PanelContainer
{
    private readonly Label _text = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth) };
    private readonly VBoxContainer _waiting = new();
    private readonly Label _resume = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly HBoxContainer _buttons = new() { Alignment = BoxContainer.AlignmentMode.Center };

    public PausePanel()
    {
        Name = "Pause";
        Visible = false;
        (AnchorLeft, AnchorRight, AnchorTop, AnchorBottom) = (0.5f, 0.5f, 0.5f, 0.5f);
        GrowHorizontal = GrowVertical = GrowDirection.Both;
        this.UseOpaqueBackground();
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(rows);
        var title = new Label { Text = Texts.Line("lan.paused"), HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", UiFonts.HeadingSize);
        rows.AddChild(title);
        rows.AddChild(_text);
        rows.AddChild(_waiting);
        rows.AddChild(_resume);
        _buttons.AddThemeConstantOverride("separation", UiSpacing.Gap);
        rows.AddChild(_buttons);
    }

    /// <summary>The host lets the computer play a colour.</summary>
    public event Action<PlayerId>? HandOverRequested;

    /// <summary>Shows why the game is paused, each waiting colour and, on the host, a button for each colour the computer may take over.</summary>
    public void ShowPause(string? reason, IReadOnlyList<PausedColour> waiting, IReadOnlyList<PausedColour> handOver)
    {
        Visible = reason is not null;
        _text.Text = reason ?? "";
        _waiting.ClearChildren(detach: true);
        foreach (var colour in waiting)
        {
            _waiting.AddChild(new Label
            {
                Text = Texts.Line("lan.pause.waiting", ("colour", colour.Colour), ("reason", colour.Reason)),
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            });
        }

        _resume.Text = reason is null ? "" : Texts.Key("lan.pause.auto-resume");
        _buttons.ClearChildren(detach: true);
        foreach (var colour in handOver)
        {
            var button = new Button { Text = Texts.Line("lan.ai", ("colour", colour.Colour)), FocusMode = FocusModeEnum.None };
            button.Pressed += () => HandOverRequested?.Invoke(colour.Id);
            _buttons.AddChild(button);
        }
    }
}
