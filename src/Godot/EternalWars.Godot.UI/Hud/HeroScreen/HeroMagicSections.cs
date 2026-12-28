using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Books;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The hero screen's spell book (ADR-407, ADR-493): the book the adventure map opens (<see cref="HeroSpellBook"/>, <see cref="SpellBookView"/>)
/// over the screen, its adventure spells cast from its pages and its battle spells explained. Redrawn on its events while it is open.
/// </summary>
internal sealed class SpellBookSection(IHeroSectionHost panel) : HeroSection(panel)
{
    /// <summary>The book; the screen dims what lies behind it.</summary>
    public SpellBookView Book { get; } = new() { Backdrop = false };

    protected override Node Anchor => Book;

    /// <summary>Opens the book of <paramref name="hero"/>.</summary>
    public void Open(Hero hero) => Book.Show(Content(hero));

    public override void Show(Hero hero)
    {
        if (Book.Visible && hero.HasSpellBook)
        {
            Book.Show(Content(hero));
        }
    }

    private SpellBookContent Content(Hero hero) => HeroSpellBook.Of(State, hero, new HeroBookActions(
        Cast: spell => Cast(new CastAdventureSpellCommand(State.CurrentPlayer.Id, hero.Id, spell)),
        Arm: spell => Panel.ArmAdventureSpell(hero.Id, spell),
        Ledger: () => Panel.ReopenLedger(hero.Id),
        Eavesdrop: town => Panel.ReopenEavesdrop(hero.Id, town)));

    /// <summary>A spell cast from the book: a refusal shows in red ink at the foot of its page.</summary>
    private void Cast(GameCommand command)
    {
        var result = Panel.Session.Execute(command);
        Book.ShowMessage(result.IsAccepted ? "" : Texts.Line("common.refused", ("reason", result.Error)));
    }

    /// <summary>Mana, movement, statuses, the spells known and the artifacts decide what can be cast.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        OnSpells(OnHeroState(OnArtifacts(refresh, events), events), events).On<WarcriesLearned>(events);
}
