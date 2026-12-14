using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Visibility;

/// <summary>
/// The minimap of one level through a viewer, as <see cref="Minimap.Build"/> and <see cref="Minimap.Pictograms"/> give it, kept up to date
/// change by change: a front-end notes what its events named (<see cref="TilesChanged"/>, <see cref="ObjectsChanged"/>,
/// <see cref="HeroesChanged"/>) and <see cref="Apply"/> reads again, from the state as it is then, only the cells those reach. A hero's step
/// writes its two cells, not the level's.
/// </summary>
/// <remarks>
/// The cells are kept twice: the ground (fog, terrain and the remembered objects) and over it the heroes, which every <see cref="Apply"/> places
/// again (there are few). An object's cells are found from what was drawn of it and what is known of it now. A cell that two remembered objects
/// share takes the one a whole build marks last, which only a whole build knows: a change that reaches one builds the level whole.
/// </remarks>
public sealed class MinimapLayer
{
    private readonly GameState _state;
    private readonly int _width;
    private readonly MinimapCell[] _ground;
    private readonly MinimapCell[] _cells;

    /// <summary>How many of the drawn objects stand on each cell.</summary>
    private readonly int[] _cover;

    /// <summary>The objects drawn on this level, as they were drawn.</summary>
    private readonly Dictionary<MapObjectId, KnownObject> _drawn = [];

    private readonly List<int> _heroCells = [];
    private readonly HashSet<int> _tiles = [];
    private readonly HashSet<MapObjectId> _objects = [];
    private readonly HashSet<int> _dirty = [];
    private readonly Dictionary<int, PlayerId?> _added = [];
    private IReadOnlyList<MinimapPictogram> _towns = [];
    private bool _heroes;

    public MinimapLayer(GameState state, PlayerId? viewer, int level)
    {
        ArgumentNullException.ThrowIfNull(state);
        _state = state;
        Viewer = viewer;
        Level = level;
        _width = state.Map.Width;
        _ground = new MinimapCell[state.Map.Width * state.Map.Height];
        _cells = new MinimapCell[_ground.Length];
        _cover = new int[_ground.Length];
        BuildWhole(null);
    }

    public PlayerId? Viewer { get; private set; }

    public int Level { get; private set; }

    /// <summary>Reuse this map's buffers on a viewer or level switch. Report every pixel the caller must rewrite.</summary>
    public bool TryRebuild(GameState state, PlayerId? viewer, int level, ICollection<int> changed)
    {
        if (state != _state || _width != state.Map.Width || _ground.Length != _width * state.Map.Height)
        {
            return false;
        }

        Viewer = viewer;
        Level = level;
        BuildWhole(changed);
        return true;
    }

    /// <summary>Row-major (<c>y * width + x</c>), as <see cref="Minimap.Build"/> gives them.</summary>
    public IReadOnlyList<MinimapCell> Cells => _cells;

    /// <summary>How many times it was built whole (for tests).</summary>
    internal int WholeBuilds { get; private set; }

    /// <summary>As <see cref="Minimap.Pictograms"/> gives them.</summary>
    public IReadOnlyList<MinimapPictogram> Pictograms { get; private set; } = [];

    /// <summary>
    /// Notes what <paramref name="e"/> changes of this minimap: tiles the viewer explored or the editor painted, objects the viewer's memory
    /// holds anew (any change of a live object without a viewer), heroes that moved, came, went or came into or out of the viewer's sight.
    /// Returns whether it was one of <see cref="Events"/>.
    /// </summary>
    public bool Note(IEvent e)
    {
        switch (e)
        {
            case TilesRevealed revealed:
                if (revealed.Player == Viewer)
                {
                    TilesChanged(revealed.Positions);
                }

                return true;
            case TerrainPainted painted:
                TilesChanged(painted.Positions);
                return true;
            case KnownObjectsChanged known:
                if (Viewer is null || known.Player == Viewer)
                {
                    ObjectsChanged(known.Objects);
                }

                return true;
            case SightChanged or HeroMoved or HeroTeleported or HeroDefeated or HeroDismissed or HeroPlaced or HeroRemoved:
                HeroesChanged();
                return true;
            case MapObjectPlaced or MapObjectRemoved or MapObjectMoved or MapObjectChanged or ObjectOwnerChanged:
                if (Viewer is null) // with a viewer, its memory's changes come as KnownObjectsChanged
                {
                    ObjectsChanged([LiveObject(e)]);
                }

                return true;
            default:
                return false;
        }
    }

    /// <summary>The events <see cref="Note"/> takes: what a front-end subscribes to.</summary>
    public static IReadOnlyList<Type> Events { get; } =
    [
        typeof(TilesRevealed), typeof(TerrainPainted), typeof(KnownObjectsChanged), typeof(SightChanged), typeof(HeroMoved), typeof(HeroTeleported),
        typeof(HeroDefeated), typeof(HeroDismissed), typeof(HeroPlaced), typeof(HeroRemoved), typeof(MapObjectPlaced), typeof(MapObjectRemoved),
        typeof(MapObjectMoved), typeof(MapObjectChanged), typeof(ObjectOwnerChanged),
    ];

    private static MapObjectId LiveObject(IEvent e) => e switch
    {
        MapObjectPlaced placed => placed.Object,
        MapObjectRemoved removed => removed.Object,
        MapObjectMoved moved => moved.Object,
        MapObjectChanged changed => changed.Object,
        ObjectOwnerChanged owner => owner.Object,
        _ => throw new ArgumentException($"Not a live object's event: {e.GetType().Name}.", nameof(e)),
    };

    /// <summary>The tiles were explored or painted: their fog and terrain are read again.</summary>
    public void TilesChanged(IEnumerable<MapPosition> positions)
    {
        ArgumentNullException.ThrowIfNull(positions);
        foreach (var position in positions)
        {
            if (position.Level == Level && _state.Map.Contains(position))
            {
                _tiles.Add(IndexOf(position));
            }
        }

        _heroes = true; // a hero on a tile that came into sight shows
    }

    /// <summary>What is known of the objects changed (the viewer's memory, or the map itself without a viewer): they are read again.</summary>
    public void ObjectsChanged(IEnumerable<MapObjectId> objects)
    {
        ArgumentNullException.ThrowIfNull(objects);
        _objects.UnionWith(objects);
    }

    /// <summary>A hero moved, came, went or came into or out of sight: the heroes are placed again.</summary>
    public void HeroesChanged() => _heroes = true;

    /// <summary>
    /// Reads again what was noted since the last call and adds to <paramref name="changed"/> the indexes of the cells it wrote: every cell that
    /// now differs, and a few that were written over and back (some more than once). Returns whether anything was noted (the pictograms are read
    /// again then).
    /// </summary>
    public bool Apply(ICollection<int> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        if (_tiles.Count == 0 && _objects.Count == 0 && !_heroes)
        {
            return false;
        }

        _dirty.Clear();
        var towns = false;
        if (_objects.Count > 0 && !PlaceObjects(ref towns))
        {
            BuildWhole(changed);
            return true;
        }

        foreach (var index in _tiles)
        {
            var position = new MapPosition(index % _width, index / _width, Level);
            _ground[index] = _ground[index] with { Explored = IsExplored(position), Terrain = _state.Map.GetTerrain(position) };
            _dirty.Add(index);
        }

        _tiles.Clear();
        _heroes = false;
        if (towns)
        {
            _towns = Minimap.Pictograms(_state, Viewer, Level).Where(p => p.Kind == MinimapPictogramKind.Town).ToList();
        }

        _dirty.UnionWith(_heroCells);
        foreach (var index in _dirty)
        {
            Write(index, _ground[index], changed);
        }

        PlaceHeroes(changed);
        return true;
    }

    /// <summary>
    /// The noted objects' cells: freed where they were drawn, taken where they are known now. False when a cell they reach is shared by two
    /// objects (the order of a whole build decides it).
    /// </summary>
    private bool PlaceObjects(ref bool towns)
    {
        _added.Clear();
        foreach (var id in _objects)
        {
            if (_drawn.Remove(id, out var old))
            {
                towns |= old.Definition.Kind == MapObjectKind.Town;
                foreach (var index in CellsOf(old))
                {
                    _cover[index]--;
                    _dirty.Add(index);
                }
            }
        }

        foreach (var id in _objects)
        {
            if (Find(id) is { } known && known.Position.Level == Level)
            {
                towns |= known.Definition.Kind == MapObjectKind.Town;
                _drawn[id] = known;
                foreach (var index in CellsOf(known))
                {
                    _cover[index]++;
                    _added[index] = known.Owner;
                    _dirty.Add(index);
                }
            }
        }

        _objects.Clear();
        foreach (var index in _dirty)
        {
            switch (_cover[index])
            {
                case 0:
                    _ground[index] = _ground[index] with { Marker = MinimapMarker.None, Owner = null };
                    break;
                case 1 when _added.TryGetValue(index, out var owner): // one object stands there, and it is the one just taken
                    _ground[index] = _ground[index] with { Marker = MinimapMarker.Object, Owner = owner };
                    break;
                default:
                    return false;
            }
        }

        return true;
    }

    /// <summary>The heroes over the ground, as <see cref="Minimap.Build"/> marks them (the last of a cell's heroes shows), and their pictograms.</summary>
    private void PlaceHeroes(ICollection<int> changed)
    {
        var pictograms = new List<MinimapPictogram>(_towns);
        _heroCells.Clear();
        foreach (var hero in _state.Heroes)
        {
            if (hero.Position.Level != Level || (Viewer is { } viewer && !_state.CanSee(viewer, hero)))
            {
                continue;
            }

            var index = IndexOf(hero.Position);
            Write(index, _ground[index] with { Marker = MinimapMarker.Hero, Owner = hero.Owner }, changed);
            _heroCells.Add(index);
            pictograms.Add(new MinimapPictogram(hero.Position.X, hero.Position.Y, MinimapPictogramKind.Hero, hero.Owner));
        }

        Pictograms = pictograms;
    }

    private void BuildWhole(ICollection<int>? changed)
    {
        WholeBuilds++;
        _tiles.Clear();
        _objects.Clear();
        _heroes = false;
        _drawn.Clear();
        Array.Clear(_cover);
        foreach (var position in _state.Map.Positions(Level))
        {
            _ground[IndexOf(position)] = new MinimapCell(IsExplored(position), _state.Map.GetTerrain(position), MinimapMarker.None, null);
        }

        foreach (var known in Viewer is { } viewer ? _state.Memory.Of(viewer) : _state.Objects.Select(KnownObject.Of))
        {
            if (known.Position.Level != Level)
            {
                continue;
            }

            _drawn[known.Id] = known;
            foreach (var index in CellsOf(known))
            {
                _cover[index]++;
                _ground[index] = _ground[index] with { Marker = MinimapMarker.Object, Owner = known.Owner };
            }
        }

        for (var index = 0; index < _ground.Length; index++)
        {
            Write(index, _ground[index], changed);
        }

        _towns = Minimap.Pictograms(_state, Viewer, Level).Where(p => p.Kind == MinimapPictogramKind.Town).ToList();
        _heroCells.Clear();
        PlaceHeroes(changed ?? []);
    }

    private void Write(int index, MinimapCell cell, ICollection<int>? changed)
    {
        if (_cells[index] != cell)
        {
            _cells[index] = cell;
            changed?.Add(index);
        }
    }

    private IEnumerable<int> CellsOf(KnownObject known)
    {
        foreach (var position in known.Cells())
        {
            if (position.Level == Level)
            {
                yield return IndexOf(position);
            }
        }
    }

    private KnownObject? Find(MapObjectId id) =>
        Viewer is { } viewer ? _state.Memory.Get(viewer, id) : _state.FindObject(id) is { } live ? KnownObject.Of(live) : null;

    private bool IsExplored(MapPosition position) => Viewer is not { } viewer || _state.Fog.IsExplored(viewer, position);

    private int IndexOf(MapPosition position) => (position.Y * _width) + position.X;
}
