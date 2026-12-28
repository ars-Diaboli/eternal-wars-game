using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Books;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The selected hero's spell book on the adventure map (ADR-210, ADR-493), opened from the action buttons or with C: an open book
/// (<see cref="SpellBookView"/>) with the adventure spells to cast (an aimed one closes the book and waits for its cell) and the battle spells,
/// by school (<see cref="HeroSpellBook"/>). A right click on a spell opens its information window. Closes with Escape, C, its seal or a click
/// beside it, and when the turn passes.
/// </summary>
public partial class SpellBookPanel : Control
{
    private readonly SpellBookView _book = new();
    private GameSession _session = null!;
    private HeroId? _hero;

    /// <summary>An adventure spell aimed at a cell was picked: the map's next click is its cell. The book closes.</summary>
    public event Action<HeroId, string>? AdventureSpellArmed;

    /// <summary>Ledger of Ages III is open on the hero for the week: read it again (no cost).</summary>
    public event Action<HeroId>? LedgerReopened;

    /// <summary>Eavesdrop III listens to a town for the week: show it again (no cost).</summary>
    public event Action<HeroId, MapObjectId>? EavesdropReopened;

    public void Bind(GameSession session)
    {
        _session = session;
        Name = "SpellBookPanel";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_book);
        _book.CloseRequested += Close;
        Visible = false;

        var refresh = new RefreshScheduler(this, Refresh);
        refresh.On<HeroManaSpent>(session.Events);
        refresh.On<HeroManaRestored>(session.Events);
        refresh.On<SpellsLearned>(session.Events);
        refresh.On<WarcriesLearned>(session.Events);
        refresh.On<SpellsRaised>(session.Events);
        refresh.On<AdventureSpellCast>(session.Events);
        refresh.On<HeroMoved>(session.Events);
        refresh.On<HeroArtifactsChanged>(session.Events); // a worn scroll or spell artifact
        this.SubscribeWhileInTree<TurnStarted>(session.Events, _ => Close());
        this.SubscribeWhileInTree<HeroDefeated>(session.Events, e => CloseFor(e.Hero));
        this.SubscribeWhileInTree<HeroDismissed>(session.Events, e => CloseFor(e.Hero));
    }

    /// <summary>Closes the book when its hero left the map.</summary>
    private void CloseFor(HeroId gone)
    {
        if (gone == _hero)
        {
            Close();
        }
    }

    /// <summary>Opens the book of <paramref name="hero"/>, a hero of the player whose turn it is that has one.</summary>
    public void Open(HeroId hero)
    {
        _hero = hero;
        Visible = true;
        Refresh();
    }

    public void Close()
    {
        _hero = null;
        _book.Close();
        Visible = false;
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape or Key.C })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Refresh()
    {
        if (!Visible || _hero is not { } id)
        {
            return;
        }

        var state = _session.State;
        if (state.HeroesOf(state.CurrentPlayer.Id).FirstOrDefault(h => h.Id == id) is not { HasSpellBook: true } hero)
        {
            Close();
            return;
        }

        _book.Show(HeroSpellBook.Of(state, hero, new HeroBookActions(
            Cast: spell => Run(new CastAdventureSpellCommand(_session.State.CurrentPlayer.Id, id, spell)),
            Arm: spell =>
            {
                Close();
                AdventureSpellArmed?.Invoke(id, spell);
            },
            Ledger: () => LedgerReopened?.Invoke(id),
            Eavesdrop: town => EavesdropReopened?.Invoke(id, town))));
    }

    private void Run(GameCommand command)
    {
        var result = _session.Execute(command);
        _book.ShowMessage(result.IsAccepted ? "" : Texts.Line("common.refused", ("reason", result.Error)));
    }
}
