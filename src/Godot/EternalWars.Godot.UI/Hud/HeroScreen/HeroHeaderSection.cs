using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Widgets;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>The header: the hero's crest, name, level, class and faction.</summary>
internal sealed class HeroHeaderSection(IHeroSectionHost panel) : HeroSection(panel)
{
    private readonly HeroIdentity _identity = new();

    protected override Node Anchor => _identity.Title;

    public HBoxContainer Build(bool compact = false, HBoxContainer? traitRow = null)
    {
        var title = _identity.Title;
        title.MouseFilter = Control.MouseFilterEnum.Stop;
        title.TooltipText = Texts.Key("hero.info");
        title.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && InfoWindowExtensions.Inspect(title))
            {
                title.AcceptEvent();
            }
        };
        title.WithInfo(detailed => Panel.Shown is { } hero ? InfoSheets.Hero(State, hero, State.CurrentPlayer.Id, detailed) : null);
        return compact ? _identity.Build() : _identity.Build(UiFonts.TitleSize, UiFonts.HeadingSize, traitRow);
    }

    public override void Show(Hero hero) =>
        _identity.Show(hero, hero.Definition is { } d ? State.HeroRoster.Get(d).Town : (TownTypeId?)null);

    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) => refresh.On<HeroLeveledUp>(events);
}

/// <summary>Shared by live hero sections and the tavern's read-only prospects.</summary>
internal sealed class HeroIdentity
{
    public Label Title { get; } = new() { VerticalAlignment = VerticalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };

    private Label LevelAndClass { get; } = new();

    private TextureRect Crest { get; } = new()
    {
        StretchMode = TextureRect.StretchModeEnum.KeepCentered,
        MouseFilter = Control.MouseFilterEnum.Pass,
        CustomMinimumSize = new Vector2(Heraldry.TitleSize, Heraldry.TitleSize),
    };

    public HBoxContainer Build(int titleSize = UiFonts.HeadingSize, int detailSize = UiFonts.EmphasisSize, HBoxContainer? traitRow = null)
    {
        var identity = new HBoxContainer();
        identity.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var crestRow = traitRow ?? identity;
        crestRow.AddChild(Crest);
        crestRow.MoveChild(Crest, 0);
        var title = Title;
        title.AddThemeFontSizeOverride("font_size", titleSize);
        title.AddThemeColorOverride("font_color", UiTheme.TextHeroName);
        var lines = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        lines.AddThemeConstantOverride("separation", 0);
        lines.AddChild(title);
        LevelAndClass.AddThemeFontSizeOverride("font_size", detailSize);
        lines.AddChild(LevelAndClass);
        identity.AddChild(lines);
        return identity;
    }

    public void Show(Hero hero, TownTypeId? faction)
    {
        var factionName = faction is { } town ? EternalWars.Core.Domain.Objects.BuiltInMapObjects.TownName(town) : null;
        Title.Text = hero.Name;
        LevelAndClass.Text = Texts.Line("hero.level-class", ("level", hero.Level), ("class", hero.Class.DisplayName()));
        Crest.Texture = Heraldry.Crest(faction, Heraldry.TitleSize);
        Crest.TooltipText = factionName ?? "";
        Crest.Visible = Crest.Texture is not null;
    }
}
