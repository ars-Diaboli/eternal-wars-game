using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Generation;

/// <summary>An opening cut through the wall between two zones for one passage of a connection (stage 3).</summary>
/// <param name="Connection">Index of the connection in the template.</param>
/// <param name="ZoneA">The zones the passage joins (indices in template order).</param>
/// <param name="ZoneB">The other zone.</param>
/// <param name="Tiles">Every tile opened (the way through, plus its widening for wide passages); empty for gates.</param>
/// <param name="Anchor">The tile the passage was made around: where its guard stands.</param>
public sealed record GeneratedPassage(int Connection, int ZoneA, int ZoneB, IReadOnlyList<MapPosition> Tiles, MapPosition Anchor);

/// <summary>
/// A pile of treasure the treasure stage placed (ADR-418): its objects around the <paramref name="Mouth"/>, the one open tile they are reached
/// from, which a path touches; a guarded pile's guard stands on the mouth and scenery seals every other way to its entrances.
/// </summary>
/// <param name="Zone">The zone (index in template order).</param>
/// <param name="Value">The value drawn for the pile, which its objects share.</param>
/// <param name="Mouth">The tile the pile is reached from: the guard's tile, or kept open for an unguarded pile.</param>
/// <param name="Objects">The pile's objects.</param>
/// <param name="Guard">The guard on the mouth; null for an unguarded pile.</param>
/// <param name="Seal">The tiles scenery took to close the pocket (empty for an unguarded pile or a zone without paths).</param>
public sealed record GeneratedPile(int Zone, int Value, MapPosition Mouth, IReadOnlyList<MapObjectId> Objects, MapObjectId? Guard, IReadOnlyList<MapPosition> Seal);

/// <summary>A town the generator placed; <paramref name="Slot"/> is the player slot it starts with (null: neutral).</summary>
public sealed record GeneratedTown(int? Slot, int Zone, Town Town);

/// <summary>
/// The map while the generator works on it (ADR-064): the terrain of stage 2 plus the objects the later stages place, with what
/// is occupied, so no two things share a tile. The last stage turns it into a scenario <c>GameState</c>.
/// </summary>
public sealed class GeneratedMap
{
    private readonly List<MapObject> _objects = [];
    private readonly Dictionary<MapPosition, FootprintCell> _occupied = [];
    private readonly List<GeneratedPassage> _passages = [];
    private readonly List<string> _problems = [];
    private readonly List<GeneratedTown> _towns = [];
    private readonly Dictionary<(int A, int B), List<MapPosition>> _walls;
    private readonly HashSet<MapPosition> _roads = [];
    private readonly HashSet<MapPosition> _rivers = [];
    private readonly HashSet<MapPosition> _reserved = [];
    private readonly HashSet<MapPosition> _paths = [];
    private readonly HashSet<MapPosition> _clearings = [];
    private readonly HashSet<MapPosition> _mouths = [];
    private readonly List<GeneratedPile> _piles = [];
    private readonly Dictionary<MapObjectId, int> _treasureValues = [];
    private readonly List<Domain.MapEvents.MapEventDefinition> _events = [];
    private int _nextId = 1;

    private GeneratedMap(GeneratedTerrain terrain, ContentCatalogs content)
    {
        Content = content;
        Map = terrain.Map;
        Layout = terrain.Layout;
        _walls = terrain.Walls.ToDictionary(w => w.Key, w => w.Value.ToList());
    }

    /// <summary>The map of the painted <paramref name="terrain"/>, whose stages take their tables from <paramref name="content"/> (the built-in tables when left out).</summary>
    public static GeneratedMap From(GeneratedTerrain terrain, ContentCatalogs? content = null) =>
        new(terrain ?? throw new ArgumentNullException(nameof(terrain)), content ?? ContentCatalogs.Default);

    /// <summary>The content tables the stages place objects, guards and treasure from and judge terrain by.</summary>
    public ContentCatalogs Content { get; }

    /// <summary>The map's monster strength (RMG-17, ADR-420): every guard the stages place has <see cref="GuardPower"/>.</summary>
    public MapMonsterStrength Monsters { get; internal set; }

    /// <summary>A guard's power under the map's monster strength (<see cref="MapMonsters.Apply"/>).</summary>
    internal int GuardPower(int power) => MapMonsters.Apply(power, Monsters);

    public AdventureMap Map { get; }

    public ZoneLayout Layout { get; }

    public IReadOnlyList<MapObject> Objects => _objects;

    public IReadOnlyList<GeneratedPassage> Passages => _passages;

    /// <summary>The towns placed, start towns first in each zone.</summary>
    public IReadOnlyList<GeneratedTown> Towns => _towns;

    /// <summary>What a stage could not do (a connection with no border to cut through, a gate with no room); the map is still usable.</summary>
    public IReadOnlyList<string> Problems => _problems;

    /// <summary>The wall tiles still standing between two zones (lower index first); opened tiles are taken out.</summary>
    public IReadOnlyDictionary<(int A, int B), List<MapPosition>> Walls => _walls;

    internal MapObjectId NextId() => new(_nextId++);

    internal void Problem(string message) => _problems.Add(message);

    internal void AddPassage(GeneratedPassage passage)
    {
        _passages.Add(passage);
        _reserved.UnionWith(passage.Tiles);
    }

    /// <summary>Whether the tile is on the map, not rock or water, and nothing stands on it.</summary>
    public bool IsFree(MapPosition position) =>
        Map.Contains(position) && Map.GetTerrain(position) != TerrainPainter.WallTerrain && !_occupied.ContainsKey(position)
        && Terrains.IsPassable(Map.GetTerrain(position));

    internal TerrainCatalog Terrains => Content.Terrains;

    /// <summary>The object definition <paramref name="id"/> of the content's object table.</summary>
    internal MapObjectDefinition Definition(string id) => Content.Objects.Get(id);

    /// <summary>Whether an object already stands on the tile (whatever its terrain).</summary>
    internal bool IsOccupied(MapPosition position) => _occupied.ContainsKey(position);

    /// <summary>The cell of the object standing on the tile; null when none does.</summary>
    internal FootprintCell? CellAt(MapPosition position) => _occupied.TryGetValue(position, out var cell) ? cell : null;

    /// <summary>
    /// Whether the object's blocked and visit cells all fall on free tiles off the passages (stage 3), the roads (stage 5), the free paths
    /// (stage 5c) and the piles' mouths (stage 6), so nothing placed later blocks a way between zones or stands on a road or path.
    /// </summary>
    public bool Fits(MapObjectDefinition definition, MapPosition topLeft) =>
        definition.Footprint.OccupiedCells.All(c => IsOpen(topLeft.Offset(c.Dx, c.Dy)));

    /// <summary>Whether the tile is free (<see cref="IsFree"/>) and no passage, road, free path or pile's mouth takes it.</summary>
    internal bool IsOpen(MapPosition position) =>
        IsFree(position) && !_roads.Contains(position) && !_reserved.Contains(position) && !_paths.Contains(position) && !_mouths.Contains(position);

    /// <summary>The tiles the passages of the connections opened (stage 3).</summary>
    public IReadOnlyCollection<MapPosition> PassageTiles => _reserved;

    /// <summary>The free paths of the zones (stage 5c, <see cref="ZonePaths"/>): later objects keep off them and scenery never fills them.</summary>
    public IReadOnlyCollection<MapPosition> Paths => _paths;

    internal void AddPath(MapPosition position) => _paths.Add(position);

    /// <summary>The open ground kept around the towns (stage 4): scenery never fills it.</summary>
    public IReadOnlyCollection<MapPosition> Clearings => _clearings;

    internal void AddClearing(MapPosition position) => _clearings.Add(position);

    /// <summary>The treasure piles (stage 6, ADR-418), in the order they were placed.</summary>
    public IReadOnlyList<GeneratedPile> Piles => _piles;

    /// <summary>The piles' mouths: the tile each pile is reached from, never filled.</summary>
    public IReadOnlyCollection<MapPosition> Mouths => _mouths;

    internal void AddPile(GeneratedPile pile)
    {
        _piles.Add(pile);
        _mouths.Add(pile.Mouth);
    }

    /// <summary>The tiles the road stage painted.</summary>
    public IReadOnlyCollection<MapPosition> Roads => _roads;

    internal void AddRoad(MapPosition position, RoadType type)
    {
        Map.SetRoad(position, type);
        _roads.Add(position);
    }

    /// <summary>The tiles the river stage painted (ADR-079).</summary>
    public IReadOnlyCollection<MapPosition> Rivers => _rivers;

    internal void AddRiver(MapPosition position, RiverType type)
    {
        Map.SetRiver(position, type);
        _rivers.Add(position);
    }

    /// <summary>Adds an object that fits (the caller checked), taking its cells.</summary>
    internal T Add<T>(T mapObject)
        where T : MapObject
    {
        _objects.Add(mapObject);
        foreach (var (position, cell) in mapObject.OccupiedCells())
        {
            _occupied[position] = cell;
        }

        return mapObject;
    }

    internal void AddTown(GeneratedTown town) => _towns.Add(town);

    /// <summary>
    /// The map events the objects name (ADR-419): a Seer's Hut's quest, a spell box's hero event. The scenario gets them as its map events.
    /// </summary>
    public IReadOnlyList<Domain.MapEvents.MapEventDefinition> Events => _events;

    internal void AddEvent(Domain.MapEvents.MapEventDefinition definition) => _events.Add(definition);

    /// <summary>The treasure items the treasure stage placed and what each is worth (its drawn value; a site its own value), for the fairness check.</summary>
    public IReadOnlyDictionary<MapObjectId, int> TreasureValues => _treasureValues;

    internal void RecordTreasure(MapObject item, int value) => _treasureValues[item.Id] = value;

    /// <summary>The whole-map check's measures and findings (<see cref="MapFairness"/>), set by <see cref="MapGenerator.Generate"/>.</summary>
    public FairnessReport? Fairness { get; internal set; }

    /// <summary>
    /// Gives a start town another town type (players pick theirs at game setup): the town of the same size takes the old one's id,
    /// place and owner, with a fresh default start. Only start towns that are still unbuilt and ungarrisoned are meant for this.
    /// </summary>
    public Town SetTownType(Town town, string townType) => Replace(town, townType, town.Owner);

    /// <summary>
    /// Like <see cref="SetTownType"/>, also giving the town its owner, its start buildings and dwellings (with a week of creatures waiting in them)
    /// and a garrison (scenario assembly); null keeps the town's own.
    /// </summary>
    internal Town Replace(Town town, string townType, PlayerId? owner, IReadOnlyDictionary<Domain.Common.BuildingId, int>? buildings = null,
        IReadOnlyDictionary<Domain.Common.CreatureId, int>? dwellings = null, IReadOnlyDictionary<Domain.Common.CreatureId, int>? available = null, Domain.Armies.Army? garrison = null)
    {
        var at = _towns.FindIndex(t => t.Town == town);
        if (at < 0 || !BuiltInMapObjects.PlayableTowns.Contains(townType))
        {
            throw new ArgumentException("Not a town of this map, or not a playable town type.");
        }

        var replacement = new Town(town.Id, Definition(BuiltInMapObjects.TownId(townType)), town.Position, owner, town.Name == town.Definition.Name ? null : town.Name,
            buildings ?? town.Buildings, dwellings ?? town.Dwellings, available ?? town.Available, garrison ?? town.Garrison);
        _objects[_objects.IndexOf(town)] = replacement;
        _towns[at] = _towns[at] with { Town = replacement };
        return replacement;
    }

    /// <summary>Opens a wall tile: it becomes walkable ground of the given terrain and leaves the wall lists.</summary>
    internal void Open(MapPosition position, TerrainType terrain)
    {
        Map.SetTerrain(position, terrain);
        foreach (var list in _walls.Values)
        {
            list.Remove(position);
        }
    }
}
