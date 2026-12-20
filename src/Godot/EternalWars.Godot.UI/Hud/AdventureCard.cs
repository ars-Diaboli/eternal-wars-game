using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>Shared frame for a required answer, a message to acknowledge, or a passive outcome (ADR-687).</summary>
internal sealed partial class AdventureCard : VBoxContainer
{
    private readonly Label _kind = new() { ThemeTypeVariation = UiTheme.HeadingLabel };
    private readonly Label _subject = new() { Modulate = UiTheme.TextHeroName, HorizontalAlignment = HorizontalAlignment.Right,
        SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly TextureRect _picture = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
    };
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
    private readonly VBoxContainer _body = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _heading = new() { Modulate = UiTheme.TextCaution };
    private readonly Label _effects = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private int _limit;

    public Label Prompt { get; } = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };

    public void Bind(bool passive)
    {
        CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth);
        AddThemeConstantOverride("separation", UiSpacing.Gap);
        var header = new HBoxContainer();
        AddChild(header);
        header.AddChild(_kind);
        header.AddChild(_subject);
        _picture.CustomMinimumSize = passive ? UiSizes.Size(288, 162) : UiSizes.Size(384, 216);
        AddChild(_picture);
        AddChild(_scroll);
        _scroll.AddChild(_body);
        _body.AddChild(Prompt);
        _body.AddChild(_heading);
        _body.AddChild(_effects);
        _body.MinimumSizeChanged += Fit;
        _limit = passive ? 300 : 180;
        AddChild(new HSeparator());
    }

    public void Present(string kind, string subject, string? illustration)
    {
        _kind.Text = kind;
        _kind.Visible = kind.Length > 0;
        _subject.Text = subject;
        _subject.Visible = subject.Length > 0;
        var path = $"res://shared/textures/ui/questions/{illustration}.png";
        _picture.Texture = illustration is not null && ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
        _picture.Visible = _picture.Texture is not null;
        _scroll.ScrollVertical = 0;
        Consequences("");
    }

    public void Consequences(string text, bool result = false)
    {
        _heading.Text = Texts.Key(result ? "card.result" : "card.effects");
        _effects.Text = text;
        _heading.Visible = _effects.Visible = text.Length > 0;
        Fit();
    }

    public void LimitBody(int height)
    {
        _limit = height;
        Fit();
    }

    private void Fit() => _scroll.CustomMinimumSize = UiSizes.Height(Math.Min(_limit, _body.GetCombinedMinimumSize().Y));
}
