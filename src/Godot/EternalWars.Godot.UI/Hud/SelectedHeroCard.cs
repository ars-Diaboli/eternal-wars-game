using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The selected hero's card at the bottom (ADR-309): the portrait as tall as the card, so its margin to the frame is the same all round (a
/// click opens the hero screen), two thin bars beside it (movement green, experience to the next level gold), then three rows: the level and
/// name ("Lv 3 | Orrin"), the four primary stats, and morale and luck as icons with a signed value and the mana left as an icon and a number, with
/// "Hero 1/1" after them when the player may have only one hero (a tournament's, ADR-366; why in its hover text). The HUD hides it while no own
/// hero is selected and stretches it to the bottom row's height.
/// </summary>
public partial class SelectedHeroCard : HBoxContainer
{
    /// <summary>The size the portrait's picture is loaded at; it is drawn as tall as the card.</summary>
    public const int PortraitSize = 128;

    /// <summary>The card's width, whatever the hero's name and numbers, so the army strip beside it keeps its place.</summary>
    public const int Width = 360;

    private const int BarWidth = 6;

    private readonly Button _portrait = new() { Text = Texts.Key("hud.selected-hero-card.hero-screen"), FocusMode = FocusModeEnum.None };
    private readonly GaugeBar _movement = new() { Colour = GaugeBar.Movement, CustomMinimumSize = new Vector2(BarWidth, 0), MouseFilter = MouseFilterEnum.Pass };
    private readonly GaugeBar _experience = new() { Colour = GaugeBar.Experience, CustomMinimumSize = new Vector2(BarWidth, 0), MouseFilter = MouseFilterEnum.Pass };
    private readonly Label _name = new() { MouseFilter = MouseFilterEnum.Pass, ClipText = true };
    private readonly HBoxContainer _stats = new();
    private readonly HBoxContainer _spirits = new();
    private readonly Control?[] _badges = new Control?[7];
    private Label? _limit;
    private HeroId? _hero;

    public SelectedHeroCard()
    {
        Name = "HeroCard";
        CustomMinimumSize = new Vector2(Width, 0);
        AddThemeConstantOverride("separation", UiSpacing.Gap);
        _portrait.WithIcon(HeroIcons.PortraitOrPlaceholder(null, "?", PortraitSize), PortraitSize);
        _portrait.ExpandIcon = true;
        _portrait.CustomMinimumSize = Vector2.Zero; // a square as tall as the card (Resized)
        _portrait.SizeFlagsVertical = SizeFlags.Fill;
        UiFrames.Bevel(_portrait, BevelKind.Slot, padding: 2); // the portrait sunk into the card's panel (ADR-310)
        Resized += () => _portrait.CustomMinimumSize = new Vector2(Size.Y, Size.Y);
        _portrait.Pressed += () =>
        {
            if (_hero is { } hero)
            {
                HeroScreenRequested?.Invoke(hero);
            }
        };
        AddChild(_portrait);

        var bars = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        bars.AddThemeConstantOverride("separation", UiSpacing.Cell);
        foreach (var bar in new[] { _movement, _experience })
        {
            bar.SizeFlagsVertical = SizeFlags.ExpandFill;
            bars.AddChild(bar);
        }

        AddChild(bars);

        var lines = new VBoxContainer { Alignment = AlignmentMode.Center, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        lines.AddThemeConstantOverride("separation", UiSpacing.Cell);
        _name.AddThemeFontSizeOverride("font_size", UiFonts.EmphasisSize);
        lines.AddChild(_name);
        foreach (var row in new[] { _stats, _spirits })
        {
            row.AddThemeConstantOverride("separation", UiSpacing.Gap);
            lines.AddChild(row);
        }

        AddChild(lines);
    }

    /// <summary>The portrait was clicked: the hero screen of this hero.</summary>
    public event Action<HeroId>? HeroScreenRequested;

    /// <summary>The hero shown; null while hidden.</summary>
    public HeroId? Hero => _hero;

    /// <summary>The name line ("Lv 3 | Orrin"), for the smoke checks.</summary>
    public string Title => _name.Text;

    /// <summary>
    /// Shows <paramref name="card"/>; a <paramref name="refusal"/> greys the portrait (the replay viewer) and says why; <paramref name="limit"/>
    /// is the one-hero note (<see cref="HeroCard.Limit"/>).
    /// </summary>
    public void Show(HeroCard card, string? refusal, (string Text, string Why)? limit = null)
    {
        _hero = card.Hero;
        _portrait.Icon = HeroIcons.PortraitOrPlaceholder(card.Portrait, card.Name, PortraitSize);
        _portrait.SetMeta(UiIcons.StatusLabelMeta, Texts.Line("hud.selected-hero-card.hero-screen-label", ("hero", card.Name)));
        _portrait.Disabled = refusal is not null;
        _portrait.TooltipText = refusal ?? "";
        _movement.Gauge = card.Movement;
        _experience.Gauge = card.Experience;
        _movement.TooltipText = Texts.Line("hud.selected-hero-card.movement", ("movement", card.Movement.Value), ("most", card.Movement.Max));
        _experience.TooltipText = card.NextLevel is { } next
            ? Texts.Line("hud.selected-hero-card.experience", ("experience", next.Value), ("most", next.Max))
            : Texts.Line("widget.hero-portrait-card.experience-full");
        _name.Text = Texts.Line("hud.selected-hero-card.name", ("level", card.Level), ("hero", card.Name));

        // The badges are made once and given each hero's numbers (ADR-531), so their names are keys.
        Badge(0, _stats, HeroStatIcon.Attack, Texts.Key("stat.attack"), card.Attack.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Badge(1, _stats, HeroStatIcon.Defense, Texts.Key("stat.defense"), card.Defense.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Badge(2, _stats, HeroStatIcon.SpellPower, Texts.Key("stat.spell-power"), card.SpellPower.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Badge(3, _stats, HeroStatIcon.Knowledge, Texts.Key("stat.knowledge"), card.Knowledge.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Badge(4, _spirits, HeroStatIcon.Morale, Texts.Key("stat.morale"), HeroCard.Signed(card.Morale));
        Badge(5, _spirits, HeroStatIcon.Luck, Texts.Key("stat.luck"), HeroCard.Signed(card.Luck));
        Badge(6, _spirits, HeroStatIcon.Mana, Texts.Key("stat.mana"), card.Mana.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)).TooltipText = Texts.Line("hud.selected-hero-card.mana", ("mana", card.Mana.Value), ("most", card.Mana.Max));
        if (limit is not null && _limit is null)
        {
            _limit = new Label { MouseFilter = MouseFilterEnum.Pass, Modulate = UiTheme.DimmedNote }; // made the first time a hero has a limit
            _spirits.AddChild(_limit);
        }

        if (_limit is not null)
        {
            _limit.Visible = limit is not null;
            (_limit.Text, _limit.TooltipText) = limit is var (text, why) ? (text, why) : ("", "");
        }
    }

    /// <summary>The badge in <paramref name="slot"/>, made in <paramref name="row"/> the first time, showing <paramref name="value"/>.</summary>
    private Control Badge(int slot, HBoxContainer row, HeroStatIcon stat, string name, string value)
    {
        if (_badges[slot] is not { } badge)
        {
            _badges[slot] = badge = HeroIcons.StatBadge(stat, name, value);
            row.AddChild(badge);
            return badge;
        }

        HeroIcons.SetStatBadge(badge, stat, name, value);
        return badge;
    }

    /// <summary>No hero: the card is hidden by the HUD.</summary>
    public void Clear() => _hero = null;
}
