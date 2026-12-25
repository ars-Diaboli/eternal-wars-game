using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Magic;
using EternalWars.Godot.UI.Books;
using Godot;

namespace EternalWars.Godot.UI.Battle;

/// <summary>
/// The battle's spell book (ADR-314, ADR-493), an open book over the battle (<see cref="SpellBookView"/>) opened from the action grid, the side
/// plate's button or C: the hero's mana, its battle spells by school with their rank and cost (<see cref="BattleSpellBook"/>), and the warcries it
/// knows as the last chapter (ADR-067); the tabs sort them by category, without the world map's. A spell or warcry that cannot be used now is greyed and says why in red ink. Picking a spell closes
/// the book and arms it (<see cref="SpellPicked"/>); picking a warcry closes it and cries it (<see cref="WarcryPicked"/>). A right click on a
/// spell opens its information window. Escape, C, the seal or a click beside it close it. Redrawn only when what it shows changes.
/// </summary>
public partial class BattleSpellBookWindow : Control
{
    private readonly SpellBookView _book = new();
    private GameSession _session = null!;

    /// <summary>A spell was picked: the HUD arms it (or casts a spell for a side at once).</summary>
    public event Action<KnownSpell>? SpellPicked;

    /// <summary>A warcry was picked: the HUD cries it.</summary>
    public event Action<Warcry>? WarcryPicked;

    public void Bind(GameSession session)
    {
        _session = session;
        Name = "BattleSpellBook";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_book);
        _book.CloseRequested += Close;
        Visible = false;
    }

    /// <summary>The book is open.</summary>
    public bool IsOpen => Visible;

    internal void FocusFirstSpell() => _book.FocusFirstSpell();

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && @event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.LeftShoulder or JoyButton.RightShoulder } button
            && GetViewport().GuiGetFocusOwner() is { } focused && IsAncestorOf(focused))
        {
            _book.TurnPage(button.ButtonIndex == JoyButton.LeftShoulder ? -1 : 1);
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>
    /// Opens (or redraws) the book of the hero named <paramref name="hero"/>; <paramref name="notNow"/> greys every line with its reason (not the
    /// side's turn, the replay viewer).
    /// </summary>
    public void Open(BattleSpellBook book, string hero, string? notNow)
    {
        var entries = book.Spells.Select(spell => ((TownTypeId?)spell.School, HeroSpellBook.Spell(
            _session.State,
            spell.Known.Spell,
            spell.Known.Rank,
            spell.Cost,
            notNow ?? spell.Refusal?.Text,
            "",
            () =>
            {
                Close();
                SpellPicked?.Invoke(spell.Known);
            }))).ToList();
        entries.AddRange(book.Warcries.Select(w => ((TownTypeId?)null, HeroSpellBook.WarcryLine(w.Warcry, notNow ?? w.Refusal?.Text, () =>
        {
            Close();
            WarcryPicked?.Invoke(w.Warcry);
        }))));
        Visible = true;
        _book.Show(new SpellBookContent(
            hero,
            book.Mana.ToString(System.Globalization.CultureInfo.InvariantCulture),
            [.. SpellCategories.All.Select(c => c.Category).Where(c => c != SpellCategory.WorldMap)], // nothing on the world map is cast here
            HeroSpellBook.Chapters(entries)));
    }

    public void Close()
    {
        _book.Close();
        Visible = false;
    }
}
