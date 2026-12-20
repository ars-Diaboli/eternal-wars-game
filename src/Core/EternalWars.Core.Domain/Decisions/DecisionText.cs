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
    public const string Ok = "OK";

    /// <summary>Shows a dialogue's next line.</summary>
    public const string Next = "Next";

    /// <summary>Declines an offer and walks on.</summary>
    public const string Leave = "Leave";

    /// <summary>A town gate's answer that goes nowhere.</summary>
    public const string Stay = "Stay";

    /// <summary>The treasure chest's two rewards.</summary>
    public const string Gold = "Gold";

    public const string Experience = "Experience";

    /// <summary>The cartographer's map, bought.</summary>
    public const string Buy = "Buy";

    /// <summary>A deposit opened as a mine, or a training site's price paid.</summary>
    public const string Pay = "Pay";

    /// <summary>A Pandora's box opened.</summary>
    public const string Open = "Open";

    /// <summary>Guards that offer to join, taken in.</summary>
    public const string Accept = "Accept";

    /// <summary>Guards that try to flee, let go.</summary>
    public const string LetThemGo = "Let them go";

    /// <summary>Guards fought, whatever they offered.</summary>
    public const string Fight = "Fight";

    /// <summary>A full army's ticked stacks, kept.</summary>
    public const string Keep = "Keep";

    /// <summary>The battle fought out at once (ADR-090).</summary>
    public const string QuickCombat = "Quick combat";

    /// <summary>The battle width chosen by the side whose Tactics lets it (ADR-076).</summary>
    public const string BattleWidth = "Your Tactics lets you choose the battlefield width:";

    /// <summary>A town gate's question.</summary>
    public const string TownGate = "Town gate: go to which town?";

    /// <summary>A primary stat as the card names it.</summary>
    public static string StatName(PrimaryStat stat) => stat switch
    {
        PrimaryStat.SpellPower => "Spell Power",
        _ => stat.ToString(),
    };

    /// <summary>The treasure chest's question.</summary>
    public static string Chest => Texts.Line("card.chest");

    /// <summary>The cartographer's offer: the map of its level.</summary>
    public static string Cartographer(CartographerDecision cartographer) =>
        Texts.Line("card.cartographer", ("level", MapLevel(cartographer)));

    public static string MapOffer(CartographerDecision cartographer) =>
        Texts.Line("card.map", ("price", cartographer.Price), ("level", MapLevel(cartographer)));

    private static string MapLevel(CartographerDecision cartographer) =>
        Texts.Line(cartographer.Level == 0 ? "adventure.surface" : "adventure.underground").ToLowerInvariant();

    public static string MineOffer(GameState state, DepositDecision deposit)
    {
        var mine = state.ObjectCatalog.Get(state.GetObject(deposit.Deposit).Definition.Becomes!);
        return Texts.Line("card.mine", ("price", ResourceProviderRules.Describe(deposit.Price)), ("yield", mine.DailyYield), ("resource", mine.Resource));
    }

    /// <summary>A deposit's offer to become a mine.</summary>
    public static string Deposit(GameState state, DepositDecision deposit) =>
        $"Open the {state.GetObject(deposit.Deposit).Definition.Name.ToLowerInvariant()} as a mine?";

    /// <summary>The sphinx's riddle.</summary>
    public static string Sphinx(SphinxDecision sphinx) => $"The sphinx asks: {sphinx.Question}";

    /// <summary>A Pandora's box: what it holds when an arena map's day of preparation shows it (ARN-2 c), else that nobody knows.</summary>
    public static string PandorasBox(GameState state, PandorasBoxDecision box) =>
        AdventureIntel.ArenaContents(state, state.GetObject(box.Box)) is { Count: > 0 } shown
            ? $"A Pandora's box holding {string.Join("; ", shown)}. Open it?"
            : "A Pandora's box. Nobody knows what waits inside, or what guards it. Open it?";

    /// <summary>The witch hut's offer.</summary>
    public static string WitchHut(GameState state, WitchHutDecision hut) =>
        Texts.Line("card.witch", ("hero", state.GetHero(hut.Hero).Name));

    /// <summary>A skill the witch hut offers, with the level the hero would reach.</summary>
    public static string WitchHutSkill(Hero hero, SkillId skill) => $"{BuiltInSkills.Get(skill).Name} ({hero.Skills.Level(skill) + 1})";

    /// <summary>A town the gate leads to, and whether its entrance is blocked.</summary>
    public static string TownGateTown(TownGateOption town) => town.Available ? town.Name : $"{town.Name} (entrance blocked)";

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
    public static string TrainingStat(PrimaryStat stat) => $"+{TrainingRules.StatBonus} {StatName(stat)}";

    /// <summary>A map event's message, its reward lines below it (given once read), or its question (EVT-4 f).</summary>
    public static string MapEvent(MapEventDecision message) =>
        message.Lines.Count == 0 ? message.Text : message.Text + "\n\n" + string.Join('\n', message.Lines);

    /// <summary>A dialogue's line <paramref name="line"/> (ADR-242): its speaker above it, and which line of how many below.</summary>
    public static string DialogueLine(MapEventDecision dialogue, int line)
    {
        var shown = dialogue.Dialogue[Math.Min(line, dialogue.Dialogue.Count - 1)];
        var count = dialogue.Dialogue.Count > 1 ? $"\n\n({line + 1} / {dialogue.Dialogue.Count})" : "";
        return (shown.Speaker.Length > 0 ? $"{shown.Speaker}:\n" : "") + shown.Text + count;
    }

    /// <summary>A map event gave a full army more creatures (EVT-4 e): which stacks to keep.</summary>
    public static string ArmyChoice(GameState state, MapEventArmyDecision army) =>
        $"{state.GetHero(army.Hero).Name}'s army is full. Keep which stacks (up to {Army.SlotCount})?";

    /// <summary>A stack, by count and creature name (its id when the creature is unknown).</summary>
    public static string Stack(GameState state, CreatureStack stack) => Creatures(state, stack.Creature, stack.Count);

    /// <summary>Guards that offer to join, or try to flee.</summary>
    public static string Guard(GameState state, GuardEncounterDecision guard) =>
        guard.Offer == GuardOffer.Join
            ? $"{Creatures(state, guard.Creature, guard.Count)} offer to join you."
            : $"{Creatures(state, guard.Creature, guard.Count)} try to flee.";

    /// <summary>The answer that takes the guards' offer.</summary>
    public static string GuardAccept(GuardEncounterDecision guard) => guard.Offer == GuardOffer.Join ? Accept : LetThemGo;

    /// <summary>A hero's level-up: the stat it gained and the skill to choose.</summary>
    public static string LevelUp(GameState state, LevelUpDecision levelUp) =>
        $"{state.GetHero(levelUp.Hero).Name} reached level {levelUp.Level}: +1 {StatName(levelUp.Stat)}. Choose a skill:";

    /// <summary>A skill a level-up offers, with the level the hero would reach.</summary>
    public static string LevelUpSkill(Hero hero, SkillId skill) => $"{BuiltInSkills.Get(skill).Name} → {hero.Skills.Level(skill) + 1}";

    /// <summary>A battle of other computers' players (ADR-195): this screen only waits.</summary>
    public static string BattleElsewhere(GameState state, IReadOnlyList<PlayerId> people) =>
        $"{string.Join(" and ", people.Select(p => state.GetPlayer(p).Name))} {(people.Count == 1 ? "fights" : "fight")} a battle on another computer.";

    /// <summary>A battle under way.</summary>
    public static string BattleRound(BattleState battle) => $"Battle, round {battle.Round}.";

    private static string Creatures(GameState state, CreatureId creature, int count) =>
        $"{count} × {(state.Creatures.TryGet(creature, out var definition) ? definition.Name : creature)}";
}
