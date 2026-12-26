using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Decisions;

/// <summary>
/// The words of the question card (ADR-309, ADR-453): each question's prompt and its answers, as the card shows them. The card only lays them
/// out; which answers there are and what they do stay with the decision.
/// </summary>
public static class DecisionText
{
    /// <summary>Takes a message, or the last line of a dialogue.</summary>
    public static string Ok => Texts.Line("common.ok");

    /// <summary>Shows a dialogue's next line.</summary>
    public static string Next => Texts.Line("card.answer.next");

    /// <summary>Declines an offer and walks on.</summary>
    public static string Leave => Texts.Line("card.answer.leave");

    /// <summary>A town gate's answer that goes nowhere.</summary>
    public static string Stay => Texts.Line("card.answer.stay");

    /// <summary>The treasure chest's two rewards.</summary>
    public static string Gold => Texts.Line("card.answer.gold");

    public static string Experience => Texts.Line("card.answer.experience");

    /// <summary>The cartographer's map, bought.</summary>
    public static string Buy => Texts.Line("card.answer.buy");

    /// <summary>A deposit opened as a mine, or a training site's price paid.</summary>
    public static string Pay => Texts.Line("card.answer.pay");

    /// <summary>A Pandora's box opened.</summary>
    public static string Open => Texts.Line("card.answer.open");

    /// <summary>Guards that offer to join, taken in.</summary>
    public static string Accept => Texts.Line("card.answer.accept");

    /// <summary>Guards that try to flee, let go.</summary>
    public static string LetThemGo => Texts.Line("card.answer.let-them-go");

    /// <summary>Guards fought, whatever they offered.</summary>
    public static string Fight => Texts.Line("card.answer.fight");

    /// <summary>A full army's ticked stacks, kept.</summary>
    public static string Keep => Texts.Line("card.answer.keep");

    /// <summary>The battle fought out at once (ADR-090).</summary>
    public static string QuickCombat => Texts.Line("card.answer.quick-combat");

    /// <summary>The battle width chosen by the side whose Tactics lets it (ADR-076).</summary>
    public static string BattleWidth => Texts.Line("card.battle-width");

    /// <summary>A town gate's question.</summary>
    public static string TownGate => Texts.Line("card.town-gate");

    /// <summary>A primary stat as the card names it.</summary>
    public static string StatName(PrimaryStat stat) => stat.Name();

    /// <summary>The treasure chest's question.</summary>
    public static string Chest => Texts.Line("card.chest");

    /// <summary>The cartographer's offer: the map of its level.</summary>
    public static string Cartographer(CartographerDecision cartographer) =>
        Texts.Line("card.cartographer", ("level", MapLevel(cartographer)));

    public static string MapOffer(CartographerDecision cartographer) =>
        Texts.Line("card.map", ("price", cartographer.Price), ("level", MapLevel(cartographer)));

    private static string MapLevel(CartographerDecision cartographer) =>
        EnumNames.InSentence(Texts.Line(cartographer.Level == 0 ? Texts.Key("adventure.surface") : Texts.Key("adventure.underground")));

    public static string MineOffer(GameState state, DepositDecision deposit)
    {
        var mine = state.ObjectCatalog.Get(state.GetObject(deposit.Deposit).Definition.Becomes!);
        return Texts.Line("card.mine", ("price", ResourceProviderRules.Describe(deposit.Price)), ("yield", mine.DailyYield), ("resource", mine.Resource));
    }

    /// <summary>A deposit's offer to become a mine.</summary>
    public static string Deposit(GameState state, DepositDecision deposit) =>
        Texts.Line("card.deposit", ("deposit", EnumNames.InSentence(state.GetObject(deposit.Deposit).Definition.Name)));

    /// <summary>The sphinx's riddle.</summary>
    public static string Sphinx(SphinxDecision sphinx) => Texts.Line("card.riddle", ("question", sphinx.Question));

    /// <summary>A Pandora's box: what it holds when an arena map's day of preparation shows it (ARN-2 c), else that nobody knows.</summary>
    public static string PandorasBox(GameState state, PandorasBoxDecision box) =>
        AdventureIntel.ArenaContents(state, state.GetObject(box.Box)) is { Count: > 0 } shown
            ? Texts.Line("card.box-known", ("things", string.Join("; ", shown)))
            : Texts.Line("card.box-unknown");

    /// <summary>The witch hut's offer.</summary>
    public static string WitchHut(GameState state, WitchHutDecision hut) =>
        Texts.Line("card.witch", ("hero", state.GetHero(hut.Hero).Name));

    /// <summary>A skill the witch hut offers, with the level the hero would reach.</summary>
    public static string WitchHutSkill(Hero hero, SkillId skill) =>
        Texts.Line("card.skill-offer", ("skill", BuiltInSkills.Get(skill).Name), ("level", hero.Skills.Level(skill) + 1));

    /// <summary>A town the gate leads to, and whether its entrance is blocked.</summary>
    public static string TownGateTown(TownGateOption town) => town.Available ? Texts.Shown(town.Name) : Texts.Line("card.gate-blocked", ("town", town.Name));

    /// <summary>A training site's offer.</summary>
    public static string Training(GameState state, TrainingDecision training) =>
        Texts.Line("card.training", ("site", state.GetObject(training.Site).Definition.Name), ("hero", state.GetHero(training.Hero).Name));

    public static string Lesson(GameState state, TrainingDecision training, TrainingOption option)
    {
        var site = (TrainingSite)state.GetObject(training.Site);
        var amount = site.Rule == TrainingRule.Gazebo ? TrainingRules.GazeboExperience : TrainingRules.ExperienceToNextLevel(state.GetHero(training.Hero));
        return Texts.Line("card.pay", ("price", ResourceProviderRules.Describe(TrainingRules.Price(site.Rule, option))), ("amount", amount));
    }

    /// <summary>A training option that raises a stat; one that costs a price is <see cref="Pay"/>.</summary>
    public static string TrainingStat(PrimaryStat stat) => Texts.Line("card.stat", ("amount", TrainingRules.StatBonus), ("stat", stat));

    /// <summary>A map event's message, its reward lines below it (given once read), or its question (EVT-4 f).</summary>
    public static string MapEvent(MapEventDecision message) =>
        message.Lines.Count == 0 ? MapEventWords(message) : MapEventWords(message) + "\n\n" + string.Join('\n', message.Lines.Select(l => l.Text));

    /// <summary>A map event's words: its author's, and the game's own question whether to complete a quest in the language chosen.</summary>
    public static string MapEventWords(MapEventDecision message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return message.CompletesQuest && message.Text.EndsWith(MapEventDecision.CompleteQuestion, StringComparison.Ordinal)
            ? Texts.Shown(message.Text[..^MapEventDecision.CompleteQuestion.Length]) + "\n\n" + Texts.Line("card.quest.complete-question")
            : Texts.Shown(message.Text);
    }

    /// <summary>A map event's answers: its author's, or the game's own two about completing a quest in the language chosen.</summary>
    public static IReadOnlyList<string> MapEventAnswers(MapEventDecision message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return message.CompletesQuest ? [Texts.Line("card.quest.complete"), Texts.Line("card.quest.not-now")] : [.. message.Answers.Select(Texts.Shown)];
    }

    /// <summary>A dialogue's line <paramref name="line"/> (ADR-242): its speaker above it, and which line of how many below.</summary>
    public static string DialogueLine(MapEventDecision dialogue, int line)
    {
        var shown = dialogue.Dialogue[Math.Min(line, dialogue.Dialogue.Count - 1)];
        var count = dialogue.Dialogue.Count > 1 ? $"\n\n({line + 1} / {dialogue.Dialogue.Count})" : "";
        return (shown.Speaker.Length > 0 ? $"{Texts.Shown(shown.Speaker)}:\n" : "") + Texts.Shown(shown.Text) + count;
    }

    /// <summary>A map event gave a full army more creatures (EVT-4 e): which stacks to keep.</summary>
    public static string ArmyChoice(GameState state, MapEventArmyDecision army) =>
        Texts.Line("card.army-full", ("hero", state.GetHero(army.Hero).Name), ("slots", Army.SlotCount));

    /// <summary>A stack, by count and creature name (its id when the creature is unknown).</summary>
    public static string Stack(GameState state, CreatureStack stack) => Creatures(state, stack.Creature, stack.Count);

    /// <summary>Guards that offer to join, or try to flee.</summary>
    public static string Guard(GameState state, GuardEncounterDecision guard) =>
        Texts.Line(guard.Offer == GuardOffer.Join ? Texts.Key("card.guards-join") : Texts.Key("card.guards-flee"),
            ("guards", Creatures(state, guard.Creature, guard.Count)));

    /// <summary>The answer that takes the guards' offer.</summary>
    public static string GuardAccept(GuardEncounterDecision guard) => guard.Offer == GuardOffer.Join ? Accept : LetThemGo;

    /// <summary>A hero's level-up: the stat it gained and the skill to choose.</summary>
    public static string LevelUp(GameState state, LevelUpDecision levelUp) =>
        Texts.Line("card.level-up", ("hero", state.GetHero(levelUp.Hero).Name), ("level", levelUp.Level), ("stat", levelUp.Stat));

    /// <summary>A skill a level-up offers, with the level the hero would reach.</summary>
    public static string LevelUpSkill(Hero hero, SkillId skill) =>
        Texts.Line("card.level-up-skill", ("skill", BuiltInSkills.Get(skill).Name), ("level", hero.Skills.Level(skill) + 1));

    /// <summary>A battle of other computers' players (ADR-195): this screen only waits.</summary>
    public static string BattleElsewhere(GameState state, IReadOnlyList<PlayerId> people) =>
        Texts.Plural("card.battle-elsewhere", people.Count, ("players", people.Select(p => Texts.Shown(state.GetPlayer(p).Name))
            .Aggregate("", (all, name) => all.Length == 0 ? name : Texts.Line("card.and", ("first", all), ("second", name)))));

    /// <summary>A battle under way.</summary>
    public static string BattleRound(BattleState battle) => Texts.Line("card.battle-round", ("round", battle.Round));

    private static string Creatures(GameState state, CreatureId creature, int count) =>
        $"{count} × {(state.Creatures.TryGet(creature, out var definition) ? Texts.Shown(definition.Name) : creature)}";
}
