using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Controls;

namespace EternalWars.Godot.UI.Hud.Decisions;

/// <summary>A treasure chest: its gold or its experience.</summary>
internal sealed class TreasureChestBuilder : DecisionBuilder<TreasureChestDecision>
{
    protected override void Build(DecisionCard card, TreasureChestDecision chest)
    {
        card.Prompt = DecisionText.Chest;
        card.Button(DecisionText.Gold, new ResolveTreasureChestCommand(card.Player, TreasureChestReward.Gold),
            effect: Texts.Line("card.gold", ("amount", chest.Gold)));
        card.Button(DecisionText.Experience, new ResolveTreasureChestCommand(card.Player, TreasureChestReward.Experience),
            effect: Texts.Line("card.experience", ("amount", chest.Experience), ("hero", card.State.GetHero(chest.Hero).Name)));
    }
}

/// <summary>The cartographer's map of a level, for its price.</summary>
internal sealed class CartographerBuilder : DecisionBuilder<CartographerDecision>
{
    protected override void Build(DecisionCard card, CartographerDecision cartographer)
    {
        card.Prompt = DecisionText.Cartographer(cartographer);
        card.Button(DecisionText.Buy, new AnswerCartographerCommand(card.Player, Buy: true), effect: DecisionText.MapOffer(cartographer));
        card.Button(DecisionText.Leave, new AnswerCartographerCommand(card.Player, Buy: false), effect: Texts.Line("card.no-cost"));
    }
}

/// <summary>A deposit opened as a mine, for its price.</summary>
internal sealed class DepositBuilder : DecisionBuilder<DepositDecision>
{
    protected override void Build(DecisionCard card, DepositDecision deposit)
    {
        card.Prompt = DecisionText.Deposit(card.State, deposit);
        card.Button(DecisionText.Pay, new AnswerDepositCommand(card.Player, Buy: true), effect: DecisionText.MineOffer(card.State, deposit));
        card.Button(DecisionText.Leave, new AnswerDepositCommand(card.Player, Buy: false), effect: Texts.Line("card.no-cost"));
    }
}

/// <summary>The sphinx's riddle: one button per answer.</summary>
internal sealed class SphinxBuilder : DecisionBuilder<SphinxDecision>
{
    protected override void Build(DecisionCard card, SphinxDecision sphinx)
    {
        card.Prompt = DecisionText.Sphinx(sphinx);
        card.Effect(Texts.Line("card.sphinx", ("amount", Sphinx.Experience)));
        card.Effect(Texts.Line("card.wrong", ("morale", Sphinx.WrongMorale)));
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
        card.Button(DecisionText.Open, new AnswerPandorasBoxCommand(card.Player, Open: true), effect: Texts.Line("card.open"));
        card.Button(DecisionText.Leave, new AnswerPandorasBoxCommand(card.Player, Open: false), effect: Texts.Line("card.closed"));
    }
}

/// <summary>The witch hut's skills, each with its icon and information.</summary>
internal sealed class WitchHutBuilder : DecisionBuilder<WitchHutDecision>
{
    protected override void Build(DecisionCard card, WitchHutDecision hut)
    {
        card.Prompt = DecisionText.WitchHut(card.State, hut);
        card.Effect(Texts.Line("card.lesson"));
        foreach (var skill in hut.Options)
        {
            card.Button(DecisionText.WitchHutSkill(card.State.GetHero(hut.Hero), skill), new ChooseWitchHutSkillCommand(card.Player, skill))
                .WithSkillIcon(skill)
                .WithInfo(detailed => InfoSheets.SkillChoice(card.State.GetHero(hut.Hero), skill, detailed));
        }

        card.Closer = card.Button(DecisionText.Leave, new ChooseWitchHutSkillCommand(card.Player, null), effect: Texts.Line("card.decline"));
    }
}

/// <summary>A town gate's towns, a blocked one shown off; many are a list.</summary>
internal sealed class TownGateBuilder : DecisionBuilder<TownGateDecision>
{
    protected override void Build(DecisionCard card, TownGateDecision gate)
    {
        var player = card.Player;
        card.Prompt = DecisionText.TownGate;
        card.Effect(Texts.Line("card.gate"));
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
        card.Prompt = DecisionText.Training(card.State, training);
        if (!training.CanDecline)
        {
            card.Effect(Texts.Line("card.train"));
        }

        foreach (var option in training.Options)
        {
            if (TrainingRules.Stat(option) is { } trained)
            {
                card.Button(DecisionText.TrainingStat(trained), new ChooseTrainingCommand(card.Player, option)).WithStatIcon(trained);
            }
            else
            {
                var label = Texts.Line(option == TrainingOption.PayGold ? "card.pay-gold" : "card.pay-resources");
                card.Button(label, new ChooseTrainingCommand(card.Player, option), effect: DecisionText.Lesson(card.State, training, option));
            }
        }

        if (training.CanDecline)
        {
            card.Closer = card.Button(DecisionText.Leave, new ChooseTrainingCommand(card.Player, null), effect: Texts.Line("card.train-later"));
        }
    }
}

/// <summary>Guards that offer to join or try to flee: taken up, or fought.</summary>
internal sealed class GuardEncounterBuilder : DecisionBuilder<GuardEncounterDecision>
{
    protected override void Build(DecisionCard card, GuardEncounterDecision guard)
    {
        var player = card.Player;
        card.Prompt = DecisionText.Guard(card.State, guard) + " " + Texts.Line("card.guard");
        card.Button(DecisionText.GuardAccept(guard), new RespondToGuardCommand(player, true),
                effect: Texts.Line(guard.Offer == GuardOffer.Join ? "card.join" : "card.flee"))
            .WithInfo(detailed => InfoSheets.Decision(card.State, player, guard, detailed));
        card.Button(DecisionText.Fight, new RespondToGuardCommand(player, false), effect: Texts.Line("card.fight"))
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
        card.Effect(Texts.Line("card.skill"));
        foreach (var skill in levelUp.Options)
        {
            card.Button(DecisionText.LevelUpSkill(hero, skill), new ChooseSkillCommand(card.Player, skill))
                .WithSkillIcon(skill)
                .WithInfo(detailed => InfoSheets.SkillChoice(card.State.GetHero(levelUp.Hero), skill, detailed));
        }
    }
}
