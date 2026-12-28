using EternalWars.Core.Domain.Economy;

namespace EternalWars.Core.Domain.Objects;

public enum SceneryTreatment
{
    None,
    Wood,
    Tussock,
}

public enum MapObjectKind
{
    ResourcePile,
    Mine,
    TreasureChest,

    /// <summary>Linked pair; either end leads to the other (subterranean gate, two-way monolith).</summary>
    TwoWayGate,

    /// <summary>Leads to exactly one <see cref="OneWayGateExit"/>.</summary>
    OneWayGateEntrance,

    /// <summary>Landing spot of one-way gates; visiting it does nothing.</summary>
    OneWayGateExit,

    /// <summary>A neutral creature stack guarding its surroundings (<see cref="MonsterGuard"/>).</summary>
    Monster,

    /// <summary>A town of the type in <see cref="MapObjectDefinition.Town"/> (<see cref="Towns.Town"/>).</summary>
    Town,

    /// <summary>An artifact lying on the map (<see cref="ArtifactPickup"/>, ADR-061).</summary>
    Artifact,

    /// <summary>A dwelling of one creature line on the adventure map (<see cref="CreatureDwelling"/>, ADR-054).</summary>
    Dwelling,

    /// <summary>A marketplace on the adventure map (<see cref="Marketplace"/>, ADR-067): a visiting hero opens trading at a fixed rate.</summary>
    Marketplace,

    /// <summary>A building that hands out resources once a week (<see cref="ResourceProvider"/>, ADR-068): Water Wheel, Warehouses, Windmill, Mystical Garden.</summary>
    ResourceProvider,

    /// <summary>One-time loot (<see cref="LootSite"/>, ADR-068): Campfire, Supply Crates, Traveler's Wagon, Corpse, Lean To, Warrior's Tomb.</summary>
    Loot,

    /// <summary>A temporary buff (<see cref="BuffSite"/>, ADR-068): Faerie Ring, Fountain of Youth, Temple, Mineral Spring, Stables, Magic Well.</summary>
    Buff,

    /// <summary>A permanent power-up (<see cref="TrainingSite"/>, ADR-068): Learning Stone, Gazebo, Library, Tree of Knowledge, Arena, Colosseum.</summary>
    Training,

    /// <summary>A sign post with a map author's message (<see cref="SignPost"/>, ADR-068).</summary>
    Sign,

    /// <summary>Reveals the terrain around it (<see cref="Objects.Observatory"/>, ADR-068).</summary>
    Observatory,

    /// <summary>Upgrades tier 1–3 stacks for 150 % (<see cref="Objects.HillFort"/>, ADR-068).</summary>
    HillFort,

    /// <summary>Moves the visitor to one of its owner's towns (<see cref="Objects.TownGate"/>, ADR-068).</summary>
    TownGate,

    /// <summary>Sells war machines (<see cref="Objects.WarMachineFactory"/>, ADR-068).</summary>
    WarMachineFactory,

    /// <summary>Frees a hero for the visitor's player (<see cref="Objects.Prison"/>, ADR-068).</summary>
    Prison,

    /// <summary>A guard that always fights and a reward for beating it (<see cref="Objects.CreatureBank"/>, ADR-068).</summary>
    CreatureBank,

    /// <summary>Shows the whole Thieves' Guild table to the visitor (<see cref="Objects.DenOfThieves"/>, ADR-079).</summary>
    DenOfThieves,

    /// <summary>A hero standing in it cannot be attacked (<see cref="Objects.Sanctuary"/>, ADR-079).</summary>
    Sanctuary,

    /// <summary>Rocks, trees, ponds, ruins, walls…: blocks and decorates, nothing else (<see cref="Objects.Scenery"/>, <c>scenery.csv</c>; ADR-079).</summary>
    Scenery,

    /// <summary>Sells the map of a level (<see cref="Objects.Cartographer"/>, ADR-079).</summary>
    Cartographer,

    /// <summary>Sells seven artifacts, restocked monthly (<see cref="Objects.ArtifactMerchant"/>, ADR-079).</summary>
    ArtifactMerchant,

    /// <summary>A weekly creature to buy (<see cref="Objects.RefugeeCamp"/>, ADR-079).</summary>
    RefugeeCamp,

    /// <summary>Creatures or artifacts for experience (<see cref="Objects.SacrificialAltar"/>, ADR-079).</summary>
    SacrificialAltar,

    /// <summary>A riddle, once per hero (<see cref="Objects.Sphinx"/>, ADR-079).</summary>
    Sphinx,

    /// <summary>One of two skills, once per hero level (<see cref="Objects.WitchHut"/>, ADR-079).</summary>
    WitchHut,

    /// <summary>Teaches one spell or the warcries through its level (<see cref="Objects.Shrine"/>, ADR-120).</summary>
    Shrine,

    /// <summary>Becomes a mine for whoever pays (<see cref="Objects.Deposit"/>, ADR-070).</summary>
    Deposit,

    /// <summary>Reveals the land around the Eyes of its colour (<see cref="Objects.MagiWindow"/>, ADR-070).</summary>
    MagiWindow,

    /// <summary>What a Window of the Magi shows (<see cref="Objects.MagiEye"/>, ADR-070).</summary>
    MagiEye,

    /// <summary>Gives the key of its colour (<see cref="Objects.KeymasterTent"/>, ADR-071).</summary>
    KeymasterTent,

    /// <summary>A border guard or gate only key holders pass (<see cref="Objects.BorderPost"/>, ADR-071).</summary>
    BorderPost,

    /// <summary>Hires heroes from a weekly pool shared by all players (<see cref="Objects.MapTavern"/>, ADR-070, ADR-071).</summary>
    MapTavern,

    /// <summary>A flagged pass with troops inside (<see cref="Objects.MapGarrison"/>, ADR-070).</summary>
    Garrison,

    /// <summary>Tells next week's event (<see cref="Objects.AstrologersTower"/>, ADR-077, MAP-32).</summary>
    AstrologersTower,

    /// <summary>The map author's contents, opened once, maybe behind a guard (<see cref="Objects.PandorasBox"/>, ADR-100, MAP-35).</summary>
    PandorasBox,

    /// <summary>A quest's stages one after another, each with its reward (<see cref="Objects.QuestSite"/>, ADR-115, EVT-5).</summary>
    SeerHut,

    /// <summary>A barrier that leaves once its quest is done (<see cref="Objects.QuestSite"/>, EVT-5).</summary>
    QuestGuard,

    /// <summary>A barrier that lets through the heroes meeting its quest (<see cref="Objects.QuestSite"/>, EVT-5).</summary>
    QuestGate,

    /// <summary>Lessons for gold and rare resources: a University's magic schools or a War Academy's general groups (<see cref="Objects.SkillSchool"/>, ADR-139).</summary>
    SkillSchool,

    /// <summary>Shows the visiting hero's player a share of the puzzle map around the buried Grail (<see cref="Objects.Obelisk"/>, ADR-140).</summary>
    Obelisk,

    /// <summary>
    /// Where an arena map's champions meet on day 2, beside the blocked marker.
    /// </summary>
    CombatPlace,
}

/// <summary>
/// Static, data-driven description of a kind of map object ("Gold mine", "Lumber pile").
/// <see cref="Kind"/> selects the behaviour; the other properties parameterise it.
/// Instances on a map are <see cref="MapObject"/>s.
/// </summary>
public sealed record MapObjectDefinition(string Id, string Name, MapObjectKind Kind, Footprint Footprint)
{
    /// <summary>Entrance and free cells both count when deciding whether the facing changes the footprint.</summary>
    public bool CanMirror => !Footprint.HasVisit ||
        (Role != MapObjectKinds.SiteRole.Fixed && Footprint.Rows.Any(row => !row.SequenceEqual(row.Reverse())));

    private MapObjectKinds.SiteRole Role => MapObjectKinds.Get(Kind).Role;

    public bool CanRotate => !Footprint.HasVisit ||
        ((Role == MapObjectKinds.SiteRole.Gate || (Role == MapObjectKinds.SiteRole.Border && Stays)) &&
        Footprint.Rows is ["BVB"]);

    public bool Allows(Orientation orientation) => orientation.IsNone || !Footprint.HasVisit ||
        (orientation.Mirrored ? orientation.Turns == 0 && CanMirror : orientation.Turns == 1 && CanRotate);

    public bool IsMineSite => MapObjectKinds.Get(Kind).Entrance == MapObjectKinds.EntranceRole.ResourceSite;

    /// <summary>After a successful interaction this object no longer divides a region.</summary>
    public bool IsRemovable => IsPickup || Role == MapObjectKinds.SiteRole.Removable ||
        (Role == MapObjectKinds.SiteRole.Border && !Stays);

    internal bool IsPickup => MapObjectKinds.Get(Kind).Pickup && (Loot is not { } rule || LootRules.Vanishes(rule));

    public SceneryTreatment Dressing { get; init; }

    /// <summary>Resource of piles, mines and warehouses.</summary>
    public ResourceType? Resource { get; init; }

    /// <summary>Daily production of mines.</summary>
    public int DailyYield { get; init; }

    /// <summary>Town type of towns (<see cref="Towns.TownIds"/>).</summary>
    public Common.TownTypeId? Town { get; init; }

    /// <summary>Tier an artifact pickup rolls its artifact from when the map leaves it open.</summary>
    public Artifacts.ArtifactTier? ArtifactTier { get; init; }

    /// <summary>How often a visit gives the object's reward (ADR-068); resource providers store their output instead (ADR-079).</summary>
    public VisitScope VisitScope { get; init; }

    /// <summary>What a resource provider gives (ADR-068).</summary>
    public ProviderRule? Provider { get; init; }

    /// <summary>How much of <see cref="Resource"/> a warehouse gives, or the level a shrine teaches.</summary>
    public int Amount { get; init; }

    /// <summary>What a loot site gives (ADR-068).</summary>
    public LootRule? Loot { get; init; }

    /// <summary>An abandoned mine's normal mine (definition id): what it turns into once its guard is beaten (ADR-068).</summary>
    public string? Becomes { get; init; }

    /// <summary>The creature that guards every instance unless the map sets a guard (abandoned mines: Troglodytes).</summary>
    public string? GuardCreature { get; init; }

    /// <summary>The range the guard count is rolled from when the game starts.</summary>
    public int GuardMin { get; init; }

    public int GuardMax { get; init; }

    /// <summary>Fights at this object take place on this terrain, whatever the map's (abandoned gold and ore mines: subterranean).</summary>
    public Map.TerrainType? BattleTerrain { get; init; }

    /// <summary>Which bank a creature bank is (ADR-068).</summary>
    public BankRule? Bank { get; init; }

    /// <summary>What a buff site gives (ADR-068).</summary>
    public BuffRule? Buff { get; init; }

    /// <summary>What a training site gives (ADR-068).</summary>
    public TrainingRule? Training { get; init; }

    /// <summary>The level a cartographer sells the map of: 0 the surface, 1 the underground (ADR-079, MAP-31).</summary>
    public int RevealsLevel { get; init; }

    /// <summary>What a deposit costs to turn into its mine (ADR-070).</summary>
    public ResourceSet Price { get; init; }

    /// <summary>The colour of Magi windows and eyes, keymaster tents and border posts (ADR-070, ADR-071).</summary>
    public ObjectColour? Colour { get; init; }

    /// <summary>A border post that stays after a key holder passes: a gate, not a guard (ADR-071).</summary>
    public bool Stays { get; init; }

    /// <summary>The terrains the generator puts this scenery on (ADR-079, MAP-25).</summary>
    public IReadOnlyList<Map.TerrainType> Terrains { get; init; } = [];

    /// <summary>Throws <see cref="FormatException"/> if kind-specific properties are missing.</summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id))
        {
            throw new FormatException("Map object definition needs an id.");
        }

        if ((Kind == MapObjectKind.Scenery) == Footprint.HasVisit)
        {
            throw new FormatException(Kind == MapObjectKind.Scenery ? $"Scenery '{Id}' cannot have an entrance." : $"Map object '{Id}' needs an entrance.");
        }

        if (Kind is MapObjectKind.Town && (Town is not { } town || string.IsNullOrWhiteSpace(town.Value)))
        {
            throw new FormatException($"Town '{Id}' needs a town type.");
        }

        if (Kind is MapObjectKind.ResourcePile or MapObjectKind.Mine && Resource is null)
        {
            throw new FormatException($"Map object '{Id}' of kind {Kind} needs a resource.");
        }

        if (Kind is MapObjectKind.Artifact && ArtifactTier is null)
        {
            throw new FormatException($"Artifact object '{Id}' needs an artifact tier.");
        }

        if (Kind is MapObjectKind.ResourceProvider && Provider is null)
        {
            throw new FormatException($"Resource provider '{Id}' needs a provider rule.");
        }

        if (Kind is MapObjectKind.Loot && Loot is null)
        {
            throw new FormatException($"Loot site '{Id}' needs a loot rule.");
        }

        if (Kind is MapObjectKind.CreatureBank && Bank is null)
        {
            throw new FormatException($"Creature bank '{Id}' needs its bank rule.");
        }

        if ((Kind is MapObjectKind.Buff && Buff is null) || (Kind is MapObjectKind.Training && Training is null))
        {
            throw new FormatException($"Map object '{Id}' of kind {Kind} needs its rule.");
        }

        if (Provider is ProviderRule.Warehouse && (Resource is null || Amount <= 0))
        {
            throw new FormatException($"Warehouse '{Id}' needs a resource and a positive amount.");
        }

        if (Kind is MapObjectKind.MagiWindow or MapObjectKind.MagiEye or MapObjectKind.KeymasterTent or MapObjectKind.BorderPost && Colour is null)
        {
            throw new FormatException($"Map object '{Id}' of kind {Kind} needs a colour.");
        }

        if (Kind is MapObjectKind.Deposit && (Becomes is null || Price.IsEmpty))
        {
            throw new FormatException($"Deposit '{Id}' needs the mine it becomes and a price.");
        }

        if (Becomes is not null && Kind is not MapObjectKind.Mine and not MapObjectKind.Deposit)
        {
            throw new FormatException($"Only a mine can turn into another ('{Id}').");
        }

        if (GuardCreature is not null && (GuardMin < 1 || GuardMax < GuardMin))
        {
            throw new FormatException($"'{Id}' needs a guard range from 1 up.");
        }

        if (Kind is MapObjectKind.Mine && DailyYield <= 0)
        {
            throw new FormatException($"Mine '{Id}' needs a positive daily yield.");
        }
    }
}
