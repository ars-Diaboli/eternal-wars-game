using System.Buffers;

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

    public const int FifthVersion = 5; // invariant nested values
    public const int SixthVersion = 6; // caravan progress on detours

    public const int SeventhVersion = 7; // adjacent pickups (ADR-801)

    public const int EighthVersion = 8; // adjacent dwellings and smaller sites for Haven's first two tiers

    /// <summary>Version 9 uses smaller dwellings for every tier 1 and 2 base creature.</summary>
    public const int CurrentVersion = 9;

    /// <summary>The digest of <paramref name="state"/> in <paramref name="version"/> (<see cref="CurrentVersion"/> when left out).</summary>
    public static string Compute(GameState state, int version = CurrentVersion)
    {
        // The text goes into the hash as it is written, never built whole (ADR-536).
        using var hash = new DigestHash();
        Write(state, version, hash);
        return hash.Finish();
    }

    /// <summary>The canonical text the digest is computed from (handy when two digests differ): the digest is its UTF-8 bytes' SHA-256.</summary>
    public static string Describe(GameState state, int version = CurrentVersion)
    {
        using var text = new DigestText();
        Write(state, version, text);
        return text.ToString();
    }

    /// <summary>
    /// Writes nested interpolations and record text in the same culture as the outer lines.
    /// </summary>
    private static void Write(GameState state, int version, DigestWriter w)
    {
        if (version <= FourthVersion)
        {
            WriteLines(state, version, w); // legacy records used the caller’s culture for nested values
            return;
        }

        var previous = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            WriteLines(state, version, w);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    internal static string DescribeForRefusal(GameState state)
    {
        var text = new System.Text.StringBuilder(Describe(state));
        foreach (var player in state.Players)
        {
            var id = player.Id;
            text.AppendLine(System.Globalization.CultureInfo.InvariantCulture, $"{id} {player.IsHuman} {player.TookPart} {player.HadTown} {state.TurnSlots.DoneToday.Contains(id)} {state.TurnSlots.BegunToday.Contains(id)}");
            text.AppendJoin(',', state.Fog.ExploredOf(id)).AppendLine();
            text.AppendJoin(',', state.Fog.SightOf(id)).AppendLine();
            text.AppendJoin(',', state.Memory.Of(id)).AppendLine();
        }

        foreach (var box in state.Objects.OfType<Objects.PandorasBox>())
        {
            var contents = box.Contents;
            text.AppendLine(System.Globalization.CultureInfo.InvariantCulture, $"{box.Id} skills {string.Join(',', contents.Skills)} artifacts {string.Join(',', contents.Artifacts)} creatures {string.Join(',', contents.Creatures)}");
        }

        return text.ToString();
    }

    private static void WriteLines(GameState state, int version, DigestWriter w)
    {
        if (version is < FirstVersion or > CurrentVersion)
        {
            throw new ArgumentOutOfRangeException(nameof(version), version, $"Digest versions are {FirstVersion} to {CurrentVersion}.");
        }

        Calendar(state, version, w);
        People(state, w);
        Objects(state, w);
        Extras(state, version, w);

        // Map events (ADR-115) only on maps that have them, so older replays keep their digests.
        // From version 3 the running events are the shared slot's (a person's are in its slot's line); before it the one slot's, whichever turn's.
        var slots = state.TurnSlots.Busy.ToList();
        var shown = version >= 3 || slots.Count == 0 ? state.TurnSlots.Shared : slots[0].Slot;
        if (state.MapEvents.Describe(shown.Events) is { Length: > 0 } mapEvents)
        {
            w.Line($"events {mapEvents}");
        }

        // The deciding battle of an arena or a tournament (ADR-097, ADR-366) only once it is chosen, so older replays keep their digests; the
        // line keeps its "arena" label for both, so arena replays keep theirs.
        if (state.DecidingBattle is { } arena)
        {
            w.Line($"arena {arena.CombatPlace?.Value} {arena.Attacker?.Value}:{arena.AttackerHero?.Value} {arena.Defender?.Value}:{arena.DefenderHero?.Value} {arena.Result} {arena.Winner?.Value}");
        }

        // The scenario tracking (ADR-213) from version 2 on, once the game has started (a scenario not started tracks nothing, so the generator's
        // and the editor's pinned texts hold).
        if (version >= SecondVersion && state.IsStarted)
        {
            w.Line($"{state.Tracking.Describe()}");
        }

        w.Line($"outcome {state.Outcome?.Winners.Count} {state.Outcome?.Date}");

        // The shared slot as ever (on a day played turn by turn it is the only one); before version 3 there was one slot, whichever turn's.
        Slot(shown, version, w);
        if (version >= 3)
        {
            foreach (var (player, slot) in slots.Where(s => s.Player is not null))
            {
                w.Line($"slot {player!.Value.Value}{slot.Events.Describe()}");
                Slot(slot, version, w);
            }
        }
    }

    private static void Calendar(GameState state, int version, DigestWriter w)
    {
        // From version 3 a simultaneous day's current player is its host's turn, whichever open turn a view watches (GameSession.Watch, ADR-366);
        // before it, the turn the game was in (ADR-451).
        var current = version >= 3 && state.IsSimultaneous ? state.IndexOf(state.TurnSlots.HostTurn(state.Options.HostPlayer)) : state.CurrentPlayerPlace;
        w.Line($"date {state.Date} player {current} rng {state.RandomState} started {state.IsStarted}");

        // The simultaneous days (ADR-197) only when they are on, so older replays keep their digests.
        if (state.IsSimultaneous || state.SimultaneousEnded || state.SimultaneousConflict is not null)
        {
            w.Line($"open {string.Join(',', state.OpenTurns.Select(p => p.Value))} ended {state.SimultaneousEnded} conflict {state.SimultaneousConflict}");
        }
        if (state.WeekEvent.Kind != Turns.WeekEventKind.None || state.NextWeekEvent.Kind != Turns.WeekEventKind.None)
        {
            w.Line($"week {state.WeekEvent.Kind} {state.WeekEvent.Creature} next {state.NextWeekEvent.Kind} {state.NextWeekEvent.Creature}");
        }
    }

    private static void People(GameState state, DigestWriter w)
    {
        foreach (var player in state.Players)
        {
            // Keys (ADR-071) only when there are any, so older replays keep their digests.
            var keys = player.Keys.Count == 0 ? "" : $" keys {string.Join(',', player.Keys)}";
            // Likewise auto combat (ADR-090) only when it is on.
            var auto = player.AutoCombat == Battles.AutoCombatMode.Off ? "" : $" auto {player.AutoCombat}";
            w.Line($"player {player.Id.Value} team {player.Team.Value} {player.Resources} defeated {player.IsDefeated} townless {player.TownlessSince?.AbsoluteDay}{keys}{auto}");
        }

        // Garrison heroes (ADR-112) after the map's, marked, so older replays keep their digests.
        foreach (var (hero, kind) in state.Heroes.OrderBy(h => h.Id.Value).Select(h => (h, "hero")).Concat(state.GarrisonHeroes.Select(h => (h, "garrison-hero"))))
        {
            var army = Slots(hero.Army);
            // Statuses and visits (ADR-068) are written only when there are any, so older replays keep their digests.
            var statuses = hero.Statuses.Count == 0 ? "" : $" statuses {string.Join(',', hero.Statuses)}";
            var book = hero.HasSpellBook ? $" book {string.Join(',', hero.Spells.Select(s => $"{s.Key}:{s.Value}"))}" : "";
            book += hero.WarcriesLearned > 0 ? $" warcries {hero.WarcriesLearned}" : "";
            if (hero.AdjacentVisit is { } site) w.Line($"visitor {hero.Id.Value} at {site.Value}");
            w.Line($"{kind} {hero.Id.Value} owner {hero.Owner.Value} at {hero.Position} mp {hero.MovementPoints}/{hero.MaxMovementPoints} mana {hero.Mana} xp {hero.Experience} stats {hero.Attack}/{hero.Defense}/{hero.SpellPower}/{hero.Knowledge} level {hero.Level}{(hero.WitchHutLevel is { } hut ? $" hut {hut}" : "")} skills {hero.Skills} machines {string.Join(',', hero.WarMachines.Order())} artifacts {hero.Artifacts} army {army}{statuses}{book}");
        }

        foreach (var hero in state.RetiredHeroes)
        {
            w.Line($"retired {hero.Id.Value} {hero.Definition} owner {hero.Owner.Value} xp {hero.Experience} level {hero.Level} skills {hero.Skills} artifacts {hero.Artifacts} army {Slots(hero.Army)}");
        }
    }

    /// <summary>
    /// The objects in id order, objects of one id in the list's order: each sorted by its id and its place in the list together, in a pooled
    /// array.
    /// </summary>
    private static void Objects(GameState state, DigestWriter w)
    {
        var objects = state.Objects;
        var order = ArrayPool<long>.Shared.Rent(objects.Count);
        try
        {
            for (var i = 0; i < objects.Count; i++)
            {
                order[i] = ((long)objects[i].Id.Value << 32) | (uint)i;
            }

            Array.Sort(order, 0, objects.Count);
            for (var i = 0; i < objects.Count; i++)
            {
                var mapObject = objects[(int)(order[i] & uint.MaxValue)];
                var visits = mapObject.Visits.IsSpent ? $" visits {mapObject.Visits}" : "";
                var facing = mapObject is Objects.Scenery || mapObject.Orientation.IsNone ? "" : $" facing {mapObject.Orientation}";
                w.Line($"object {mapObject.Id.Value} {mapObject.Definition.Id} at {mapObject.Position} {mapObject.DigestState()}{visits}{facing}");
            }
        }
        finally
        {
            ArrayPool<long>.Shared.Return(order);
        }
    }

    private static void Extras(GameState state, int version, DigestWriter w)
    {
        if (state.DrawnRelics.Count > 0)
        {
            w.Line($"relics drawn {string.Join(',', state.DrawnRelics)}");
        }

        foreach (var (zone, relics) in state.ZoneDrawnRelics.Where(z => z.Value.Count > 0))
        {
            w.Line($"relics drawn zone {zone} {string.Join(',', relics)}");
        }

        foreach (var caravan in state.Caravans)
        {
            w.Line($"caravan {caravan.Id} owner {caravan.Owner.Value} {caravan.Source}->{caravan.Destination} {caravan.Creature}x{caravan.Count} days {caravan.DaysLeft} paid {caravan.Paid}{(caravan.Cargo is { } cargo ? $" cargo {cargo}" : "")}");
            if (version > FifthVersion && caravan.DaysTravelled > 0)
            {
                w.Line($"travelled {caravan.DaysTravelled}");
            }
        }

        // The Grail (ADR-140) only on maps that have one or holes, so older replays keep their digests; a tournament's per zone (ADR-366).
        if (state.Grail.Position is not null || state.Grail.Holes.Count > 0 || state.Grail.Zones.Any())
        {
            w.Line($"grail {state.Grail.Position} found {state.Grail.IsFound} holes {string.Join(',', state.Grail.Holes.OrderBy(h => h.Level).ThenBy(h => h.Y).ThenBy(h => h.X))} puzzle {state.Grail.PuzzleOrigin}");
            foreach (var (zone, site) in state.Grail.Zones)
            {
                w.Line($"grail zone {zone.Value} {site.Position} found {site.IsFound} puzzle {site.PuzzleOrigin}");
            }

            foreach (var (player, pieces) in state.Grail.AllPieces)
            {
                w.Line($"puzzle {player.Value} {string.Join(',', pieces)}");
            }
        }
    }

    private static void Slot(TurnSlot slot, int version, DigestWriter w)
    {
        w.Line($"decision {DecisionText(slot.Decision, version)}");
        if (slot.Battle is { } battle)
        {
            Battle(battle, w);
        }
    }

    private static void Battle(Battles.BattleState battle, DigestWriter w)
    {
        w.Line($"battle {battle.Phase} width {battle.Width} round {battle.Round} active {battle.ActiveUnit?.Id}");
        foreach (var (side, mana) in battle.ManaLeft.OrderBy(m => m.Key))
        {
            w.Line($"mana {side} {mana} cast {battle.CastRounds.GetValueOrDefault(side)}");
        }

        foreach (var unit in battle.Units)
        {
            var spells = unit.Spells.Count == 0 ? "" : $" spells {string.Join(',', unit.Spells.Select(s => $"{s.Spell}:{s.UntilRound}"))}";
            w.Line($"unit {unit.Id} {unit.Side} {unit.Creature.Id} {unit.Count}/{unit.TopHealth} at {unit.Position} shots {unit.ShotsLeft}{spells}");
        }

        foreach (var structure in battle.Siege?.Structures ?? [])
        {
            w.Line($"siege {structure.Id} {structure.Kind} {structure.Health}/{structure.MaxHealth}");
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
            $"MapEventDecision {{ Hero = {e.Hero}, Event = {e.Event}, Text = {e.Text}, Place = {e.Place}, Lines = {string.Join(" | ", e.Lines.Select(l => l.Canonical))}, Answers = {string.Join(" | ", e.Answers)}, Dialogue = {string.Join(" | ", e.Dialogue.Select(l => $"{l.Speaker}: {l.Text}"))} }}",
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
