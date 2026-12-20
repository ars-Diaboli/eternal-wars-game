using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// The lookups the rules and the pathfinder make for every tile they expand (ADR-451): objects and heroes by id, the object on each cell, the
/// tiles monsters guard, the hero on each tile, and the objects by type. A part of <see cref="GameState"/>, which owns the objects and heroes
/// and keeps the index in step through its mutators; never part of the state itself. An object's place changes only here
/// (<see cref="Move"/>), so the cells and the guards always follow it.
/// </summary>
internal sealed class MapIndex
{
    private readonly AdventureMap _map;
    private readonly IReadOnlyList<MapObject> _objects;
    private readonly IReadOnlyList<Hero> _heroes;
    private readonly HeroMoveCounter _heroMoves;
    private readonly Dictionary<HeroId, Hero> _heroById = [];
    private readonly Dictionary<MapObjectId, MapObject> _objectById = [];
    private readonly Dictionary<MapPosition, (MapObject Object, FootprintCell Cell)> _cells = [];
    // A neutral stack takes priority at a mine's outside entrance until the stack leaves (ADR-599).
    private readonly Dictionary<MapPosition, MapObject> _covered = [];
    private readonly Dictionary<MapPosition, Hero> _heroAt = [];
    private long _heroAtMoves = -1; // _heroMoves.Count when _heroAt was built; -1 = rebuild
    private int[] _guards; // per tile: monster cells on its eight neighbours
    private readonly Dictionary<Type, object> _objectsOfType = []; // T -> read-only list of T, in Objects order
    private readonly Dictionary<Type, object> _objectsOfTypeById = []; // T -> read-only list of T, lowest id first
    private List<IFlaggable>? _flaggables;
    private MapObject[]? _levelled;

    /// <summary>The index of <paramref name="objects"/> and <paramref name="heroes"/> (the state's own lists, which it reads as they change).</summary>
    public MapIndex(AdventureMap map, IReadOnlyList<MapObject> objects, IReadOnlyList<Hero> heroes, HeroMoveCounter heroMoves)
    {
        _map = map;
        _objects = objects;
        _heroes = heroes;
        _heroMoves = heroMoves;
        _guards = new int[map.Levels * map.Width * map.Height];
    }

    // Heroes ------------------------------------------------------------------------------------------------

    /// <summary>The hero on the map with the id, or null.</summary>
    public Hero? HeroById(HeroId id) => _heroById.GetValueOrDefault(id);

    /// <summary>Indexes a hero joining the map; false when its id is taken.</summary>
    public bool TryAddHero(Hero hero)
    {
        if (!_heroById.TryAdd(hero.Id, hero))
        {
            return false;
        }

        _heroAtMoves = -1;
        return true;
    }

    /// <summary>Forgets a hero that left the map.</summary>
    public void RemoveHero(Hero hero)
    {
        _heroById.Remove(hero.Id);
        _heroAtMoves = -1;
    }

    /// <summary>The hero on the tile (the first in the heroes' order should two share it), or null.</summary>
    public Hero? HeroAt(MapPosition position)
    {
        if (_heroAtMoves != _heroMoves.Count)
        {
            // One of the heroes moved, or one joined or left: index the heroes again (the first hero on a tile wins).
            var moves = _heroMoves.Count;
            _heroAt.Clear();
            foreach (var hero in _heroes)
            {
                _heroAt.TryAdd(hero.Position, hero);
            }

            _heroAtMoves = moves;
        }

        return _heroAt.GetValueOrDefault(position);
    }

    /// <summary>Rebuilds the tile → hero lookup on its next use: a hero's place was written past <see cref="Hero.Position"/>'s setter.</summary>
    public void ForgetHeroPlaces() => _heroAtMoves = -1;

    // Objects -----------------------------------------------------------------------------------------------

    /// <summary>The map object with the id, or null.</summary>
    public MapObject? ObjectById(MapObjectId id) => _objectById.GetValueOrDefault(id);

    /// <summary>Whether an object with the id is on the map.</summary>
    public bool HasObject(MapObjectId id) => _objectById.ContainsKey(id);

    /// <summary>The object occupying <paramref name="position"/> (blocked or visit cell), if any.</summary>
    public (MapObject Object, FootprintCell Cell)? CellAt(MapPosition position) => _cells.TryGetValue(position, out var cell) ? cell : null;

    internal MapObject? CoveredAt(MapPosition at) => _covered.GetValueOrDefault(at);

    internal bool Fits(MapPosition at, MapObjectKind kind, FootprintCell cell, IReadOnlySet<MapObject>? moving = null) =>
        (!_cells.TryGetValue(at, out var top) || moving?.Contains(top.Object) == true || ObjectCellClaims.CanShare(kind, cell, top.Object.Kind, top.Cell))
        && (!_covered.TryGetValue(at, out var site) || moving?.Contains(site) == true || ObjectCellClaims.CanShare(kind, cell, site.Kind, FootprintCell.Visit));

    /// <summary>Refuses an object whose cells would be off the map or on another object's.</summary>
    public void CheckFits(MapObject mapObject)
    {
        foreach (var (position, cell) in mapObject.OccupiedCells())
        {
            if (!_map.Contains(position))
            {
                throw new ArgumentException($"{mapObject} does not fit on the map.", nameof(mapObject));
            }

            if (!Fits(position, mapObject.Kind, cell))
            {
                throw new ArgumentException($"{mapObject} overlaps another object at {position}.", nameof(mapObject));
            }
        }
    }

    /// <summary>Indexes an object that joined the map (its id, its cells, the tiles it guards); the lists of its types are worked out again.</summary>
    public void AddObject(MapObject mapObject)
    {
        _objectById.Add(mapObject.Id, mapObject);
        Place(mapObject);
        ForgetObjectLists(mapObject);
    }

    /// <summary>Forgets an object that left the map.</summary>
    public void RemoveObject(MapObject mapObject)
    {
        _objectById.Remove(mapObject.Id);
        Unplace(mapObject);
        ForgetObjectLists(mapObject);
    }

    /// <summary>
    /// Moves objects on the map together (the editor's move and turn): each to its place, a scenery piece lying as given. Refused, with nothing
    /// changed, when a cell would be off the map or on an object that stays, or two of them would share one; what moves along is not in the way.
    /// The objects keep their places in the objects' order, so the lists by type stay as they are.
    /// </summary>
    public void Move(IReadOnlyCollection<ObjectMove> moves)
    {
        var moving = moves.Select(m => m.Object).ToHashSet();
        var taken = new ObjectCellClaims();
        foreach (var move in moves)
        {
            if (!_objectById.TryGetValue(move.Object.Id, out var indexed) || !ReferenceEquals(indexed, move.Object))
            {
                throw new ArgumentException($"{move.Object} is not on the map.", nameof(moves));
            }

            foreach (var (position, cell) in move.Cells())
            {
                if (!_map.Contains(position))
                {
                    throw new ArgumentException($"{move.Object} does not fit on the map at {move.To}.", nameof(moves));
                }

                if (!Fits(position, move.Object.Kind, cell, moving) || !taken.TryAdd(position, move.Object.Kind, cell))
                {
                    throw new ArgumentException($"{move.Object} would overlap another object at {position}.", nameof(moves));
                }
            }
        }

        foreach (var move in moves)
        {
            Unplace(move.Object);
        }

        foreach (var move in moves)
        {
            move.Object.Relocate(move.To, move.Orientation, this);
            Place(move.Object);
        }
    }

    /// <summary>
    /// The map changed its size (the editor's resize): every object moves by (<paramref name="dx"/>, <paramref name="dy"/>) and is indexed again
    /// from empty cells and guards, as <see cref="Move"/> places them. The caller checked that they all fit.
    /// </summary>
    public void Reframe(int dx, int dy)
    {
        _guards = new int[_map.Levels * _map.Width * _map.Height];
        _cells.Clear();
        _covered.Clear();
        foreach (var mapObject in _objects)
        {
            mapObject.Relocate(mapObject.Position.Offset(dx, dy), null, this);
            Place(mapObject);
        }
    }

    /// <summary>
    /// Monsters guarding <paramref name="position"/>: those on one of its eight neighbours (the monster's own tile is its entrance, not a
    /// guarded tile). Lowest id first.
    /// </summary>
    public IEnumerable<MonsterGuard> GuardsOf(MapPosition position) =>
        !IsGuarded(position)
            ? []
            : DirectionExtensions.All
                .Select(d => CellAt(position.Step(d)))
                .Select(c => c?.Object)
                .OfType<MonsterGuard>()
                .OrderBy(m => m.Id.Value);

    /// <summary>Whether a monster guards <paramref name="position"/>; a lookup, it allocates nothing.</summary>
    public bool IsGuarded(MapPosition position) => _map.Contains(position) && _guards[TileIndex(position)] > 0;

    /// <summary>The objects of type <typeparamref name="T"/> (subtypes included), in the objects' order; cached until one is added or removed.</summary>
    public IReadOnlyList<T> OfType<T>()
        where T : MapObject
    {
        if (!_objectsOfType.TryGetValue(typeof(T), out var list))
        {
            list = _objects.OfType<T>().ToList().AsReadOnly();
            _objectsOfType[typeof(T)] = list;
        }

        return (IReadOnlyList<T>)list;
    }

    /// <summary>The objects of type <typeparamref name="T"/> (subtypes included), lowest id first; cached until one is added or removed.</summary>
    public IReadOnlyList<T> OfTypeById<T>()
        where T : MapObject
    {
        if (!_objectsOfTypeById.TryGetValue(typeof(T), out var list))
        {
            list = _objects.OfType<T>().OrderBy(o => o.Id.Value).ToList().AsReadOnly();
            _objectsOfTypeById[typeof(T)] = list;
        }

        return (IReadOnlyList<T>)list;
    }

    /// <summary>The objects that can fly a flag, in the objects' order (cached until one is added or removed).</summary>
    public IReadOnlyList<IFlaggable> Flaggables => _flaggables ??= [.. _objects.OfType<IFlaggable>()];

    // Eligibility depends only on the definition. Keep map order and read live positions
    // and orientations at the brush, so moving a site never leaves stale bounds here.
    public IReadOnlyList<MapObject> Levelled => _levelled ??= [.. _objects.Where(ReliefShaper.IsLevelled)];

    private int TileIndex(MapPosition position) => (((position.Level * _map.Height) + position.Y) * _map.Width) + position.X;

    /// <summary>Puts the object's cells on the index, and a monster's guards on the tiles around them.</summary>
    private void Place(MapObject mapObject)
    {
        foreach (var (position, cell) in mapObject.OccupiedCells())
        {
            if (_cells.TryGetValue(position, out var other))
            {
                if (other.Object is MonsterGuard)
                {
                    _covered.Add(position, mapObject);
                    continue;
                }

                _covered.Add(position, other.Object);
            }

            _cells[position] = (mapObject, cell);
        }

        CountGuards(mapObject, +1);
    }

    /// <summary>Takes the object's cells off the index, and a monster's guards off the tiles around them.</summary>
    private void Unplace(MapObject mapObject)
    {
        foreach (var (position, _) in mapObject.OccupiedCells())
        {
            if (!_covered.Remove(position, out var site))
            {
                _cells.Remove(position);
            }
            else if (mapObject is MonsterGuard)
            {
                _cells[position] = (site, FootprintCell.Visit);
            }
        }

        CountGuards(mapObject, -1);
    }

    /// <summary>Counts a monster's cells on (+1) or off (-1) the tiles around them.</summary>
    private void CountGuards(MapObject mapObject, int delta)
    {
        if (mapObject is not MonsterGuard)
        {
            return;
        }

        foreach (var (cell, _) in mapObject.OccupiedCells())
        {
            foreach (var direction in DirectionExtensions.All)
            {
                if (cell.Step(direction) is var tile && _map.Contains(tile))
                {
                    _guards[TileIndex(tile)] += delta;
                }
            }
        }
    }

    /// <summary>Forgets the cached object lists the object belongs to (it was added or removed).</summary>
    private void ForgetObjectLists(MapObject mapObject)
    {
        foreach (var type in _objectsOfType.Keys.Where(t => t.IsInstanceOfType(mapObject)).ToList())
        {
            _objectsOfType.Remove(type);
        }

        foreach (var type in _objectsOfTypeById.Keys.Where(t => t.IsInstanceOfType(mapObject)).ToList())
        {
            _objectsOfTypeById.Remove(type);
        }

        if (mapObject is IFlaggable)
        {
            _flaggables = null;
        }

        if (_levelled is not null && ReliefShaper.IsLevelled(mapObject))
        {
            _levelled = null;
        }
    }
}

/// <summary>An object's move on the map (<see cref="GameState.MoveObjects"/>): its new place, and how a scenery piece lies there (null keeps it).</summary>
internal readonly record struct ObjectMove(MapObject Object, MapPosition To, Orientation? Orientation = null)
{
    /// <summary>The cells the object takes after the move.</summary>
    public IEnumerable<(MapPosition Position, FootprintCell Cell)> Cells()
    {
        var footprint = Orientation is { } turn && Object is Scenery ? Object.Definition.Footprint.Oriented(turn) : Object.Footprint;
        var to = To;
        return footprint.OccupiedCells.Select(c => (to.Offset(c.Dx, c.Dy), c.Cell));
    }
}
