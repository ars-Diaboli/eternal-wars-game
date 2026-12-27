using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// The registry of map object kinds (ADR-166): which <see cref="MapObject"/> subclass holds each <see cref="MapObjectKind"/> and how a fresh one is
/// made. Every other table keyed by kind (the map format's codecs, the visit rules) is checked against it by tests, so a new kind is one
/// registration here plus the places those tests name.
/// </summary>
public static class MapObjectKinds
{
    /// <summary>Placement and removal policies that depend on the kind, alongside its footprint.</summary>
    public enum SiteRole { Ordinary, Fixed, Gate, Border, Removable }

    /// <summary>The only allowed overlap is a neutral stack on the visit cell of a resource site (ADR-599).</summary>
    public enum EntranceRole { Exclusive, ResourceSite, Guard }

    /// <summary>
    /// A kind, its instance type, a factory for an instance with default per-instance values, and whether stepping onto its entrance ends a route
    /// (<see cref="EndsRoute"/>).
    /// </summary>
    public sealed record Entry(MapObjectKind Kind, Type Type, Func<MapObjectId, MapObjectDefinition, MapPosition, MapObject> Create,
        bool EndsRoute = true, EntranceRole Entrance = EntranceRole.Exclusive, bool Pickup = false, SiteRole Role = SiteRole.Ordinary);

    private static readonly Dictionary<MapObjectKind, Entry> Entries = new Entry[]
    {
        Of(MapObjectKind.ResourcePile, (id, d, p) => new ResourcePile(id, d, p), pickup: true),
        Of(MapObjectKind.Mine, (id, d, p) => new Mine(id, d, p), endsRoute: false, entrance: EntranceRole.ResourceSite),
        Of(MapObjectKind.TreasureChest, (id, d, p) => new TreasureChest(id, d, p), pickup: true),
        Of(MapObjectKind.TwoWayGate, (id, d, p) => new TwoWayGate(id, d, p)),
        Of(MapObjectKind.OneWayGateEntrance, (id, d, p) => new OneWayGateEntrance(id, d, p)),
        Of(MapObjectKind.OneWayGateExit, (id, d, p) => new OneWayGateExit(id, d, p), endsRoute: false),
        Of(MapObjectKind.Monster, (id, d, p) => new MonsterGuard(id, d, p), entrance: EntranceRole.Guard),
        Of(MapObjectKind.Town, (id, d, p) => new Towns.Town(id, d, p)),
        Of(MapObjectKind.Artifact, (id, d, p) => new ArtifactPickup(id, d, p), pickup: true),
        Of(MapObjectKind.Dwelling, (id, d, p) => new CreatureDwelling(id, d, p), role: SiteRole.Fixed),
        Of(MapObjectKind.Marketplace, (id, d, p) => new Marketplace(id, d, p)),
        Of(MapObjectKind.ResourceProvider, (id, d, p) => new ResourceProvider(id, d, p)),
        Of(MapObjectKind.Loot, (id, d, p) => new LootSite(id, d, p), pickup: true),
        Of(MapObjectKind.Buff, (id, d, p) => new BuffSite(id, d, p)),
        Of(MapObjectKind.Training, (id, d, p) => new TrainingSite(id, d, p)),
        Of(MapObjectKind.Sign, (id, d, p) => new SignPost(id, d, p)),
        Of(MapObjectKind.Observatory, (id, d, p) => new Observatory(id, d, p)),
        Of(MapObjectKind.HillFort, (id, d, p) => new HillFort(id, d, p)),
        Of(MapObjectKind.TownGate, (id, d, p) => new TownGate(id, d, p)),
        Of(MapObjectKind.WarMachineFactory, (id, d, p) => new WarMachineFactory(id, d, p)),
        Of(MapObjectKind.Prison, (id, d, p) => new Prison(id, d, p), role: SiteRole.Removable),
        Of(MapObjectKind.CreatureBank, (id, d, p) => new CreatureBank(id, d, p)),
        Of(MapObjectKind.DenOfThieves, (id, d, p) => new DenOfThieves(id, d, p)),
        Of(MapObjectKind.AstrologersTower, (id, d, p) => new AstrologersTower(id, d, p)),
        Of(MapObjectKind.Sanctuary, (id, d, p) => new Sanctuary(id, d, p)),
        Of(MapObjectKind.Scenery, (id, d, p) => new Scenery(id, d, p)),
        Of(MapObjectKind.Cartographer, (id, d, p) => new Cartographer(id, d, p)),
        Of(MapObjectKind.ArtifactMerchant, (id, d, p) => new ArtifactMerchant(id, d, p)),
        Of(MapObjectKind.RefugeeCamp, (id, d, p) => new RefugeeCamp(id, d, p)),
        Of(MapObjectKind.SacrificialAltar, (id, d, p) => new SacrificialAltar(id, d, p)),
        Of(MapObjectKind.Sphinx, (id, d, p) => new Sphinx(id, d, p)),
        Of(MapObjectKind.WitchHut, (id, d, p) => new WitchHut(id, d, p)),
        Of(MapObjectKind.Shrine, (id, d, p) => new Shrine(id, d, p)),
        Of(MapObjectKind.SkillSchool, (id, d, p) => new SkillSchool(id, d, p)),
        Of(MapObjectKind.Obelisk, (id, d, p) => new Obelisk(id, d, p)),
        Of(MapObjectKind.CombatPlace, (id, d, p) => new CombatPlace(id, d, p), endsRoute: false, role: SiteRole.Fixed),
        Of(MapObjectKind.Deposit, (id, d, p) => new Deposit(id, d, p), endsRoute: false, entrance: EntranceRole.ResourceSite),
        Of(MapObjectKind.MagiWindow, (id, d, p) => new MagiWindow(id, d, p)),
        Of(MapObjectKind.MagiEye, (id, d, p) => new MagiEye(id, d, p), endsRoute: false),
        Of(MapObjectKind.KeymasterTent, (id, d, p) => new KeymasterTent(id, d, p)),
        Of(MapObjectKind.BorderPost, (id, d, p) => new BorderPost(id, d, p), endsRoute: false, role: SiteRole.Border),
        Of(MapObjectKind.MapTavern, (id, d, p) => new MapTavern(id, d, p)),
        Of(MapObjectKind.Garrison, (id, d, p) => new MapGarrison(id, d, p)),
    }.Concat(QuestAndBoxSites()).ToDictionary(e => e.Kind);

    private static Entry[] QuestAndBoxSites() =>
    [
        Of(MapObjectKind.PandorasBox, (id, d, p) => new PandorasBox(id, d, p), role: SiteRole.Removable),
        Of(MapObjectKind.SeerHut, (id, d, p) => new QuestSite(id, d, p)),
        Of(MapObjectKind.QuestGuard, (id, d, p) => new QuestSite(id, d, p), role: SiteRole.Removable),
        Of(MapObjectKind.QuestGate, (id, d, p) => new QuestSite(id, d, p), endsRoute: false, role: SiteRole.Gate),
    ];

    /// <summary>Every kind, in <see cref="MapObjectKind"/> order.</summary>
    public static IReadOnlyList<Entry> All { get; } = [.. Entries.Values.OrderBy(e => e.Kind)];

    /// <summary>Every instance type (several kinds may share one: the quest objects).</summary>
    public static IReadOnlyList<Type> Types { get; } = [.. All.Select(e => e.Type).Distinct()];

    /// <summary><see cref="Entry.EndsRoute"/> by kind, read on every entrance a route steps onto.</summary>
    private static readonly bool[] RouteEnds = RouteEndsByKind();

    public static Entry Get(MapObjectKind kind) =>
        Entries.TryGetValue(kind, out var entry) ? entry : throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unregistered map object kind.");

    /// <summary>
    /// Whether stepping onto the entrance of an object of <paramref name="kind"/> ends a route (ADR-013: visiting is mandatory). What a visit
    /// does nothing to stop can be walked through: a one-way gate's exit, an Eye of the Magi, a border post (its key holders), an arena's combat
    /// place, a Quest Gate (those who meet its quest). Of the kind alone, so a route reads it of a remembered object too (ADR-542).
    /// </summary>
    public static bool EndsRoute(MapObjectKind kind) => (uint)kind < (uint)RouteEnds.Length ? RouteEnds[(int)kind] : Get(kind).EndsRoute;

    private static bool[] RouteEndsByKind()
    {
        var ends = new bool[All.Max(e => (int)e.Kind) + 1];
        Array.Fill(ends, true);
        foreach (var entry in All)
        {
            ends[(int)entry.Kind] = entry.EndsRoute;
        }

        return ends;
    }

    private static Entry Of<T>(MapObjectKind kind, Func<MapObjectId, MapObjectDefinition, MapPosition, T> create,
        bool endsRoute = true, EntranceRole entrance = EntranceRole.Exclusive, bool pickup = false, SiteRole role = SiteRole.Ordinary)
        where T : MapObject => new(kind, typeof(T), create, endsRoute, entrance, pickup, role);
}
