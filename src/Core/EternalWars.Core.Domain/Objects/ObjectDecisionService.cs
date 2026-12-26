using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Objects;

/// <summary>The answers to the decisions map object visits and hero meetings open: each refuses unless its decision is pending.</summary>
public sealed class ObjectDecisionService(
    ObjectInteractionContext context,
    BattleService battles,
    ProgressionService progression,
    ArtifactService artifacts,
    TownVisitService towns,
    PandorasBoxService boxes)
{
    private Game.GameState State => context.State;

    private Core.Events.IEventPublisher Events => context.Events;

    private DecisionSteps Steps => context.Steps;

    internal void ResolveTreasureChest(TreasureChestReward reward)
    {
        if (!Enum.IsDefined(reward))
        {
            throw new Commands.CommandRefusedException(KeyedLine.Of("refusal.chest.unknown-reward"));
        }

        var decision = Steps.TakeDecision<TreasureChestDecision>(KeyedLine.Of("refusal.none-waiting.chest"));

        // Everything the answer needs is found before anything changes, so a refusal leaves the state as it was.
        var chest = State.GetObject(decision.Chest);
        var hero = State.GetHero(decision.Hero);
        Steps.Resolve(decision);
        Steps.RemoveObject(chest);
        if (reward == TreasureChestReward.Gold)
        {
            context.Economy.Grant(hero.Owner, new ResourceSet(Gold: decision.Gold));
        }

        if (reward == TreasureChestReward.Experience)
        {
            progression.GrantExperience(hero, decision.Experience);
        }
    }

    /// <summary>Closes the exchange screen opened by a meeting of two own heroes.</summary>
    internal void CompleteExchange()
    {
        var decision = Steps.TakeDecision<HeroExchangeDecision>(KeyedLine.Of("refusal.none-waiting.exchange"));

        Steps.Resolve(decision);
    }

    /// <summary>
    /// Opens the exchange of a town's visiting hero and its garrison hero (HXS-6, ADR-407): the same exchange as a meeting on the map, with the
    /// garrison as the garrison hero's army.
    /// </summary>
    internal void OpenTownExchange(PlayerId player, MapObjectId townId)
    {
        if (State.FindObject(townId) is not Town town)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.not-a-town", ("town", townId)));
        }

        if (town.Owner != player)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.town-not-owned", ("town", town.Name), ("player", player)));
        }

        CommandGuard.NothingPending(State);

        CommandGuard.Refuse(TownRules.CheckExchange(State, town));

        Steps.Ask(HeroExchangeDecision.Open(TownRules.VisitingHero(State, town)!, town.GarrisonHero!, town));
    }

    /// <summary>
    /// Puts both heroes of the open exchange back as they stood when it opened (HXS-5): armies, war machines and artifacts at once, then an
    /// <see cref="ArmyChanged"/> (a garrison's <see cref="GarrisonChanged"/>) for each army that changed, a <see cref="HeroArtifactsChanged"/> for
    /// each hero whose artifacts changed, and <see cref="ExchangeReverted"/>.
    /// Nothing else can change while the exchange is open, so the record is always one the heroes can take back.
    /// </summary>
    internal void RevertExchange(PlayerId player)
    {
        var decision = Steps.TakeDecision<HeroExchangeDecision>(KeyedLine.Of("refusal.none-waiting.exchange"));
        if (State.GetHero(decision.Hero).Owner != player)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.exchange.not-yours", ("player", player)));
        }

        if (decision.Opened.Count == 0 || !decision.HasChanged(State))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.exchange.unchanged"));
        }

        var moved = decision.Opened.Where(side => !side.ArmyIn(State).Slots.SequenceEqual(side.Army)).ToList();
        var dressed = decision.Opened.Where(side => !side.ArtifactsMatch(State)).ToList();
        foreach (var side in decision.Opened)
        {
            side.Restore(State);
        }

        foreach (var side in moved)
        {
            if (side.Garrison is { } town)
            {
                Events.Publish(new GarrisonChanged(town, [.. side.Army]));
            }
            else
            {
                Events.Publish(new ArmyChanged(side.Hero, [.. side.Army]));
            }
        }

        foreach (var side in dressed)
        {
            artifacts.Announce(State.GetHero(side.Hero));
        }

        Events.Publish(new ExchangeReverted(decision.Hero, decision.Other));
    }

    /// <summary>The visitor of a town gate goes to the town picked, at no movement cost, or stays (ADR-068).</summary>
    internal void ResolveTownGate(MapObjectId? townId)
    {
        var decision = Steps.TakeDecision<TownGateDecision>(KeyedLine.Of("refusal.none-waiting.town-gate"));

        var hero = State.GetHero(decision.Hero);
        Town? town = null;
        if (townId is { } id)
        {
            town = State.FindObject(id) as Town;
            if (town is null || town.Owner != hero.Owner || decision.Towns.All(t => t.Town != id))
            {
                throw new CommandRefusedException(KeyedLine.Of("refusal.town-gate.not-listed"));
            }

            if (State.HeroAt(town.VisitPosition) is not null)
            {
                throw new CommandRefusedException(KeyedLine.Of("refusal.entrance-taken", ("town", town.Name)));
            }
        }

        Steps.Resolve(decision);
        if (town is not null)
        {
            var from = hero.Position;
            hero.Position = town.VisitPosition;
            Events.Publish(new HeroTeleported(hero.Id, from, hero.Position));
            towns.Enter(hero, town);
        }
    }

    /// <summary>The visitor of a training site picks an option, pays for it and trains; or leaves, where the site allows it (ADR-068).</summary>
    internal void ResolveTraining(TrainingOption? option)
    {
        var decision = Steps.TakeDecision<TrainingDecision>(KeyedLine.Of("refusal.none-waiting.training"));

        if (option is not { } picked)
        {
            if (!decision.CanDecline)
            {
                throw new CommandRefusedException(KeyedLine.Of("refusal.choose-an-option"));
            }

            Steps.Resolve(decision);
            return;
        }

        if (!decision.Options.Contains(picked))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.training.not-offered", ("training", picked)));
        }

        var hero = State.GetHero(decision.Hero);
        var site = (TrainingSite)State.GetObject(decision.Site);
        var price = TrainingRules.Price(site.Rule, picked);
        context.Economy.CheckAfford(hero.Owner, price);

        Steps.Resolve(decision);
        context.Economy.Spend(hero.Owner, price);
        context.TryCollect(hero, site);
        if (TrainingRules.Stat(picked) is { } stat)
        {
            progression.RaiseStat(hero, stat, TrainingRules.StatBonus);
        }

        var experience = site.Rule switch
        {
            TrainingRule.Gazebo => TrainingRules.GazeboExperience,
            TrainingRule.TreeOfKnowledge => TrainingRules.ExperienceToNextLevel(hero),
            _ => 0,
        };
        progression.GrantExperience(hero, experience);
    }

    /// <summary>The visitor's player pays for the deposit, which becomes the mine of its kind with the same id, flagged for the player; or leaves.</summary>
    internal void ResolveDeposit(bool buy)
    {
        var decision = Steps.TakeDecision<DepositDecision>(KeyedLine.Of("refusal.none-waiting.deposit"));

        // The mine is made and the price checked before anything changes, so a refusal leaves the decision pending and spends nothing.
        var hero = State.GetHero(decision.Hero);
        var deposit = (Deposit)State.GetObject(decision.Deposit);
        var mine = buy ? new Mine(deposit.Id, BuiltInMapObjects.MineAtSite(deposit.Definition, State.ObjectCatalog.Get(deposit.Definition.Becomes!)), deposit.Position, hero.Owner) : null;
        if (buy)
        {
            context.Economy.CheckAfford(hero.Owner, decision.Price);
        }

        Steps.Resolve(decision);
        if (mine is null)
        {
            return;
        }

        context.Economy.Spend(hero.Owner, decision.Price);
        State.RemoveObject(deposit);
        State.AddObject(mine);
        Events.Publish(new DepositBought(mine.Id, hero.Id, hero.Owner, decision.Price));
        Events.Publish(new MapObjectChanged(mine.Id));
        Ownership.Announce(mine, previous: null, Events);
    }

    /// <summary>The visitor's player buys the cartographer's map of its level, or leaves (ADR-079, MAP-31).</summary>
    internal void ResolveCartographer(bool buy)
    {
        var decision = Steps.TakeDecision<CartographerDecision>(KeyedLine.Of("refusal.none-waiting.cartographer"));

        var hero = State.GetHero(decision.Hero);
        var cartographer = (Cartographer)State.GetObject(decision.Cartographer);
        var price = new ResourceSet(Gold: decision.Price);
        if (buy)
        {
            context.Economy.CheckAfford(hero.Owner, price, KeyedLine.Of("refusal.not-enough-gold"));
        }

        Steps.Resolve(decision);
        if (!buy)
        {
            return;
        }

        context.Economy.Spend(hero.Owner, price, KeyedLine.Of("refusal.not-enough-gold"));
        cartographer.Sell(hero.Owner);
        Events.Publish(new MapBought(cartographer.Id, hero.Id, hero.Owner, decision.Level));
        var map = State.Map;
        context.RevealSurroundings(hero, cartographer.Id, new MapPosition(map.Width / 2, map.Height / 2, decision.Level), map.Width + map.Height, wholeLevel: true);
    }

    /// <summary>
    /// The hero answers the sphinx (ADR-079, MAP-27): right brings a Major artifact or 5000 experience (even odds; a full backpack loses the
    /// artifact); wrong ends the hero's movement for the day and costs 3 morale in its next battle.
    /// </summary>
    internal void ResolveSphinx(int option)
    {
        var decision = Steps.TakeDecision<SphinxDecision>(KeyedLine.Of("refusal.none-waiting.sphinx"));

        if (option < 0 || option >= decision.Options.Count)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.sphinx.not-offered", ("option", option)));
        }

        var hero = State.GetHero(decision.Hero);
        var sphinx = (Sphinx)State.GetObject(decision.Sphinx);
        Steps.Resolve(decision);
        context.TryCollect(hero, sphinx);
        if (option != decision.Correct)
        {
            var lost = hero.MovementPoints;
            hero.MovementPoints = 0;
            Events.Publish(new SphinxAnswered(sphinx.Id, hero.Id, Right: false));
            if (lost > 0)
            {
                Events.Publish(new HeroMovementGained(hero.Id, -lost, 0));
            }

            progression.GrantStatus(hero, new HeroStatus(sphinx.Definition.Id, HeroStatusKind.Morale, Sphinx.WrongMorale, StatusExpiry.NextBattle));
            return;
        }

        if (State.Random.Next(2) == 0 && artifacts.Draw(ArtifactTier.Major, hero.Owner) is { } artifact)
        {
            var kept = artifacts.Grant(hero, artifact, ArtifactSource.Found);
            Events.Publish(new SphinxAnswered(sphinx.Id, hero.Id, Right: true, Artifact: kept ? artifact : (Common.ArtifactId?)null));
            return;
        }

        Events.Publish(new SphinxAnswered(sphinx.Id, hero.Id, Right: true, Experience: Sphinx.Experience));
        progression.GrantExperience(hero, Sphinx.Experience);
    }

    /// <summary>The hero opens the Pandora's Box, fighting its guard first if it has one, or leaves it closed (ADR-100, MAP-35).</summary>
    internal void ResolvePandorasBox(bool open)
    {
        var decision = Steps.TakeDecision<PandorasBoxDecision>(KeyedLine.Of("refusal.none-waiting.box"));

        var hero = State.GetHero(decision.Hero);
        var box = (PandorasBox)State.GetObject(decision.Box);
        Steps.Resolve(decision);
        if (!open)
        {
            return;
        }

        if (box.IsGuarded)
        {
            battles.BeginBoxBattle(hero, box);
            return;
        }

        boxes.Open(hero, box);
    }

    /// <summary>The hero learns or improves one of the witch hut's skills, or leaves without (ADR-079, MAP-34).</summary>
    internal void ResolveWitchHut(SkillId? skill)
    {
        var decision = Steps.TakeDecision<WitchHutDecision>(KeyedLine.Of("refusal.none-waiting.witch"));

        if (skill is { } offered && !decision.Options.Contains(offered))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.skill.not-offered", ("skill", skill)));
        }

        var hero = State.GetHero(decision.Hero);
        if (skill is { } raised && !hero.Skills.CanRaise(raised))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.skill.cannot-be-raised",
                ("skill", BuiltInSkills.Get(raised).Name))); // a full set of skill groups
        }

        Steps.Resolve(decision);
        if (skill is { } learned)
        {
            hero.Skills.Raise(learned);
            hero.WitchHutLevel = hero.Level;
            Events.Publish(new WitchHutSkillLearned(decision.Hut, hero.Id, learned, hero.Skills.Level(learned)));
        }
    }
}
