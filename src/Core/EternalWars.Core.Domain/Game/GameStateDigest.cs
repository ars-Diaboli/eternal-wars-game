using System.Security.Cryptography;
using System.Text;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// Fingerprint of everything that matters in a running game (calendar, RNG, players, heroes and armies, objects,
/// pending decision, battle). Two games with equal digests are in the same state; replays and the simulator
/// use it to prove determinism. The digest has versions (ADR-213): a record says which one its final digest was computed with, and an older
/// version leaves out what was added after it, so older replays and saves still check.
/// </summary>
public static class GameStateDigest
{
    /// <summary>The first version: everything up to ADR-212; records without a digest version use it.</summary>
    public const int FirstVersion = 1;

    /// <summary>Version 2 adds the scenario tracking (<see cref="GameState.Tracking"/>, ADR-213).</summary>
    public const int SecondVersion = 2;

    /// <summary>
    /// Version 3 adds each person's battle, question and map events of a simultaneous day (ADR-366), slot by slot, and gives that day's current
    /// player as its host's turn (<see cref="TurnSlots.HostTurn"/>, whichever turn a view watches); before it the game had one battle and question
    /// at a time, which the digest gave without saying whose turn's.
    /// </summary>
    public const int ThirdVersion = 3;

    /// <summary>
    /// Version 4 writes a pending decision whole (ADR-523): a level-up's offers, which version 3 gave as their list's type name, a sphinx's
    /// right answer and a map event's hint (<see cref="DecisionText"/>).
    /// </summary>
    public const int FourthVersion = 4;

    /// <summary>The version a new record's digest is computed with.</summary>
    public const int CurrentVersion = FourthVersion;

    /// <summary>The digest of <paramref name="state"/> in <paramref name="version"/> (<see cref="CurrentVersion"/> when left out).</summary>
    public static string Compute(GameState state, int version = CurrentVersion) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Describe(state, version))))[..16];

    /// <summary>The canonical text the digest is computed from (handy when two digests differ).</summary>
    public static string Describe(GameState state, int version = CurrentVersion)
    {
        if (version is < FirstVersion or > CurrentVersion)
        {
            throw new ArgumentOutOfRangeException(nameof(version), version, $"Digest versions are {FirstVersion} to {CurrentVersion}.");
        }

        var text = new StringBuilder();
        // From version 3 a simultaneous day's current player is its host's turn, whichever open turn a view watches (GameSession.Watch, ADR-366);
        // before it, the turn the game was in (ADR-451).
        var current = version >= 3 && state.IsSimultaneous ? state.IndexOf(state.TurnSlots.HostTurn(state.Options.HostPlayer)) : state.CurrentPlayerPlace;
        Line($"date {state.Date} player {current} rng {state.RandomState} started {state.IsStarted}");

        // The simultaneous days (ADR-197) only when they are on, so older replays keep their digests.
        if (state.IsSimultaneous || state.SimultaneousEnded || state.SimultaneousConflict is not null)
        {
            Line($"open {string.Join(',', state.OpenTurns.Select(p => p.Value))} ended {state.SimultaneousEnded} conflict {state.SimultaneousConflict}");
        }
        if (state.WeekEvent.Kind != Turns.WeekEventKind.None || state.NextWeekEvent.Kind != Turns.WeekEventKind.None)
        {
            Line($"week {state.WeekEvent.Kind} {state.WeekEvent.Creature} next {state.NextWeekEvent.Kind} {state.NextWeekEvent.Creature}");
        }

        foreach (var player in state.Players)
        {
            // Keys (ADR-071) only when there are any, so older replays keep their digests.
            var keys = player.Keys.Count == 0 ? "" : $" keys {string.Join(',', player.Keys)}";
            // Likewise auto combat (ADR-090) only when it is on.
            var auto = player.AutoCombat == Battles.AutoCombatMode.Off ? "" : $" auto {player.AutoCombat}";
            Line($"player {player.Id.Value} team {player.Team.Value} {player.Resources} defeated {player.IsDefeated} townless {player.TownlessSince?.AbsoluteDay}{keys}{auto}");
        }

        // Garrison heroes (ADR-112) after the map's, marked, so older replays keep their digests.
        foreach (var (hero, kind) in state.Heroes.OrderBy(h => h.Id.Value).Select(h => (h, "hero")).Concat(state.GarrisonHeroes.Select(h => (h, "garrison-hero"))))
        {
            var army = Slots(hero.Army);
            // Statuses and visits (ADR-068) are written only when there are any, so older replays keep their digests.
            var statuses = hero.Statuses.Count == 0 ? "" : $" statuses {string.Join(',', hero.Statuses)}";
            var book = hero.HasSpellBook ? $" book {string.Join(',', hero.Spells.Select(s => $"{s.Key}:{s.Value}"))}" : "";
            book += hero.WarcriesLearned > 0 ? $" warcries {hero.WarcriesLearned}" : "";
            Line($"{kind} {hero.Id.Value} owner {hero.Owner.Value} at {hero.Position} mp {hero.MovementPoints}/{hero.MaxMovementPoints} mana {hero.Mana} xp {hero.Experience} stats {hero.Attack}/{hero.Defense}/{hero.SpellPower}/{hero.Knowledge} level {hero.Level}{(hero.WitchHutLevel is { } hut ? $" hut {hut}" : "")} skills {hero.Skills} machines {string.Join(',', hero.WarMachines.Order())} artifacts {hero.Artifacts} army {army}{statuses}{book}");
        }

        foreach (var hero in state.RetiredHeroes)
        {
            Line($"retired {hero.Id.Value} {hero.Definition} owner {hero.Owner.Value} xp {hero.Experience} level {hero.Level} skills {hero.Skills} artifacts {hero.Artifacts} army {Slots(hero.Army)}");
        }

        foreach (var mapObject in state.Objects.OrderBy(o => o.Id.Value))
        {
            var detail = mapObject.DigestState();
            var visits = mapObject.Visits.IsSpent ? $" visits {mapObject.Visits}" : "";
            Line($"object {mapObject.Id.Value} {mapObject.Definition.Id} at {mapObject.Position} {detail}{visits}");
        }

        if (state.DrawnRelics.Count > 0)
        {
            Line($"relics drawn {string.Join(',', state.DrawnRelics)}");
        }

        foreach (var (zone, relics) in state.ZoneDrawnRelics.Where(z => z.Value.Count > 0))
        {
            Line($"relics drawn zone {zone} {string.Join(',', relics)}");
        }

        foreach (var caravan in state.Caravans)
        {
            Line($"caravan {caravan.Id} owner {caravan.Owner.Value} {caravan.Source}->{caravan.Destination} {caravan.Creature}x{caravan.Count} days {caravan.DaysLeft} paid {caravan.Paid}{(caravan.Cargo is { } cargo ? $" cargo {cargo}" : "")}");
        }

        // The Grail (ADR-140) only on maps that have one or holes, so older replays keep their digests; a tournament's per zone (ADR-366).
        if (state.Grail.Position is not null || state.Grail.Holes.Count > 0 || state.Grail.Zones.Any())
        {
            Line($"grail {state.Grail.Position} found {state.Grail.IsFound} holes {string.Join(',', state.Grail.Holes.OrderBy(h => h.Level).ThenBy(h => h.Y).ThenBy(h => h.X))} puzzle {state.Grail.PuzzleOrigin}");
            foreach (var (zone, site) in state.Grail.Zones)
            {
                Line($"grail zone {zone.Value} {site.Position} found {site.IsFound} puzzle {site.PuzzleOrigin}");
            }

            foreach (var (player, pieces) in state.Grail.AllPieces)
            {
                Line($"puzzle {player.Value} {string.Join(',', pieces)}");
            }
        }

        // Map events (ADR-115) only on maps that have them, so older replays keep their digests.
        // From version 3 the running events are the shared slot's (a person's are in its slot's line); before it the one slot's, whichever turn's.
        var slots = state.TurnSlots.Busy.ToList();
        var shown = version >= 3 || slots.Count == 0 ? state.TurnSlots.Shared : slots[0].Slot;
        if (state.MapEvents.Describe(shown.Events) is { Length: > 0 } mapEvents)
        {
            Line($"events {mapEvents}");
        }

        // The deciding battle of an arena or a tournament (ADR-097, ADR-366) only once it is chosen, so older replays keep their digests; the
        // line keeps its "arena" label for both, so arena replays keep theirs.
        if (state.DecidingBattle is { } arena)
        {
            Line($"arena {arena.CombatPlace?.Value} {arena.Attacker?.Value}:{arena.AttackerHero?.Value} {arena.Defender?.Value}:{arena.DefenderHero?.Value} {arena.Result} {arena.Winner?.Value}");
        }

        // The scenario tracking (ADR-213) from version 2 on, once the game has started (a scenario not started tracks nothing, so the generator's
        // and the editor's pinned texts hold).
        if (version >= SecondVersion && state.IsStarted)
        {
            Line($"{state.Tracking.Describe()}");
        }

        Line($"outcome {state.Outcome?.Winners.Count} {state.Outcome?.Date}");

        // The shared slot as ever (on a day played turn by turn it is the only one); before version 3 there was one slot, whichever turn's.
        Slot(shown);
        if (version >= 3)
        {
            foreach (var (player, slot) in slots.Where(s => s.Player is not null))
            {
                Line($"slot {player!.Value.Value}{slot.Events.Describe()}");
                Slot(slot);
            }
        }

        return text.ToString();

        void Line(FormattableString line) => text.Append(FormattableString.Invariant(line)).Append('\n');

        void Slot(TurnSlot slot)
        {
            Line($"decision {DecisionText(slot.Decision, version)}");
            if (slot.Battle is { } battle)
            {
                Battle(battle);
            }
        }

        void Battle(Battles.BattleState battle)
        {
            Line($"battle {battle.Phase} width {battle.Width} round {battle.Round} active {battle.ActiveUnit?.Id}");
            foreach (var (side, mana) in battle.ManaLeft.OrderBy(m => m.Key))
            {
                Line($"mana {side} {mana} cast {battle.CastRounds.GetValueOrDefault(side)}");
            }

            foreach (var unit in battle.Units)
            {
                var spells = unit.Spells.Count == 0 ? "" : $" spells {string.Join(',', unit.Spells.Select(s => $"{s.Spell}:{s.UntilRound}"))}";
                Line($"unit {unit.Id} {unit.Side} {unit.Creature.Id} {unit.Count}/{unit.TopHealth} at {unit.Position} shots {unit.ShotsLeft}{spells}");
            }

            foreach (var structure in battle.Siege?.Structures ?? [])
            {
                Line($"siege {structure.Id} {structure.Kind} {structure.Health}/{structure.MaxHealth}");
            }
        }
    }

    /// <summary>
    /// A pending decision's text in <paramref name="version"/>: from version 4 its own, every field in it (ADR-523); before it the text version 3
    /// wrote, with a level-up's offers as their list's type name and without a sphinx's right answer or a map event's hint.
    /// </summary>
    internal static string? DecisionText(Decisions.PendingDecision? decision, int version) => version >= FourthVersion ? decision?.ToString() : decision switch
    {
        Decisions.LevelUpDecision up => $"LevelUpDecision {{ Hero = {up.Hero}, Level = {up.Level}, Options = {up.Options}, Stat = {up.Stat} }}",
        Decisions.SphinxDecision sphinx =>
            $"SphinxDecision {{ Hero = {sphinx.Hero}, Sphinx = {sphinx.Sphinx}, Question = {sphinx.Question}, Options = {string.Join(" | ", sphinx.Options)} }}",
        Decisions.MapEventDecision e =>
            $"MapEventDecision {{ Hero = {e.Hero}, Event = {e.Event}, Text = {e.Text}, Place = {e.Place}, Lines = {string.Join(" | ", e.Lines)}, Answers = {string.Join(" | ", e.Answers)}, Dialogue = {string.Join(" | ", e.Dialogue.Select(l => $"{l.Speaker}: {l.Text}"))} }}",
        _ => decision?.ToString(),
    };

    internal static string Slots(Armies.Army army) => string.Join(",", army.Slots.Select(s => s is null ? "-" : $"{s.Creature}:{s.Count}"));

    internal static string Pairs(IReadOnlyDictionary<string, int> values) =>
        string.Join(",", values.OrderBy(v => v.Key, StringComparer.Ordinal).Select(v => FormattableString.Invariant($"{v.Key}:{v.Value}")));

    /// <summary>The pairs of a dictionary keyed by content ids (ADR-243), written as one keyed by their strings.</summary>
    internal static string Pairs<TId>(IReadOnlyDictionary<TId, int> values)
        where TId : struct, Common.IContentId<TId> =>
        Pairs(values.ToDictionary(v => v.Key.Value, v => v.Value, StringComparer.Ordinal));
}
