using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic.AdventureSpells;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Magic;

/// <summary>
/// Adventure spells (ADR-071, ADR-073, ADR-120; [spells.md](../content/spells.md#adventure-spells)): cast from the spell book on the map for the
/// spell's mana and a fixed <see cref="MovementCost"/> movement points; a hero with fewer left cannot cast. All twelve are built, with their
/// ranks (the per-rank numbers are the constants and functions below, not columns of spells.csv): Town Portal, Dimension Door, Fly, View Terrain,
/// Pathfinder's Call, Ashwalk, and the spells that show something (Distant Vision, Detect Magic, Grave Whisper, Ledger of Ages, Veil, Eavesdrop),
/// whose events carry what they show (<see cref="AdventureIntel"/>).
/// </summary>
public static class AdventureMagic
{
    /// <summary>Movement points every adventure spell costs besides its mana (ADR-073, MAG-5).</summary>
    public const int MovementCost = 500;

    public const string TownPortal = "arcana.town-portal";
    public const string Fly = "nature.fly";
    public const string DimensionDoor = "shadow.dimension-door";
    public const string ViewTerrain = "nature.view-terrain";
    public const string PathfindersCall = "nature.pathfinders-call";
    public const string Ashwalk = "chaos.ashwalk";
    public const string DistantVision = "light.distant-vision";
    public const string DetectMagic = "arcana.detect-magic";
    public const string GraveWhisper = "death.grave-whisper";
    public const string LedgerOfAges = "death.ledger-of-ages";
    public const string Veil = "shadow.veil";
    public const string Eavesdrop = "shadow.eavesdrop";

    /// <summary>The radius around the hero in which Grave Whisper III shows the neutral stacks' numbers.</summary>
    public const int GraveWhisperRadius = 10;

    /// <summary>Veil III: the hero is hidden on the map from other players unless one of their heroes is this close (cells, any direction).</summary>
    public const int VeilSightRange = 3;

    /// <summary>Pathfinder's Call III and Ashwalk III add this share of the day's movement allowance, in percent.</summary>
    public const int NativeWalkMovementPercent = 10;

    /// <summary>The adventure spells that can be cast now: those with a handler (<see cref="AdventureSpellHandlers"/>), all of them.</summary>
    public static IReadOnlySet<Common.SpellId> Built { get; } = AdventureSpellHandlers.All.Select(h => h.Spell).ToHashSet();

    private static int AtRank(int rank, int one, int two, int three) => rank >= 3 ? three : rank == 2 ? two : one;

    /// <summary>How far Dimension Door goes in a straight line: 6 cells at rank I (ADR-072), 9 from rank II.</summary>
    public static int DimensionDoorRange(int rank) => AtRank(rank, 6, 9, 9);

    /// <summary>How often a day Dimension Door can be cast: once, twice at rank III.</summary>
    public static int DimensionDoorCasts(int rank) => AtRank(rank, 1, 1, 2);

    /// <summary>View Terrain's radius: 12, 18 from rank II (rank III's "stays explored" is how every rank works, ADR-120).</summary>
    public static int ViewTerrainRadius(int rank) => AtRank(rank, 12, 18, 18);

    /// <summary>Distant Vision's radius: 10, 14 from rank II; rank III also sees under the fog.</summary>
    public static int DistantVisionRadius(int rank) => AtRank(rank, 10, 14, 14);

    /// <summary>Detect Magic's radius: 10, 15 from rank II; rank III also shows creature banks' rewards.</summary>
    public static int DetectMagicRadius(int rank) => AtRank(rank, 10, 15, 15);

    /// <summary>What Grave Whisper adds to the Necromancy share, in percent: 10, 15 from rank II.</summary>
    public static int GraveWhisperPercent(int rank) => AtRank(rank, 10, 15, 15);

    /// <summary>The rank the hero casts the spell at (1–3); 1 when it does not know it.</summary>
    public static int RankOf(GameState state, Hero hero, Common.SpellId spell) =>
        Math.Max(1, MagicRules.Known(hero, state.Spells).Where(k => k.Spell.Id == spell).Select(k => k.Rank).DefaultIfEmpty(1).Max());

    /// <summary>
    /// Whether the cast needs a cell picked on the map: Dimension Door (the tile), Distant Vision (the cell looked at), Eavesdrop (a cell of the
    /// town) and Town Portal from rank II (a cell of the own town to go to; without one it takes the nearest).
    /// </summary>
    public static bool NeedsTarget(GameState state, Hero hero, Common.SpellId spell) => AdventureSpellHandlers.Find(spell)?.NeedsTarget(state, hero) ?? false;

    /// <summary>The terrains a spell makes native for the rest of the day at rank I (Pathfinder's Call: forest floor, grass, swamp; Ashwalk: lava, wasteland, cursed lands).</summary>
    public static IReadOnlySet<TerrainType> NativeTerrains(Common.SpellId spell) =>
        AdventureSpellHandlers.Find(spell) is NativeWalkHandler walk ? new HashSet<TerrainType>(walk.Terrains) : new HashSet<TerrainType>();

    /// <summary>The terrains the spell makes native at <paramref name="rank"/>: its three at rank I, every terrain from rank II.</summary>
    public static IReadOnlySet<TerrainType> NativeTerrains(Common.SpellId spell, int rank) =>
        rank >= 2 ? Enum.GetValues<TerrainType>().ToHashSet() : NativeTerrains(spell);

    /// <summary>A terrain set as a status value: one bit per <see cref="TerrainType"/>.</summary>
    public static int TerrainMask(IEnumerable<TerrainType> terrains) => terrains.Aggregate(0, (mask, t) => mask | (1 << (int)t));

    /// <summary>Whether a status makes <paramref name="terrain"/> native to the hero's army (Pathfinder's Call, Ashwalk).</summary>
    public static bool MakesNative(Hero hero, TerrainType terrain) =>
        hero.Statuses.Any(s => s.Kind == HeroStatusKind.NativeTerrain && (s.Value & (1 << (int)terrain)) != 0);

    /// <summary>The rank of the Veil on the hero, 0 without one.</summary>
    public static int VeilRank(Hero hero) => hero.Statuses.Where(s => s.Kind == HeroStatusKind.Veil).Select(s => s.Value).DefaultIfEmpty(0).Max();

    /// <summary>
    /// Veil III: whether the hero is hidden on the map from <paramref name="viewer"/>, another player none of whose heroes is within
    /// <see cref="VeilSightRange"/> cells of it (<see cref="GameState.CanSee"/> asks).
    /// </summary>
    public static bool HidesFrom(GameState state, Hero hero, PlayerId viewer) => VeilConcealsAt(state, hero, viewer, hero.Position);

    // On a queued walk the rider's current position may be several steps past this tile.
    internal static bool VeilConcealsAt(GameState state, Hero hero, PlayerId viewer, MapPosition at) =>
        hero.Owner != viewer && VeilRank(hero) >= 3
        && !state.HeroesOf(viewer).Any(h => h.Position.Level == at.Level
            && Math.Max(Math.Abs(h.Position.X - at.X), Math.Abs(h.Position.Y - at.Y)) <= VeilSightRange);

    /// <summary>
    /// What Grave Whisper adds to the hero's Necromancy share now, in percent (0 without it). Necromancy reads it with the hero's other points;
    /// the status ends when the hero raises undead, or when the week ends.
    /// </summary>
    public static int NecromancyPercent(Hero hero) => hero.StatusTotal(HeroStatusKind.Necromancy);

    /// <summary>Whether Ledger of Ages III is still open on the hero (a week): the ledger can be read again at no cost.</summary>
    public static bool ReadsLedger(Hero hero) => hero.Statuses.Any(s => s.Source == LedgerOfAges && s.Kind == HeroStatusKind.Cast);

    /// <summary>The town Eavesdrop III still listens to for the hero (a week), if any.</summary>
    public static MapObjectId? ListensTo(Hero hero) =>
        hero.Statuses.FirstOrDefault(s => s.Source == Eavesdrop && s.Kind == HeroStatusKind.Cast) is { } status ? new MapObjectId(status.Value) : null;

    /// <summary>
    /// Town Portal's town at rank I: the nearest own town whose entrance is free (the same level first, then by the distance in tiles, then by id);
    /// null when there is none other than where the hero stands.
    /// </summary>
    public static Town? PortalTown(GameState state, Hero hero) =>
        state.ObjectsOf<Town>()
            .Where(t => PortalOpen(state, hero, t))
            .OrderBy(t => t.VisitPosition.Level != hero.Position.Level)
            .ThenBy(t => Math.Max(Math.Abs(t.VisitPosition.X - hero.Position.X), Math.Abs(t.VisitPosition.Y - hero.Position.Y)))
            .ThenBy(t => t.Id.Value)
            .FirstOrDefault();

    /// <summary>
    /// The town a Town Portal aimed at <paramref name="target"/> goes to: the nearest without a target; from rank II the own town the cell belongs
    /// to (null when it is not an own town with a free entrance).
    /// </summary>
    public static Town? PortalTown(GameState state, Hero hero, MapPosition? target) =>
        target is not { } cell ? PortalTown(state, hero)
        : AdventureIntel.TownAt(state, cell) is { } town && PortalOpen(state, hero, town) ? town : null;

    private static bool PortalOpen(GameState state, Hero hero, Town town) =>
        town.Owner == hero.Owner && town.VisitPosition != hero.Position && state.HeroAt(town.VisitPosition) is null
        && TournamentRules.Reaches(state, hero.Owner, town.VisitPosition);

    /// <summary>The adventure spells the hero could cast (it knows them, from its book or its artifacts, and they are built), whether or not it can pay now.</summary>
    public static IEnumerable<SpellDefinition> Known(GameState state, Hero hero) =>
        MagicRules.Known(hero, state.Spells).Select(k => k.Spell).Where(s => s.IsAdventure && Built.Contains(s.Id))
            .OrderBy(s => s.Level).ThenBy(s => s.Id);

    /// <summary>What casting the spell costs the hero in mana (its attunement lowers it, <see cref="ManaRules.SpellCost"/>).</summary>
    public static int Cost(GameState state, Hero hero, Common.SpellId spell) => ManaRules.SpellCost(hero, state.Spells.Get(spell).Mana);

    /// <summary>
    /// Why the hero cannot cast the adventure spell now (aimed at <paramref name="target"/>), or null: a spell book that holds it, a built
    /// adventure spell, its mana, 500 movement points; then each spell's own conditions (the aim is not checked when <paramref name="aimed"/> is
    /// false: the cell is still to be picked). Dimension Door: once a day (twice at rank III), up to 6 tiles (9 from rank II) in a straight line
    /// on the same level to an explored, free, passable and unguarded tile. Town Portal: an own town with a free entrance (at rank I only the
    /// nearest). Distant Vision: a cell in sight. Eavesdrop: a town of another player, not an ally, or a neutral one, in sight (rank I) or
    /// explored (from rank II). In a tournament no spell is aimed outside the player's own zone, and Town Portal goes only to towns inside it
    /// (ADR-366, <see cref="TournamentRules.Reaches"/>).
    /// </summary>
    public static KeyedLine? Refusal(GameState state, Hero hero, Common.SpellId spell, MapPosition? target, bool aimed = true)
    {
        if (!hero.HasSpellBook)
        {
            return KeyedLine.Of("refusal.spell.no-book", ("hero", hero.Name));
        }

        if (!state.Spells.TryGet(spell, out var definition) || MagicRules.Known(hero, state.Spells).All(k => k.Spell.Id != spell))
        {
            return KeyedLine.Of("refusal.spell.unknown", ("hero", hero.Name));
        }

        if (!definition.IsAdventure || !Built.Contains(spell))
        {
            return KeyedLine.Of(definition.IsAdventure ? Texts.Key("refusal.spell.not-on-the-map-yet")
                : Texts.Key("refusal.spell.not-on-the-map"), ("spell", definition.Name));
        }

        if (hero.Mana < Cost(state, hero, spell))
        {
            return KeyedLine.Of("refusal.cast.no-mana", ("spell", definition.Name));
        }

        if (hero.MovementPoints < MovementCost)
        {
            return KeyedLine.Of("refusal.spell.movement", ("spell", definition.Name), ("points", MovementCost));
        }

        if (aimed && target is { } cell && state.Map.Contains(cell) && !TournamentRules.Reaches(state, hero.Owner, cell))
        {
            return OutsideZoneRefusal;
        }

        return AdventureSpellHandlers.For(spell).Refusal(state, hero, RankOf(state, hero, spell), target, aimed);
    }

    /// <summary>Why a spell aimed outside a tournament player's zone is refused.</summary>
    public static KeyedLine OutsideZoneRefusal { get; } = KeyedLine.Of("refusal.spell.tournament-zone");

    /// <summary>The town an aimed Eavesdrop listens to, or null.</summary>
    public static Town? EavesdropTown(GameState state, MapPosition? target) => target is { } cell ? AdventureIntel.TownAt(state, cell) : null;
}

/// <summary>
/// Casts adventure spells (ADR-120): validates, pays the mana and the movement points, then does what the spell does at the hero's rank and
/// publishes it. It also ends Grave Whisper once the hero has raised undead (<see cref="UndeadRaised"/>).
/// </summary>
internal sealed class AdventureMagicService(GameState state, IEventPublisher events, Visibility.IFogRevealer fog, TownVisitService towns) : IEventHandler<UndeadRaised>
{
    /// <summary>Subscribes to raised undead (Grave Whisper is used up).</summary>
    internal void SubscribeTo(IEventSubscriber bus) => bus.Subscribe<UndeadRaised>(this);

    internal void Cast(PlayerId player, HeroId heroId, Common.SpellId spell, MapPosition? target)
    {
        var hero = (state.MapHero(heroId) is { } own && own.Owner == player ? own
            : null) ?? throw new CommandRefusedException(KeyedLine.Of("refusal.hero-not-own-on-map", ("hero", heroId)));
        CommandGuard.Refuse(AdventureMagic.Refusal(state, hero, spell, target));

        var rank = AdventureMagic.RankOf(state, hero, spell);
        var cost = AdventureMagic.Cost(state, hero, spell);
        hero.Mana -= cost;

        // Town Portal below rank III ends the day's movement (rank III: "costs no movement points beyond the 500", proposal).
        hero.MovementPoints = spell == AdventureMagic.TownPortal && rank < 3 ? 0 : hero.MovementPoints - AdventureMagic.MovementCost;
        events.Publish(new AdventureSpellCast(hero.Id, spell, target, cost, hero.Mana, hero.MovementPoints));
        AdventureSpellHandlers.For(spell).Cast(new AdventureCast(state, events, fog, towns, hero, spell, rank, target));
    }

    /// <summary>Grave Whisper is used up by the victory that raised undead.</summary>
    public void Handle(UndeadRaised @event)
    {
        var hero = state.FindHero(@event.Hero);
        if (hero?.RemoveStatuses(AdventureMagic.GraveWhisper, HeroStatusKind.Necromancy) is { Count: > 0 } ended)
        {
            events.Publish(new HeroStatusesExpired(hero.Id, ended));
        }
    }
}
