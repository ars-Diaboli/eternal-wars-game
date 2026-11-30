using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Controls;

namespace EternalWars.Godot.UI.Hud.Decisions;

/// <summary>A treasure chest: its gold or its experience.</summary>
internal sealed class TreasureChestBuilder : DecisionBuilder<TreasureChestDecision>
{
    protected override void Build(DecisionCard card, TreasureChestDecision chest)
    {
        card.Prompt = DecisionText.Chest(chest);
        card.Button(DecisionText.Gold, new ResolveTreasureChestCommand(card.Player, TreasureChestReward.Gold)).WithCost(ResourceSet.Of(ResourceType.Gold, chest.Gold));
        card.Button(DecisionText.Experience, new ResolveTreasureChestCommand(card.Player, TreasureChestReward.Experience));
    }
}

/// <summary>The cartographer's map of a level, for its price.</summary>
internal sealed class CartographerBuilder : DecisionBuilder<CartographerDecision>
{
    protected override void Build(DecisionCard card, CartographerDecision cartographer)
    {
        card.Prompt = DecisionText.Cartographer(cartographer);
        card.Button(DecisionText.Buy, new AnswerCartographerCommand(card.Player, Buy: true)).WithCost(ResourceSet.Of(ResourceType.Gold, cartographer.Price));
        card.Button(DecisionText.Leave, new AnswerCartographerCommand(card.Player, Buy: false));
    }
}

/// <summary>A deposit opened as a mine, for its price.</summary>
internal sealed class DepositBuilder : DecisionBuilder<DepositDecision>
{
    protected override void Build(DecisionCard card, DepositDecision deposit)
    {
        card.Prompt = DecisionText.Deposit(card.State, deposit);
        card.Button(DecisionText.Pay, new AnswerDepositCommand(card.Player, Buy: true)).WithCost(deposit.Price);
        card.Button(DecisionText.Leave, new AnswerDepositCommand(card.Player, Buy: false));
    }
}

/// <summary>The sphinx's riddle: one button per answer.</summary>
internal sealed class SphinxBuilder : DecisionBuilder<SphinxDecision>
{
    protected override void Build(DecisionCard card, SphinxDecision sphinx)
    {
        card.Prompt = DecisionText.Sphinx(sphinx);
        for (var i = 0; i < sphinx.Options.Count; i++)
        {
            card.Button(sphinx.Options[i], new AnswerSphinxCommand(card.Player, i));
        }
    }
}

/// <summary>A Pandora's box, opened or left.</summary>
internal sealed class PandorasBoxBuilder : DecisionBuilder<PandorasBoxDecision>
{
    protected override void Build(DecisionCard card, PandorasBoxDecision box)
    {
        card.Prompt = DecisionText.PandorasBox(card.State, box);
        card.Button(DecisionText.Open, new AnswerPandorasBoxCommand(card.Player, Open: true));
        card.Button(DecisionText.Leave, new AnswerPandorasBoxCommand(card.Player, Open: false));
    }
}

/// <summary>The witch hut's skills, each with its icon and information.</summary>
internal sealed class WitchHutBuilder : DecisionBuilder<WitchHutDecision>
{
    protected override void Build(DecisionCard card, WitchHutDecision hut)
    {
        card.Prompt = DecisionText.WitchHut(card.State, hut);
        foreach (var skill in hut.Options)
        {
            card.Button(DecisionText.WitchHutSkill(card.State.GetHero(hut.Hero), skill), new ChooseWitchHutSkillCommand(card.Player, skill))
                .WithSkillIcon(skill)
                .WithInfo(detailed => InfoSheets.SkillChoice(card.State.GetHero(hut.Hero), skill, detailed));
        }

        card.Closer = card.Button(DecisionText.Leave, new ChooseWitchHutSkillCommand(card.Player, null));
    }
}

/// <summary>A town gate's towns, a blocked one shown off; many are a list.</summary>
internal sealed class TownGateBuilder : DecisionBuilder<TownGateDecision>
{
    protected override void Build(DecisionCard card, TownGateDecision gate)
    {
        var player = card.Player;
        card.Prompt = DecisionText.TownGate;
        foreach (var town in gate.Towns)
        {
            card.Button(DecisionText.TownGateTown(town), new ChooseTownGateCommand(player, town.Town), disabled: !town.Available)
                .WithInfo(detailed => card.State.FindObject(town.Town) is Core.Domain.Towns.Town shown
                    ? InfoSheets.Town(card.State, player, shown, detailed)
                    : null);
        }

        card.Closer = card.Button(DecisionText.Stay, new ChooseTownGateCommand(player, null));
    }
}

/// <summary>A training site's options: a stat raised, or a price paid.</summary>
internal sealed class TrainingBuilder : DecisionBuilder<TrainingDecision>
{
    protected override void Build(DecisionCard card, TrainingDecision training)
    {
        var site = (TrainingSite)card.State.GetObject(training.Site);
        card.Prompt = DecisionText.Training(card.State, training);
        foreach (var option in training.Options)
        {
            var price = TrainingRules.Price(site.Rule, option);
            if (TrainingRules.Stat(option) is { } trained)
            {
                card.Button(DecisionText.TrainingStat(trained), new ChooseTrainingCommand(card.Player, option)).WithStatIcon(trained);
            }
            else
            {
                card.Button(DecisionText.Pay, new ChooseTrainingCommand(card.Player, option)).WithCost(price);
            }
        }

        if (training.CanDecline)
        {
            card.Closer = card.Button(DecisionText.Leave, new ChooseTrainingCommand(card.Player, null));
        }
    }
}

/// <summary>Guards that offer to join or try to flee: taken up, or fought.</summary>
internal sealed class GuardEncounterBuilder : DecisionBuilder<GuardEncounterDecision>
{
    protected override void Build(DecisionCard card, GuardEncounterDecision guard)
    {
        var player = card.Player;
        card.Prompt = DecisionText.Guard(card.State, guard);
        card.Button(DecisionText.GuardAccept(guard), new RespondToGuardCommand(player, true))
            .WithInfo(detailed => InfoSheets.Decision(card.State, player, guard, detailed));
        card.Button(DecisionText.Fight, new RespondToGuardCommand(player, false))
            .WithInfo(detailed => InfoSheets.Decision(card.State, player, guard, detailed));
    }
}

/// <summary>A level-up's skills, each with its icon and information.</summary>
internal sealed class LevelUpBuilder : DecisionBuilder<LevelUpDecision>
{
    protected override void Build(DecisionCard card, LevelUpDecision levelUp)
    {
        var hero = card.State.GetHero(levelUp.Hero);
        card.Prompt = DecisionText.LevelUp(card.State, levelUp);
        foreach (var skill in levelUp.Options)
        {
            card.Button(DecisionText.LevelUpSkill(hero, skill), new ChooseSkillCommand(card.Player, skill))
                .WithSkillIcon(skill)
                .WithInfo(detailed => InfoSheets.SkillChoice(card.State.GetHero(levelUp.Hero), skill, detailed));
        }
    }
}
