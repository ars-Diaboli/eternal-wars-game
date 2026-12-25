using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The notice cards: an artifact, a site that changed the hero, a message, the game's news (ADR-687). Each opens once the hero has walked there and
/// holds the map until Continue or Escape (<see cref="NoticeQueue{T}"/>, ADR-754), behind required decisions. They never command the game. What
/// takes no card, such as resources, goes to the status bar at the same moment (<see cref="NoticeText.StatusLine"/>).
/// </summary>
public partial class NoticePanel : PanelContainer
{
    private sealed record Notice(string Kind, string Subject, string Text, string Picture);

    private readonly AdventureCard _card = new();
    private readonly List<string> _gains = [];
    private (HeroId Hero, MapObject Site)? _collection;
    private GameSession _session = null!;
    private Func<PlayerId, bool> _playsHere = null!;
    private Action<Action> _afterWalk = null!;
    private Action<string> _say = null!;
    private NoticeQueue<Notice> _notices = null!;
    private Button _continue = null!;
    private Notice? _shown;
    private GameState State => _session.State;

    /// <summary>A card came, opened or was read.</summary>
    public event Action? Changed;

    /// <summary>Whether the map waits for the player to read a card, open or still walked to (ADR-754).</summary>
    public bool HoldsMap => _notices.HoldsMap(State.CurrentPlayer.Id);

    /// <summary>Whether the game's menu is open over the card: the keys are the menu's then.</summary>
    public Func<bool>? IsCovered { get; set; }

    /// <summary>Whether the current player has a card to read, even behind a question.</summary>
    public bool HasUnread => _notices.HasUnread(State.CurrentPlayer.Id);

    /// <summary>
    /// <paramref name="playsHere"/> says whose cards show at this screen (ADR-192); <paramref name="afterWalk"/> runs an action once the heroes'
    /// steps have played; <paramref name="say"/> is the status line.
    /// </summary>
    public void Bind(GameSession session, Func<PlayerId, bool> playsHere, Action<Action> afterWalk, Action<string> say)
    {
        (_session, _playsHere, _afterWalk, _say) = (session, playsHere, afterWalk, say);
        _notices = new NoticeQueue<Notice>(afterWalk);
        AddChild(_card);
        _card.Bind(passive: true);
        _card.Prompt.Visible = false;
        _continue = new Button { Text = Texts.Key("card.continue") }.WithIcon(UiIcon.Confirm, keepText: true);
        _continue.Pressed += Continue;
        _card.AddChild(Screens.ButtonRow(_continue));
        Hide();
        VisibilityChanged += () => Callable.From(FocusContinue).CallDeferred();
        FollowRewards(session);
        this.SubscribeWhileInTree<SignRead>(session.Events, e => Visit(e.Hero, Texts.Line("hud.notice.sign", ("message", e.Message))));
        this.SubscribeWhileInTree<MapObjectRefused>(session.Events, e => Visit(e.Hero, e.Reason.Text));
        this.SubscribeWhileInTree<HeroFreed>(session.Events, e => Visit(e.Hero,
            Texts.Line("hud.notice.hero-freed", ("hero", State.GetHero(e.Hero).Name), ("level", e.Level))));
        this.SubscribeWhileInTree<CreatureBankPlundered>(session.Events, e =>
            Visit(e.Hero, Texts.Line(e.Artifact is null ? Texts.Key("hud.notice.bank")
                : Texts.Key("hud.notice.bank-artifact"), ("bank", NameOf(e.Bank)), ("resources", ResourceProviderRules.Describe(e.Resources)),
                    ("artifact", e.Artifact is { } artifact ? State.Artifacts.Get(artifact).Name : ""))));
        this.SubscribeWhileInTree<PandorasBoxOpened>(session.Events, e => Visit(e.Hero, NoticeText.Box(State, e), "q_pandoras-box"));
        this.SubscribeWhileInTree<AstrologerConsulted>(session.Events, e =>
            Visit(e.Hero, e.Next.Kind == Core.Domain.Turns.WeekEventKind.None
                ? Texts.Line("hud.notice.stars-ordinary")
                : Texts.Line("hud.notice.stars", ("event", e.Next.Describe(State.Creatures)))));
        this.SubscribeWhileInTree<ObeliskVisited>(session.Events, e =>
            Visit(e.Hero, NoticeText.Obelisk(State, e.Player), "q_cartographer"));
        this.SubscribeWhileInTree<HoleDug>(session.Events, e =>
            Visit(e.Hero, e.Grail is { } grail ? Texts.Line("hud.notice.grail-found", ("hero", State.GetHero(e.Hero).Name),
                ("grail", State.Artifacts.Get(grail).Name))
                : GrailRules.SiteOf(State, State.GetHero(e.Hero).Owner) is { IsFound: false } site && site.Position == e.Position
                    ? Texts.Line("hud.notice.grail-no-room")
                : Texts.Line("hud.notice.nothing-dug-up")));
        this.SubscribeWhileInTree<GrailBuildingRaised>(session.Events, e =>
            Visit(e.Hero, Texts.Line("hud.notice.grail-raised", ("building", e.Name),
                ("town", State.FindObject(e.Town) is Core.Domain.Towns.Town raisedIn ? raisedIn.Name : Texts.Line("hud.notice.your-town")))));
        this.SubscribeWhileInTree<UniqueBuildingVisited>(session.Events, e => Visit(e.Hero, NoticeText.Unique(State, e)));
        this.SubscribeWhileInTree<SphinxAnswered>(session.Events, e => Visit(e.Hero,
            !e.Right ? Texts.Line("hud.notice.sphinx-wrong", ("hero", State.GetHero(e.Hero).Name), ("wrong-morale", Sphinx.WrongMorale))
            : e.Artifact is { } prize ? Texts.Line("hud.notice.sphinx-artifact", ("hero", State.GetHero(e.Hero).Name), ("artifact", State.Artifacts.Get(prize).Name))
            : e.Experience > 0 ? Texts.Line("hud.notice.sphinx-experience", ("hero", State.GetHero(e.Hero).Name), ("experience", e.Experience))
            : Texts.Line("hud.notice.sphinx-no-room"), "q_sphinx"));
        this.SubscribeWhileInTree<QuestStageCompleted>(session.Events, e =>
        {
            var stages = State.MapEvents.Set.Find(e.Quest)?.Stages.Count
                ?? QuestObjective.For(State, e.Player).FirstOrDefault(q => q.Site == e.Site)?.Stages;
            if (e.Stage + 1 == stages)
            {
                Tell(e.Player, Texts.Line("quests.done", ("site", SiteName(e.Player, e.Site))), "q_event-reward");
            }
        });
        this.SubscribeWhileInTree<QuestLost>(session.Events, e =>
            Tell(e.Player, Texts.Line("quests.lost", ("player", State.GetPlayer(e.By).Name), ("site", SiteName(e.Player, e.Site)))));
        this.SubscribeWhileInTree<PlayerDefeated>(session.Events, e =>
        {
            foreach (var player in State.Players.Where(p => p.Id != e.Player && p.IsHuman && !p.IsDefeated))
            {
                Tell(player.Id, Texts.Line("hud.notice.defeated", ("player", State.GetPlayer(e.Player).Name), ("reason", e.Reason)));
            }
        });
        this.SubscribeWhileInTree<TurnStarted>(session.Events, e => StartTurn(e.Player));
        this.SubscribeWhileInTree<TurnEnded>(session.Events, e =>
        {
            if (_playsHere(e.Player))
            {
                Hide(); // unread, it waits for the player's next turn
                ShowLater();
            }
        });
    }

    private void FollowRewards(GameSession session)
    {
        this.SubscribeWhileInTree<ResourcePileCollected>(session.Events, e => Say(OwnerOf(e.Hero), e));
        this.SubscribeWhileInTree<ResourcesFound>(session.Events, e => Say(OwnerOf(e.Hero), e));
        this.SubscribeWhileInTree<MapObjectFoundEmpty>(session.Events, e => Say(OwnerOf(e.Hero), e));
        this.SubscribeWhileInTree<ObjectOwnerChanged>(session.Events, e => Say(e.Current, e));
        this.SubscribeWhileInTree<LootFound>(session.Events, e =>
        {
            if (!Say(OwnerOf(e.Hero), e))
            {
                Pickup(e.Hero, NoticeText.Loot(State, e));
            }
        });
        this.SubscribeWhileInTree<ArtifactGained>(session.Events, e =>
        {
            if (e.Source == ArtifactSource.Pickup)
            {
                Pickup(e.Hero, State.Artifacts.Get(e.Artifact).Name);
            }
        });
        this.SubscribeWhileInTree<ArtifactBackpackFull>(session.Events, e =>
            Visit(e.Hero, Texts.Line("card.full", ("hero", State.GetHero(e.Hero).Name), ("artifact", State.Artifacts.Get(e.Artifact).Name))));
        this.SubscribeWhileInTree<SpellsLearned>(session.Events, e =>
        {
            if (State.FindObject(e.Town) is Shrine)
            {
                Visit(e.Hero, Texts.Line("card.spell", ("hero", State.GetHero(e.Hero).Name),
                    ("spell", string.Join(", ", e.Spells.Select(id => State.Spells.Get(id).Name)))), "q_event-reward", e.Town);
            }
        });
        this.SubscribeWhileInTree<SurroundingsRevealed>(session.Events, e =>
        {
            if (State.FindObject(e.Object) is { } site)
            {
                Visit(e.Hero, Texts.Line("card.sight", ("site", site.Definition.Name)), "q_cartographer");
            }
        });
        this.SubscribeWhileInTree<KeyReceived>(session.Events, e =>
            Visit(e.Hero, Texts.Line("card.key", ("hero", State.GetHero(e.Hero).Name), ("colour", e.Colour)), "q_event-reward"));

        // A single visit can give four stats, or a status and movement. Keep its effects together.
        this.SubscribeWhileInTree<MapObjectCollected>(session.Events, e =>
        {
            FinishCollection();
            if (State.FindObject(e.Object) is BuffSite or TrainingSite && State.FindHero(e.Hero) is { } hero && _playsHere(hero.Owner))
            {
                _collection = (e.Hero, State.GetObject(e.Object));
            }
        });
        this.SubscribeWhileInTree<HeroStatusGained>(session.Events, e =>
        {
            if (_collection?.Site.Definition.Id == e.Status.Source)
            {
                Gain(e.Hero, NoticeText.Status(e.Status));
            }
        });
        this.SubscribeWhileInTree<HeroMovementGained>(session.Events, e =>
        {
            if (_collection?.Site is BuffSite { Rule: not BuffRule.Stables })
            {
                Gain(e.Hero, Texts.Line("card.status", ("amount", $"+{e.Amount}"), ("stat", Texts.Line("card.movement")),
                    ("duration", Texts.Line("card.today"))));
            }
        });
        this.SubscribeWhileInTree<HeroManaRestored>(session.Events, e =>
            Gain(e.Hero, Texts.Line("card.mana", ("current", e.Mana), ("max", e.MaxMana))));
        this.SubscribeWhileInTree<HeroExperienceGained>(session.Events, e =>
            Gain(e.Hero, Texts.Line("card.earned", ("amount", e.Amount))));
        this.SubscribeWhileInTree<HeroPrimaryStatRaised>(session.Events, e =>
            Gain(e.Hero, Texts.Line("card.effect", ("label", DecisionText.StatName(e.Stat)), ("value", $"+{e.Amount}"))));
        this.SubscribeWhileInTree<MapObjectVisited>(session.Events, _ => FinishCollection());
        this.SubscribeWhileInTree<CommandExecuted>(session.Events, _ => FinishCollection());
    }

    private void Gain(HeroId hero, string effect)
    {
        if (_collection?.Hero == hero)
        {
            _gains.Add(effect);
        }
    }

    private void FinishCollection()
    {
        if (_collection is { } visit)
        {
            if (_gains.Count > 0)
            {
                Visit(visit.Hero, string.Join('\n', _gains), "q_event-reward", visit.Site.Id);
            }

            _gains.Clear();
            _collection = null;
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        // Enter and Space come here only while Continue has no focus: the menu was open over the card.
        if (IsVisibleInTree() && IsCovered?.Invoke() != true
            && @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape or Key.Enter or Key.KpEnter or Key.Space })
        {
            Continue();
            GetViewport().SetInputAsHandled();
        }
    }

    private void StartTurn(PlayerId player)
    {
        if (!_session.InShownTurn)
        {
            return;
        }

        _notices.AwaitWalk(ShowCurrent); // the computer's heroes may still be walking
        if (!_playsHere(player))
        {
            return;
        }

        if (State.Date.IsFirstDayOfWeek && State.WeekEvent.Kind != Core.Domain.Turns.WeekEventKind.None)
        {
            Tell(player, Texts.Line(State.Date.Week == 1 ? Texts.Key("hud.notice.new-month")
                : Texts.Key("hud.notice.new-week"), ("event", State.WeekEvent.Describe(State.Creatures))));
        }

        if (TournamentRules.IsLastDay(State))
        {
            Tell(player, TournamentRules.LastDayNotice);
        }
    }

    private string SiteName(PlayerId player, MapObjectId id) =>
        QuestObjective.For(State, player).FirstOrDefault(q => q.Site == id)?.Name ?? Texts.Line("quests.site");

    private string NameOf(MapObjectId id) => State.FindObject(id)?.Definition.Name.ToLowerInvariant() ?? Texts.Line("card.place");

    private void Pickup(HeroId id, string reward)
    {
        if (State.FindHero(id) is { } hero)
        {
            Tell(hero.Owner, reward, "q_event-reward", Texts.Key("card.pickup"), hero.Name);
        }
    }

    private void Visit(HeroId id, string text, string picture = "q_event-message", MapObjectId? site = null)
    {
        if (State.FindHero(id) is { } hero)
        {
            var subject = site is { } target && State.FindObject(target) is { } place
                ? Texts.Line("card.event", ("hero", hero.Name), ("site", place.Definition.Name)) : hero.Name;
            Tell(hero.Owner, text, picture, Texts.Key("card.visit"), subject);
        }
    }

    private void Tell(PlayerId player, string text, string picture = "q_event-message", string? kind = null, string subject = "")
    {
        if (!_playsHere(player))
        {
            return;
        }

        _notices.Add(player, new Notice(kind ?? Texts.Key("card.notice"), subject, text, picture), ShowCurrent);
        Changed?.Invoke(); // the map waits from now on, the card opens on arrival
    }

    private PlayerId? OwnerOf(HeroId id) => State.FindHero(id)?.Owner;

    /// <summary>
    /// Says on the status line, once the hero has walked there, what needs no card; false when <paramref name="e"/> does. The line comes at the
    /// frame's end, after the move's own ("Arrived").
    /// </summary>
    private bool Say(PlayerId? player, IEvent e)
    {
        if (NoticeText.StatusLine(State, e) is not { } line)
        {
            return false;
        }

        if (player is { } owner && _playsHere(owner))
        {
            _afterWalk(() => Callable.From(() =>
            {
                if (IsInstanceValid(this) && IsInsideTree() && State.CurrentPlayer.Id == owner)
                {
                    _say(line);
                }
            }).CallDeferred());
        }

        return true;
    }

    /// <summary>A question or the pause comes before the cards, or has gone.</summary>
    public void Cover(bool covered)
    {
        if (_notices.Covered != covered)
        {
            _notices.Covered = covered;
            ShowCurrent();
        }
    }

    private void Continue()
    {
        if (_shown is { } card && _notices.Read(State.CurrentPlayer.Id, card))
        {
            ShowCurrent();
        }
    }

    private void ShowCurrent()
    {
        if (!_session.InShownTurn)
        {
            ShowLater(); // another person's command of a simultaneous day (ADR-366): once the game is back in the turn shown here
            return;
        }

        if (_notices.Open(State.CurrentPlayer.Id) is { } notice)
        {
            if (!ReferenceEquals(_shown, notice))
            {
                _shown = notice;
                _card.Present(notice.Kind, notice.Subject, notice.Picture);
                _card.Consequences(notice.Text, result: true);
            }

            Show();
        }
        else
        {
            Hide();
        }

        Changed?.Invoke();
    }

    /// <summary><see cref="ShowCurrent"/> at the frame's end.</summary>
    private void ShowLater() => Callable.From(() =>
    {
        if (IsInstanceValid(this) && IsInsideTree())
        {
            ShowCurrent();
        }
    }).CallDeferred();

    /// <summary>The open card takes Enter, Space and the controller's A, unless the menu is open or the player is typing.</summary>
    private void FocusContinue()
    {
        if (IsInstanceValid(this) && IsVisibleInTree() && IsCovered?.Invoke() != true && GetViewport().GuiGetFocusOwner() is not (LineEdit or TextEdit))
        {
            _continue.GrabFocus(hideFocus: true);
        }
    }
}
