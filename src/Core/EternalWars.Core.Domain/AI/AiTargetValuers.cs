using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.AI;

/// <summary>
/// A place worth going to (<see cref="TargetValuer"/>). <see cref="Opponent"/> is who has to be beaten there, if anyone; <see cref="Siege"/> the
/// walls it holds (ADR-106); <see cref="Later"/> a target an arena map's preparation day leaves for later.
/// </summary>
internal readonly record struct AiTarget(
    MapPosition Position, double Value, Army? Opponent = null, int OpponentAttack = 0, int OpponentDefense = 0, double MaxLoss = 0.5,
    SiegeSpec? Siege = null, bool Later = false);

/// <summary>
/// What a map object of one kind is worth to a hero as a place to go (<see cref="AiTargetValuers"/>): a target, or null when it is not worth
/// the trip now. It asks the list's <see cref="TargetScan"/> for what every kind shares (the plausibility filter, the tile's guards, a target
/// behind them) instead of working it out again.
/// </summary>
internal interface IAiTargetValuer
{
    /// <summary>The instance type of the kinds it values (<see cref="MapObjectKinds"/>).</summary>
    Type ObjectType { get; }

    /// <summary>The object as a target for the list's hero, or null. <paramref name="visit"/> is its visit tile, explored by the hero's owner.</summary>
    AiTarget? Value(TargetScan scan, MapObject mapObject, MapPosition visit);
}

/// <summary>A valuer of the objects of type <typeparamref name="T"/>.</summary>
internal abstract class AiTargetValuer<T> : IAiTargetValuer
    where T : MapObject
{
    public Type ObjectType => typeof(T);

    public AiTarget? Value(TargetScan scan, MapObject mapObject, MapPosition visit) => Value(scan, (T)mapObject, visit);

    protected abstract AiTarget? Value(TargetScan scan, T mapObject, MapPosition visit);
}

/// <summary>
/// The adventure AI's target valuers, one per map object kind (ADR-166 left the AI's target switch closed; ADR-449 reopened it): every kind is
/// listed once, with its valuer or as passed over (no target: used from a panel, walked through, or nothing the AI goes for yet). A kind left
/// out is passed over too, the safe default, but <c>AiTargetValuersTests</c> fails until it is listed. The valuers are stateless; what a list
/// shares lives in its <see cref="TargetScan"/>.
/// </summary>
internal static partial class AiTargetValuers
{
    /// <summary>The Seer's Hut's and the Quest Guard's (declared before the table, which uses it).</summary>
    private static readonly IAiTargetValuer QuestValuer = new QuestSiteValuer();

    private static readonly (MapObjectKind Kind, IAiTargetValuer? Valuer)[] Entries =
    [
        (MapObjectKind.ResourcePile, new PileValuer()),
        (MapObjectKind.Mine, new MineValuer()),
        (MapObjectKind.TreasureChest, new ChestValuer()),
        (MapObjectKind.TwoWayGate, null), // walked through (RouteRules); the explorer follows it
        (MapObjectKind.OneWayGateEntrance, null),
        (MapObjectKind.OneWayGateExit, null),
        (MapObjectKind.Monster, new MonsterValuer()),
        (MapObjectKind.Town, new TownValuer()),
        (MapObjectKind.Artifact, new ArtifactValuer()),
        (MapObjectKind.Dwelling, new DwellingValuer()),
        (MapObjectKind.Marketplace, null), // used from a panel (TownManager trades)
        (MapObjectKind.ResourceProvider, new ProviderValuer()),
        (MapObjectKind.Loot, new LootValuer()),
        (MapObjectKind.Buff, new BuffValuer()),
        (MapObjectKind.Training, new TrainingValuer()),
        (MapObjectKind.Sign, null),
        (MapObjectKind.Observatory, new ObservatoryValuer()),
        (MapObjectKind.HillFort, new HillFortValuer()),
        (MapObjectKind.TownGate, new TownGateValuer()),
        (MapObjectKind.WarMachineFactory, new FactoryValuer()),
        (MapObjectKind.Prison, new PrisonValuer()),
        (MapObjectKind.CreatureBank, new BankValuer()),
        (MapObjectKind.DenOfThieves, null),
        (MapObjectKind.Sanctuary, null),
        (MapObjectKind.Scenery, null),
        (MapObjectKind.Cartographer, null),
        (MapObjectKind.ArtifactMerchant, null),
        (MapObjectKind.RefugeeCamp, null),
        (MapObjectKind.SacrificialAltar, null),
        (MapObjectKind.Sphinx, null),
        (MapObjectKind.WitchHut, null),
        (MapObjectKind.Shrine, new ShrineValuer()),
        (MapObjectKind.Deposit, new DepositValuer()),
        (MapObjectKind.MagiWindow, null),
        (MapObjectKind.MagiEye, null),
        (MapObjectKind.KeymasterTent, new KeymasterValuer()),
        (MapObjectKind.BorderPost, null), // walked through with the key (RouteRules)
        (MapObjectKind.MapTavern, null),
        (MapObjectKind.Garrison, new GarrisonValuer()),
        (MapObjectKind.AstrologersTower, null),
        (MapObjectKind.PandorasBox, new BoxValuer()),
        (MapObjectKind.SeerHut, QuestValuer),
        (MapObjectKind.QuestGuard, QuestValuer),
        (MapObjectKind.QuestGate, null), // walked through once its quest is met (RouteRules), never worth a trip of its own (EVT-6)
        (MapObjectKind.SkillSchool, new SchoolValuer()),
        (MapObjectKind.Obelisk, new ObeliskValuer()),
        (MapObjectKind.CombatPlace, null),
    ];

    /// <summary>The valuers by kind, as an array indexed by the kind's number.</summary>
    private static readonly IAiTargetValuer?[] ByKind = Index();

    /// <summary>Every kind listed, with its valuer or null (passed over), in the table's order (for the tests).</summary>
    public static IReadOnlyList<(MapObjectKind Kind, IAiTargetValuer? Valuer)> All => Entries;

    /// <summary>The valuer of <paramref name="kind"/>, or null when the AI passes such objects over.</summary>
    public static IAiTargetValuer? For(MapObjectKind kind) => (uint)kind < (uint)ByKind.Length ? ByKind[(int)kind] : null;

    private static IAiTargetValuer?[] Index()
    {
        var byKind = new IAiTargetValuer?[Enum.GetValues<MapObjectKind>().Max(k => (int)k) + 1];
        foreach (var (kind, valuer) in Entries)
        {
            byKind[(int)kind] = valuer;
        }

        return byKind;
    }
}
