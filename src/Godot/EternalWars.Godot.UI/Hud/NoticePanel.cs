using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>Passive cards never command the game. Keep them per seat until acknowledged, behind required decisions (ADR-687).</summary>
public partial class NoticePanel : PanelContainer
{
    private sealed record Notice(string Kind, string Subject, string Text, string Picture);

    private readonly AdventureCard _card = new();
    private readonly Dictionary<PlayerId, Queue<Notice>> _waiting = [];
    private readonly List<string> _gains = [];
    private (HeroId Hero, MapObject Site)? _collection;
    private GameSession _session = null!;
    private Func<PlayerId, bool> _playsHere = null!;
    private Notice? _shown;
    private bool _covered;
    private GameState State => _session.State;

    public void Bind(GameSession session, Func<PlayerId, bool> playsHere)
    {
        _session = session;
        _playsHere = playsHere;
        AddChild(_card);
        _card.Bind(passive: true);
        _card.Prompt.Visible = false;
        var ok = new Button { Text = Texts.Key("card.continue") }.WithIcon(UiIcon.Confirm, keepText: true);
        ok.Pressed += Continue;
        _card.AddChild(Screens.ButtonRow(ok));
        Hide();
        FollowRewards(session);
        this.SubscribeWhileInTree<SignRead>(session.Events, e => Visit(e.Hero, $"The sign reads: \"{e.Message}\""));
        this.SubscribeWhileInTree<MapObjectRefused>(session.Events, e => Visit(e.Hero, e.Reason));
        this.SubscribeWhileInTree<MapObjectFoundEmpty>(session.Events, e => Visit(e.Hero, $"Nothing more to find at the {NameOf(e.Object)} for now."));
        this.SubscribeWhileInTree<HeroFreed>(session.Events, e => Visit(e.Hero, $"{State.GetHero(e.Hero).Name} (level {e.Level}) is free and joins you."));
        this.SubscribeWhileInTree<CreatureBankPlundered>(session.Events, e =>
            Visit(e.Hero, $"The {NameOf(e.Bank)} is yours to plunder: {ResourceProviderRules.Describe(e.Resources)}"
                         + (e.Artifact is { } artifact ? $" and {State.Artifacts.Get(artifact).Name}." : ".")));
        this.SubscribeWhileInTree<PandorasBoxOpened>(session.Events, e => Visit(e.Hero, NoticeText.Box(State, e), "q_pandoras-box"));
        this.SubscribeWhileInTree<AstrologerConsulted>(session.Events, e =>
            Visit(e.Hero, e.Next.Kind == Core.Domain.Turns.WeekEventKind.None
                ? "The astrologer reads nothing unusual in the stars: next week will be an ordinary week."
                : $"The astrologer reads the stars. Next week: {e.Next.Describe(State.Creatures)}"));
        this.SubscribeWhileInTree<ObeliskVisited>(session.Events, e =>
            Visit(e.Hero, NoticeText.Obelisk(State, e.Player), "q_cartographer"));
        this.SubscribeWhileInTree<HoleDug>(session.Events, e =>
            Visit(e.Hero, e.Grail is { } grail ? $"{State.GetHero(e.Hero).Name} digs up the {State.Artifacts.Get(grail).Name}! Bring it into one of your towns."
                : GrailRules.SiteOf(State, State.GetHero(e.Hero).Owner) is { IsFound: false } site && site.Position == e.Position
                    ? "Something lies here, but there is no room left to carry it."
                : "Nothing here but earth and stones."));
        this.SubscribeWhileInTree<GrailBuildingRaised>(session.Events, e =>
            Visit(e.Hero, $"The Grail is laid to rest, and {e.Name} rises in {(State.FindObject(e.Town) is Core.Domain.Towns.Town raisedIn ? raisedIn.Name : "your town")}: +5000 gold a day, +50 % growth, and stronger defenders in a siege."));
        this.SubscribeWhileInTree<UniqueBuildingVisited>(session.Events, e => Visit(e.Hero, NoticeText.Unique(State, e)));
        this.SubscribeWhileInTree<SphinxAnswered>(session.Events, e => Visit(e.Hero,
            !e.Right ? $"Wrong. The sphinx's stare ends {State.GetHero(e.Hero).Name}'s day ({Sphinx.WrongMorale} morale for the next battle)."
            : e.Artifact is { } prize ? $"Right. The sphinx gives {State.GetHero(e.Hero).Name} the {State.Artifacts.Get(prize).Name}."
            : e.Experience > 0 ? $"Right. The sphinx's lesson gives {State.GetHero(e.Hero).Name} {e.Experience} experience."
            : "Right, but there is no room left to carry the sphinx's prize.", "q_sphinx"));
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
                Tell(player.Id, $"{State.GetPlayer(e.Player).Name} is defeated: {e.Reason}");
            }
        });
        this.SubscribeWhileInTree<TurnStarted>(session.Events, e => StartTurn(e.Player));
        this.SubscribeWhileInTree<TurnEnded>(session.Events, e =>
        {
            if (e.Player == State.CurrentPlayer.Id)
            {
                Hide();
            }
        });
    }

    private void FollowRewards(GameSession session)
    {
        this.SubscribeWhileInTree<ResourcePileCollected>(session.Events, e =>
            Pickup(e.Hero, ResourceProviderRules.Describe(ResourceSet.Of(e.Resource, e.Amount))));
        this.SubscribeWhileInTree<LootFound>(session.Events, e => Pickup(e.Hero, NoticeText.Loot(State, e)));
        this.SubscribeWhileInTree<ArtifactGained>(session.Events, e =>
        {
            if (e.Source == ArtifactSource.Pickup)
            {
                Pickup(e.Hero, State.Artifacts.Get(e.Artifact).Name);
            }
        });
        this.SubscribeWhileInTree<ArtifactBackpackFull>(session.Events, e =>
            Visit(e.Hero, Texts.Line("card.full", ("hero", State.GetHero(e.Hero).Name), ("artifact", State.Artifacts.Get(e.Artifact).Name))));
        this.SubscribeWhileInTree<ResourcesFound>(session.Events, e =>
            Visit(e.Hero, ResourceProviderRules.Describe(e.Resources), "q_event-reward", e.Object));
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
        this.SubscribeWhileInTree<ObjectOwnerChanged>(session.Events, e =>
        {
            if (e.Current is { } owner && _playsHere(owner) && State.FindObject(e.Object) is { } site
                && site is Mine or CreatureDwelling)
            {
                Tell(owner, Texts.Line("card.captured", ("site", site.Definition.Name), ("player", State.GetPlayer(owner).Name)),
                    "q_event-reward", Texts.Key("card.visit"));
            }
        });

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
        if (IsVisibleInTree() && @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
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

        ShowCurrent();
        if (!_playsHere(player))
        {
            return;
        }

        if (State.Date.IsFirstDayOfWeek && State.WeekEvent.Kind != Core.Domain.Turns.WeekEventKind.None)
        {
            Tell(player, $"{(State.Date.Week == 1 ? "A new month" : "A new week")} begins. {State.WeekEvent.Describe(State.Creatures)}");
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

        if (!_waiting.TryGetValue(player, out var queue))
        {
            _waiting[player] = queue = [];
        }

        queue.Enqueue(new Notice(kind ?? Texts.Key("card.notice"), subject, text, picture));
        if (player == State.CurrentPlayer.Id && _session.InShownTurn)
        {
            ShowCurrent();
        }
    }

    public void Cover(bool covered)
    {
        _covered = covered;
        ShowCurrent();
    }

    private void Continue()
    {
        if (_waiting.TryGetValue(State.CurrentPlayer.Id, out var queue) && queue.TryPeek(out var first) && ReferenceEquals(first, _shown))
        {
            queue.Dequeue();
            ShowCurrent();
        }
    }

    private void ShowCurrent()
    {
        if (_covered || !_waiting.TryGetValue(State.CurrentPlayer.Id, out var queue) || !queue.TryPeek(out var notice))
        {
            Hide();
            return;
        }

        if (!ReferenceEquals(_shown, notice))
        {
            _shown = notice;
            _card.Present(notice.Kind, notice.Subject, notice.Picture);
            _card.Consequences(notice.Text, result: true);
        }

        Show();
    }
}
