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

    // Every tile's flags (TileFlags, one array for all levels): what the stages ask of a tile in their innermost loops, in one lookup. The
    // sets below keep what each holds, in the order it was added, for the public views; the stages never look a tile up in them.
    private readonly TileFlags[] _flags;
    private readonly int _width;
    private readonly int _height;
    private readonly int _levels;

    // Every tile whose flags changed, in order (repeats too): a stage that keeps something of the tiles looks again only at these.
    private readonly List<int> _changes = [];

    // The cells of objects off the map, which have no flags (the stages keep objects on the map; kept so a lookup there answers as ever).
    private readonly Dictionary<MapPosition, FootprintCell> _offMap = [];

    // Whether each terrain is passable in the content's terrain table, worked out when first asked (0: not yet, 1: no, 2: yes).
    private readonly byte[] _passable = new byte[Enum.GetValues<TerrainType>().Length];
    private readonly List<GeneratedPassage> _passages = [];
    private readonly List<string> _problems = [];
    private readonly List<string> _advisories = [];
    private readonly List<string> _repairs = [];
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
        Geography = terrain.Geography;
        _walls = terrain.Walls.ToDictionary(w => w.Key, w => w.Value.ToList());
        (_width, _height, _levels) = (Map.Width, Map.Height, Map.Levels);
        _flags = new TileFlags[_width * _height * _levels];
        Landscape = new Landscape(this);
    }

    /// <summary>
    /// What the stages keep of a tile, in one place: an object's cell on it (and whether that cell is the object's entrance or overhang), and
    /// the road, river, passage, free path, town clearing or pile's mouth on it.
    /// </summary>
    [Flags]
    private enum TileFlags : ushort
    {
        None = 0,
        Occupied = 1 << 0,
        Visit = 1 << 1,
        FreeCell = 1 << 2,
        Road = 1 << 3,
        River = 1 << 4,
        Passage = 1 << 5,
        Path = 1 << 6,
        Clearing = 1 << 7,
        Mouth = 1 << 8,
        MineEntrance = 1 << 9,
        Adjacent = 1 << 10,
    }

    /// <summary>What keeps a free tile from later objects (<see cref="IsOpen"/>): a road, passage, free path or pile's mouth.</summary>
    private const TileFlags Taken = TileFlags.Road | TileFlags.Passage | TileFlags.Path | TileFlags.Mouth;

    /// <summary>What keeps a tile open (<see cref="IsKept"/>): a free path, a town's clearing, a passage, a river or a pile's mouth.</summary>
    private const TileFlags KeptFlags = TileFlags.Path | TileFlags.Clearing | TileFlags.Passage | TileFlags.River | TileFlags.Mouth;

    /// <summary>The tile's index in the flags; -1 off the map.</summary>
    private int IndexOf(MapPosition p) =>
        (uint)p.X < (uint)_width && (uint)p.Y < (uint)_height && (uint)p.Level < (uint)_levels ? (((p.Level * _height) + p.Y) * _width) + p.X : -1;

    private TileFlags FlagsAt(MapPosition position) => IndexOf(position) is var i and >= 0 ? _flags[i] : TileFlags.None;

    private void Set(MapPosition position, TileFlags flag)
    {
        if (IndexOf(position) is var i and >= 0)
        {
            _flags[i] |= flag;
            _changes.Add(i);
        }
    }

    /// <summary>
    /// How many tile changes there were so far (an object's cell, a road, river, passage, path, clearing or mouth put on a tile, a wall tile
    /// opened), counting repeats.
    /// </summary>
    internal int Changes => _changes.Count;

    /// <summary>The tile of change <paramref name="change"/> (0 the first), as its <see cref="TileIndex"/>.</summary>
    internal int ChangedTile(int change) => _changes[change];

    /// <summary>How many tiles the map has, all levels; <see cref="TileIndex"/> numbers them from 0.</summary>
    internal int TileCount => _flags.Length;

    /// <summary>The tile's number (level, row, column); -1 off the map.</summary>
    internal int TileIndex(MapPosition position) => IndexOf(position);

    /// <summary>The tile numbered <paramref name="index"/> (<see cref="TileIndex"/>).</summary>
    internal MapPosition TileAt(int index) => new(index % _width, index / _width % _height, index / (_width * _height));

    private bool Passable(TerrainType terrain)
    {
        var at = (int)terrain;
        if ((uint)at >= (uint)_passable.Length)
        {
            return Terrains.IsPassable(terrain);
        }

        if (_passable[at] == 0)
        {
            _passable[at] = Terrains.IsPassable(terrain) ? (byte)2 : (byte)1;
        }

        return _passable[at] == 2;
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

    /// <summary>The water tiles whose shores are cliffs, not beaches (<see cref="WaterBodies"/>, ADR-483); the relief pass reads them.</summary>
    public IReadOnlySet<MapPosition> CliffCoasts => _cliffCoasts;

    private readonly HashSet<MapPosition> _cliffCoasts = [];

    public ZoneLayout Layout { get; }

    internal Geography Geography { get; }
    internal Landscape Landscape { get; }

    public IReadOnlyList<MapObject> Objects => _objects;

    public IReadOnlyList<GeneratedPassage> Passages => _passages;

    /// <summary>The towns placed, start towns first in each zone.</summary>
    public IReadOnlyList<GeneratedTown> Towns => _towns;

    /// <summary>What a stage could not do (a connection with no border to cut through, a gate with no room); the map is still usable.</summary>
    public IReadOnlyList<string> Problems => _problems;

    /// <summary>The wall tiles still standing between two zones (lower index first); opened tiles are taken out.</summary>
    public IReadOnlyDictionary<(int A, int B), List<MapPosition>> Walls => _walls;

    /// <summary>
    /// The whole-map check's gaps in the measures the template makes advisory (ADR-550): reported with the map, never a problem, so they fail
    /// no attempt.
    /// </summary>
    public IReadOnlyList<string> Advisories => _advisories;

    /// <summary>What the fairness repairs changed to mend small gaps before the attempt would have been thrown away (ADR-551); empty when none ran.</summary>
    public IReadOnlyList<string> Repairs => _repairs;

    internal MapObjectId NextId() => new(_nextId++);

    internal void Problem(string message) => _problems.Add(message);

    internal void Advise(string message) => _advisories.Add(message);

    internal void Repaired(string what) => _repairs.Add(what);

    internal void AddPassage(GeneratedPassage passage)
    {
        _passages.Add(passage);
        _reserved.UnionWith(passage.Tiles);
        foreach (var tile in passage.Tiles)
        {
            Set(tile, TileFlags.Passage);
        }
    }

    /// <summary>Whether the tile is on the map, not rock or water, and nothing stands on it.</summary>
    public bool IsFree(MapPosition position) => IndexOf(position) is var i and >= 0 && FreeGround(position, _flags[i]);

    private bool FreeGround(MapPosition position, TileFlags flags) =>
        (flags & TileFlags.Occupied) == 0 && Map.GetTerrain(position) is var terrain && terrain != TerrainPainter.WallTerrain && Passable(terrain);

    internal TerrainCatalog Terrains => Content.Terrains;

    /// <summary>The object definition <paramref name="id"/> of the content's object table.</summary>
    internal MapObjectDefinition Definition(string id) => Content.Objects.Get(id);

    /// <summary>Whether an object already stands on the tile (whatever its terrain).</summary>
    internal bool IsOccupied(MapPosition position) =>
        IndexOf(position) is var i and >= 0 ? (_flags[i] & TileFlags.Occupied) != 0 : _offMap.ContainsKey(position);

    /// <summary>The cell of the object standing on the tile; null when none does.</summary>
    internal FootprintCell? CellAt(MapPosition position)
    {
        if (IndexOf(position) is not (var i and >= 0))
        {
            return _offMap.TryGetValue(position, out var cell) ? cell : null;
        }

        var flags = _flags[i];
        return (flags & TileFlags.Occupied) == 0 ? null
            : (flags & TileFlags.Adjacent) != 0 ? FootprintCell.Adjacent
            : (flags & TileFlags.Visit) != 0 ? FootprintCell.Visit
            : (flags & TileFlags.FreeCell) != 0 ? FootprintCell.Free
            : FootprintCell.Blocked;
    }

    /// <summary>
    /// Whether the object's blocked and visit cells all fall on free tiles off the passages (stage 3), the roads (stage 5), the free paths
    /// (stage 5c) and the piles' mouths (stage 6), so nothing placed later blocks a way between zones or stands on a road or path.
    /// </summary>
    public bool Fits(MapObjectDefinition definition, MapPosition topLeft)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var cells = definition.Footprint.OccupiedCells;
        if (cells.Count == 1 && cells[0].Cell == FootprintCell.Visit
            && (FlagsAt(topLeft.Offset(cells[0].Dx, cells[0].Dy)) & TileFlags.MineEntrance) != 0
            && MapObjectKinds.Get(definition.Kind).Entrance == MapObjectKinds.EntranceRole.Guard)
        {
            return true;
        }

        for (var i = 0; i < cells.Count; i++)
        {
            if (!IsOpen(topLeft.Offset(cells[i].Dx, cells[i].Dy)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Whether the tile is free (<see cref="IsFree"/>) and no passage, road, free path or pile's mouth takes it.</summary>
    internal bool IsOpen(MapPosition position) => IndexOf(position) is var i and >= 0 && (_flags[i] & Taken) == 0 && FreeGround(position, _flags[i]);

    /// <summary>
    /// Whether the generator keeps the tile open (<see cref="ObstacleFiller.Kept"/>): a free path, a town's clearing, a passage, a river or a
    /// pile's mouth.
    /// </summary>
    internal bool IsKept(MapPosition position) => (FlagsAt(position) & KeptFlags) != 0;

    /// <summary>Whether scenery may fill the tile now (<see cref="ObstacleFiller.IsFillable"/>): open (<see cref="IsOpen"/>) and not kept (<see cref="IsKept"/>).</summary>
    internal bool IsFillable(MapPosition position) =>
        IndexOf(position) is var i and >= 0 && (_flags[i] & (Taken | KeptFlags)) == 0 && FreeGround(position, _flags[i]);

    /// <summary>Whether a free path (stage 5c) takes the tile.</summary>
    internal bool IsPath(MapPosition position) => (FlagsAt(position) & TileFlags.Path) != 0;

    /// <summary>Whether the road stage painted the tile.</summary>
    internal bool IsRoad(MapPosition position) => (FlagsAt(position) & TileFlags.Road) != 0;

    /// <summary>Whether a passage of a connection (stage 3) opened the tile.</summary>
    internal bool IsPassage(MapPosition position) => (FlagsAt(position) & TileFlags.Passage) != 0;

    /// <summary>Whether the tile is a pile's mouth (stage 6).</summary>
    internal bool IsMouth(MapPosition position) => (FlagsAt(position) & TileFlags.Mouth) != 0;

    /// <summary>The tiles the passages of the connections opened (stage 3).</summary>
    public IReadOnlyCollection<MapPosition> PassageTiles => _reserved;

    /// <summary>The free paths of the zones (stage 5c, <see cref="ZonePaths"/>): later objects keep off them and scenery never fills them.</summary>
    public IReadOnlyCollection<MapPosition> Paths => _paths;

    internal void AddPath(MapPosition position)
    {
        _paths.Add(position);
        Set(position, TileFlags.Path);
    }

    /// <summary>The open ground kept around the towns (stage 4): scenery never fills it.</summary>
    public IReadOnlyCollection<MapPosition> Clearings => _clearings;

    internal void AddClearing(MapPosition position)
    {
        _clearings.Add(position);
        Set(position, TileFlags.Clearing);
    }

    /// <summary>The treasure piles (stage 6, ADR-418), in the order they were placed.</summary>
    public IReadOnlyList<GeneratedPile> Piles => _piles;

    /// <summary>The piles' mouths: the tile each pile is reached from, never filled.</summary>
    public IReadOnlyCollection<MapPosition> Mouths => _mouths;

    internal void AddPile(GeneratedPile pile)
    {
        _piles.Add(pile);
        _mouths.Add(pile.Mouth);
        Set(pile.Mouth, TileFlags.Mouth);
    }

    /// <summary>The tiles the road stage painted.</summary>
    public IReadOnlyCollection<MapPosition> Roads => _roads;

    internal void AddRoad(MapPosition position, RoadType type)
    {
        Map.SetRoad(position, type);
        if (_roads.Add(position)) Landscape.Mark(position, 2, Landscape.Feature.Road);
        Set(position, TileFlags.Road);
    }

    /// <summary>The tiles the river stage painted (ADR-079).</summary>
    public IReadOnlyCollection<MapPosition> Rivers => _rivers;

    internal void AddRiver(MapPosition position, RiverType type)
    {
        Map.SetRiver(position, type);
        _rivers.Add(position);
        if (type != RiverType.Lava) Landscape.Mark(position, 1, Landscape.Feature.Bank);
        Set(position, TileFlags.River);
    }

    /// <summary>Adds an object that fits (the caller checked), taking its cells.</summary>
    internal T Add<T>(T mapObject)
        where T : MapObject
    {
        _objects.Add(mapObject);
        Landscape.Record(mapObject);
        foreach (var (position, cell) in mapObject.OccupiedCells())
        {
            if (IndexOf(position) is not (var i and >= 0))
            {
                _offMap[position] = cell;
                continue;
            }

            // An object's cell replaces what an earlier one left on the tile.
            _flags[i] = (_flags[i] & ~(TileFlags.Visit | TileFlags.Adjacent | TileFlags.FreeCell | TileFlags.MineEntrance)) | TileFlags.Occupied
                | (cell == FootprintCell.Visit && mapObject is Mine or Deposit ? TileFlags.MineEntrance : TileFlags.None)
                | (cell switch
                {
                    FootprintCell.Visit => TileFlags.Visit,
                    FootprintCell.Adjacent => TileFlags.Adjacent,
                    FootprintCell.Free => TileFlags.FreeCell,
                    _ => TileFlags.None,
                });
            _changes.Add(i);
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

    /// <summary>
    /// The resource piles beside the mines' entrances (RMG-23, ADR-557), each with the mine it belongs to: treasure (in
    /// <see cref="TreasureValues"/>), but no pile of a band (<see cref="Piles"/>).
    /// </summary>
    public IReadOnlyDictionary<MapObjectId, MapObjectId> MinePiles => _minePiles;

    private readonly Dictionary<MapObjectId, MapObjectId> _minePiles = [];

    internal void AddMinePile(MapObjectId pile, MapObjectId mine) => _minePiles[pile] = mine;

    /// <summary>
    /// Puts <paramref name="replacement"/> in the place of <paramref name="original"/>: the same id and place and a footprint like it, so no tile
    /// changes (a repair's new amount, guard count or mine, ADR-551). A treasure item takes its new worth, and its pile the difference.
    /// </summary>
    internal void Exchange(MapObject original, MapObject replacement, int? worth = null)
    {
        if (replacement.Id != original.Id || replacement.Position != original.Position
            || !replacement.Footprint.OccupiedCells.SequenceEqual(original.Footprint.OccupiedCells))
        {
            throw new ArgumentException("A replacement keeps the object's id, place and footprint.", nameof(replacement));
        }

        _objects[_objects.IndexOf(original)] = replacement;
        if (worth is not { } value || !_treasureValues.TryGetValue(original.Id, out var was))
        {
            return;
        }

        _treasureValues[original.Id] = value;
        var at = _piles.FindIndex(p => p.Objects.Contains(original.Id));
        if (at >= 0)
        {
            _piles[at] = _piles[at] with { Value = _piles[at].Value + value - was };
        }
    }

    /// <summary>The whole-map check's measures and findings (<see cref="MapFairness"/>), set by <see cref="MapGenerator.Generate"/>.</summary>
    public FairnessReport? Fairness { get; internal set; }

    /// <summary>
    /// Gives a start town another town type (players pick theirs at game setup): the town of the same size takes the old one's id,
    /// place and owner, with a fresh default start. Only start towns that are still unbuilt and ungarrisoned are meant for this.
    /// </summary>
    public Town SetTownType(Town town, TownTypeId townType) => Replace(town, townType, town.Owner);

    /// <summary>
    /// Like <see cref="SetTownType"/>, also giving the town its owner, its start buildings and dwellings (with a week of creatures waiting in them)
    /// and a garrison (scenario assembly); null keeps the town's own.
    /// </summary>
    internal Town Replace(Town town, TownTypeId townType, PlayerId? owner, IReadOnlyDictionary<Domain.Common.BuildingId, int>? buildings = null,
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

    /// <summary>
    /// Floods a pond or lake (<see cref="WaterBodies"/>, ADR-478): the piece leaves the objects and its <paramref name="tiles"/> become deep water,
    /// with cliffs for shores when <paramref name="cliffs"/> (ADR-483). They stay taken, so nothing is placed on them.
    /// </summary>
    internal void Flood(MapObject lake, IReadOnlyList<MapPosition> tiles, bool cliffs = false)
    {
        _objects.Remove(lake);
        if (cliffs)
        {
            _cliffCoasts.UnionWith(tiles);
        }

        foreach (var tile in tiles)
        {
            Map.SetTerrain(tile, TerrainType.Water);
            if (IndexOf(tile) is var i and >= 0)
            {
                _changes.Add(i);
            }
        }
    }

    /// <summary>Opens a wall tile: it becomes walkable ground of the given terrain and leaves the wall lists.</summary>
    internal void Open(MapPosition position, TerrainType terrain)
    {
        Map.SetTerrain(position, terrain);
        if (IndexOf(position) is var i and >= 0)
        {
            _changes.Add(i);
        }

        foreach (var list in _walls.Values)
        {
            list.Remove(position);
        }
    }
}
