using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Decisions;

/// <summary>
/// A choice the game is waiting for before it can continue (treasure chest, exchange, guard offer, battle,
/// level-up; seer huts later). While one is pending, movement and End Turn are refused.
/// </summary>
public abstract record PendingDecision(HeroId Hero);

public enum TreasureChestReward
{
    Gold,
    Experience,
}

public sealed record TreasureChestDecision(HeroId Hero, MapObjectId Chest, int Gold, int Experience) : PendingDecision(Hero);

/// <summary>
/// A training site asks what the visitor takes (ADR-068): a stat (Arena, Colosseum) or a way to pay (Gazebo, Tree of Knowledge). <c>ChooseTrainingCommand</c>
/// answers; with <paramref name="CanDecline"/> it may also answer nothing and leave.
/// </summary>
public sealed record TrainingDecision(HeroId Hero, MapObjectId Site, IReadOnlyList<Objects.TrainingOption> Options, bool CanDecline) : PendingDecision(Hero)
{
    public bool Equals(TrainingDecision? other) =>
        other is not null && Hero == other.Hero && Site == other.Site && CanDecline == other.CanDecline && Options.SequenceEqual(other.Options);

    public override int GetHashCode() => HashCode.Combine(Hero, Site, Options.Count, CanDecline);

    public override string ToString() => $"TrainingDecision {{ Hero = {Hero}, Site = {Site}, Options = {string.Join(" | ", Options)}, CanDecline = {CanDecline} }}";
}

/// <summary>A deposit offers to become its mine for <paramref name="Price"/> (ADR-070, MAP-21): <c>AnswerDepositCommand</c>.</summary>
public sealed record DepositDecision(HeroId Hero, MapObjectId Deposit, Economy.ResourceSet Price) : PendingDecision(Hero);

/// <summary>A cartographer offers the map of a level for <paramref name="Price"/> gold (ADR-079): <c>AnswerCartographerCommand</c>.</summary>
public sealed record CartographerDecision(HeroId Hero, MapObjectId Cartographer, int Level, int Price) : PendingDecision(Hero);

/// <summary>A sphinx asks a riddle (ADR-079): <c>AnswerSphinxCommand</c> picks one of the three <paramref name="Options"/>.</summary>
public sealed record SphinxDecision(HeroId Hero, MapObjectId Sphinx, string Question, IReadOnlyList<string> Options, int Correct) : PendingDecision(Hero)
{
    public bool Equals(SphinxDecision? other) =>
        other is not null && Hero == other.Hero && Sphinx == other.Sphinx && Question == other.Question && Correct == other.Correct && Options.SequenceEqual(other.Options);

    public override int GetHashCode() => HashCode.Combine(Hero, Sphinx, Question, Correct);

    public override string ToString() =>
        $"SphinxDecision {{ Hero = {Hero}, Sphinx = {Sphinx}, Question = {Question}, Options = {string.Join(" | ", Options)}, Correct = {Correct} }}";
}

/// <summary>A Pandora's Box asks whether to open it (ADR-100); the contents and any guard stay hidden. <c>AnswerPandorasBoxCommand</c> answers.</summary>
public sealed record PandorasBoxDecision(HeroId Hero, MapObjectId Box) : PendingDecision(Hero);

/// <summary>
/// A map event shows a message or asks a question (ADR-115, EVT-4 f): <paramref name="Lines"/> are the rewards a message gives once it is read
/// (written out by the screen, ADR-756),
/// <paramref name="Answers"/> a question's two or three answers (empty for a message). <c>AnswerMapEventCommand</c> answers (0 for a message).
/// <paramref name="Hero"/> is the hero of a hero event, <see cref="NoHero"/> for player and town events.
/// </summary>
public sealed record MapEventDecision(HeroId Hero, string Event, string Text, IReadOnlyList<KeyedLine> Lines, IReadOnlyList<string> Answers)
    : PendingDecision(Hero)
{
    /// <summary>The hero of a player or town event's decision: none (hero ids start at 1).</summary>
    public static HeroId NoHero => default;

    /// <summary>
    /// What a turn-start message or question concerns (EVT-2 f): the camera moves there when it is shown. Null for hero events (the hero is in
    /// view) and for turn-start events that touch no place.
    /// </summary>
    public MapPosition? Place { get; init; }

    /// <summary>A dialogue's lines (ADR-242), each speaker named, shown one after another; <see cref="Text"/> is the first line's. Empty for a message.</summary>
    public IReadOnlyList<MapEvents.DialogueLine> Dialogue { get; init; } = [];

    /// <summary>
    /// A hint's message (ADR-474): a front-end whose person turned the hints off answers it at once instead of showing it, with the one answer a
    /// message has, so the game goes on as if it were read.
    /// </summary>
    public bool Hint { get; init; }

    /// <summary>
    /// The game's own question whether to complete a quest: its answers are the game's words and not the map author's, and so is the end of its
    /// text for a quest without words of its own (<see cref="CompleteQuestion"/>). They are in English here, for the digest; a screen writes
    /// them in the language chosen (<see cref="DecisionText.MapEventWords"/>, <see cref="DecisionText.MapEventAnswers"/>).
    /// </summary>
    public bool CompletesQuest { get; init; }

    /// <summary>What a quest's text ends with when its author wrote no question.</summary>
    internal const string CompleteQuestion = "\n\nComplete the quest?";

    public bool IsQuestion => Answers.Count > 0;

    public bool Equals(MapEventDecision? other) =>
        other is not null && Hero == other.Hero && Event == other.Event && Text == other.Text && Place == other.Place && Hint == other.Hint
        && CompletesQuest == other.CompletesQuest && Lines.SequenceEqual(other.Lines) && Answers.SequenceEqual(other.Answers) && Dialogue.SequenceEqual(other.Dialogue);

    public override int GetHashCode() => HashCode.Combine(Hero, Event, Text, Place, Lines.Count, Answers.Count);

    public override string ToString() =>
        $"MapEventDecision {{ Hero = {Hero}, Event = {Event}, Text = {Text}, Place = {Place}, Lines = {string.Join(" | ", Lines.Select(l => l.Canonical))}, Answers = {string.Join(" | ", Answers)}, Dialogue = {string.Join(" | ", Dialogue.Select(l => $"{l.Speaker}: {l.Text}"))}, Hint = {Hint} }}";
}

/// <summary>
/// A map event gave a person's hero creatures it has no room for (EVT-4 e): <paramref name="Stacks"/> are its army and the newcomers, and
/// <c>ChooseEventArmyCommand</c> keeps up to seven of them; the rest are left behind.
/// </summary>
public sealed record MapEventArmyDecision(HeroId Hero, IReadOnlyList<Armies.CreatureStack> Stacks) : PendingDecision(Hero)
{
    public bool Equals(MapEventArmyDecision? other) => other is not null && Hero == other.Hero && Stacks.SequenceEqual(other.Stacks);

    public override int GetHashCode() => HashCode.Combine(Hero, Stacks.Count);

    public override string ToString() => $"MapEventArmyDecision {{ Hero = {Hero}, Stacks = {string.Join(" | ", Stacks)} }}";
}

/// <summary>A witch hut offers up to two skills (ADR-079): <c>ChooseWitchHutSkillCommand</c> takes one, or none to leave.</summary>
public sealed record WitchHutDecision(HeroId Hero, MapObjectId Hut, IReadOnlyList<SkillId> Options) : PendingDecision(Hero)
{
    public bool Equals(WitchHutDecision? other) =>
        other is not null && Hero == other.Hero && Hut == other.Hut && Options.SequenceEqual(other.Options);

    public override int GetHashCode() => HashCode.Combine(Hero, Hut, Options.Count);

    public override string ToString() => $"WitchHutDecision {{ Hero = {Hero}, Hut = {Hut}, Options = {string.Join(" | ", Options)} }}";
}

/// <summary>
/// A town gate lists its visitor's owner's towns (ADR-068); <c>ChooseTownGateCommand</c> picks an available one, or none to stay.
/// </summary>
public sealed record TownGateDecision(HeroId Hero, MapObjectId Gate, IReadOnlyList<Objects.TownGateOption> Towns) : PendingDecision(Hero)
{
    public bool Equals(TownGateDecision? other) =>
        other is not null && Hero == other.Hero && Gate == other.Gate && Towns.SequenceEqual(other.Towns);

    public override int GetHashCode() => HashCode.Combine(Hero, Gate, Towns.Count);

    public override string ToString() => $"TownGateDecision {{ Hero = {Hero}, Gate = {Gate}, Towns = {string.Join(" | ", Towns)} }}";
}

/// <summary>
/// Two own heroes trade: the exchange screen is open (ADR-153, ADR-407). They met on the map, or <paramref name="Hero"/> visits <see cref="Town"/>
/// whose garrison <paramref name="Other"/> leads (HXS-6). Stacks, war machines and artifacts change hands while it is open; closing the screen
/// (<c>CompleteExchangeCommand</c>) resolves it, and <c>RevertExchangeCommand</c> puts both heroes back as they were when it opened.
/// </summary>
/// <remarks>
/// Two decisions are equal when the same heroes trade in the same place; <see cref="Opened"/> is how they stood then, which the state of the game
/// alone decides. Its text (the state digest's) names only the heroes and the town.
/// </remarks>
public sealed record HeroExchangeDecision(HeroId Hero, HeroId Other) : PendingDecision(Hero)
{
    /// <summary>The town whose visiting hero (<see cref="PendingDecision.Hero"/>) and garrison hero (<see cref="Other"/>) trade; null for a meeting on the map.</summary>
    public MapObjectId? Town { get; init; }

    /// <summary>Both heroes as they stood when the exchange opened (HXS-5), the mover first; empty for a decision made without them (tests).</summary>
    public IReadOnlyList<ExchangeSide> Opened { get; init; } = [];

    /// <summary>The exchange of two heroes as they stand now; <paramref name="town"/> is the town whose garrison <paramref name="other"/> leads.</summary>
    internal static HeroExchangeDecision Open(Heroes.Hero hero, Heroes.Hero other, Towns.Town? town = null) =>
        new(hero.Id, other.Id) { Town = town?.Id, Opened = [ExchangeSide.Of(hero, null), ExchangeSide.Of(other, town)] };

    /// <summary>Whether either hero no longer stands as it did when the exchange opened (what a revert would undo).</summary>
    public bool HasChanged(Game.GameState state) => Opened.Any(side => !side.Matches(state));

    public bool Equals(HeroExchangeDecision? other) => other is not null && Hero == other.Hero && Other == other.Other && Town == other.Town;

    public override int GetHashCode() => HashCode.Combine(Hero, Other, Town);

    public override string ToString() =>
        Town is { } town
            ? $"HeroExchangeDecision {{ Hero = {Hero}, Other = {Other}, Town = {town} }}"
            : $"HeroExchangeDecision {{ Hero = {Hero}, Other = {Other} }}";
}

public enum GuardOffer
{
    /// <summary>The neutrals offer to join the hero's army for free.</summary>
    Join,

    /// <summary>The neutrals try to flee; the hero lets them go or gives chase.</summary>
    Flee,
}

/// <summary>A neutral guard reacted to the hero (ADR-040). Accept = take the offer, decline = fight.</summary>
public sealed record GuardEncounterDecision(HeroId Hero, MapObjectId Guard, GuardOffer Offer, CreatureId Creature, int Count)
    : PendingDecision(Hero);

/// <summary>
/// A battle is being fought (<c>GameState.Battle</c>). It resolves itself when the battle ends; the players
/// command their sides through battle commands meanwhile.
/// </summary>
public sealed record BattleDecision(HeroId Hero) : PendingDecision(Hero);

/// <summary>
/// A hero reached <paramref name="Level"/>: the owner picks one of <paramref name="Options"/> (skill ids) to raise by one
/// level (ADR-048). <paramref name="Stat"/> is the primary stat the level raises, rolled with the offers (ADR-055).
/// </summary>
public sealed record LevelUpDecision(HeroId Hero, int Level, IReadOnlyList<SkillId> Options, Heroes.PrimaryStat Stat = Heroes.PrimaryStat.Attack)
    : PendingDecision(Hero)
{
    public bool Equals(LevelUpDecision? other) =>
        other is not null && Hero == other.Hero && Level == other.Level && Stat == other.Stat && Options.SequenceEqual(other.Options);

    public override int GetHashCode() => HashCode.Combine(Hero, Level, Options.Count, Stat);

    public override string ToString() => $"LevelUpDecision {{ Hero = {Hero}, Level = {Level}, Options = {string.Join(" | ", Options)}, Stat = {Stat} }}";
}
