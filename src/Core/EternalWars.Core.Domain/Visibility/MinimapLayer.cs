using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Visibility;

/// <summary>
/// The minimap of one level through a viewer, as <see cref="Minimap.Build"/> and <see cref="Minimap.Pictograms"/> give it, kept up to date
/// change by change: a front-end notes what its events named (<see cref="TilesChanged"/>, <see cref="ObjectsChanged"/>,
/// <see cref="HeroesChanged"/>) and <see cref="Apply"/> reads again, from the state as it is then, only the cells those reach.
/// </summary>
/// <remarks>
/// The object under each cell lets a sight change refresh a site's symbol even when its flag stayed the same. A cell shared by two remembered
/// objects takes the one a whole build marks last, so a change to their coverage builds the level whole.
/// </remarks>
public sealed class MinimapLayer
{
    private readonly GameState _state;
    private readonly int _width;
    private readonly MinimapCell[] _cells;
    private readonly KnownObject?[] _cover;
    private readonly HashSet<int> _shared = [];
    private readonly SortedDictionary<int, MinimapPictogram> _sites = [];

    /// <summary>The objects drawn on this level, as they were drawn.</summary>
    private readonly Dictionary<MapObjectId, KnownObject> _drawn = [];

    private readonly List<int> _heroCells = [];
    private readonly List<MinimapPictogram> _flags = [];
    private readonly HashSet<MapObjectId> _objects = [];
    private readonly HashSet<int> _dirty = [];
    private bool _heroes;

    public MinimapLayer(GameState state, PlayerId? viewer, int level)
    {
        ArgumentNullException.ThrowIfNull(state);
        _state = state;
        Viewer = viewer;
        Level = level;
        _width = state.Map.Width;
        _cells = new MinimapCell[state.Map.Width * state.Map.Height];
        _cover = new KnownObject?[_cells.Length];
        BuildWhole(null);
    }

    public PlayerId? Viewer { get; private set; }

    public int Level { get; private set; }

    /// <summary>Reuse this map's buffers on a viewer or level switch. Report every pixel the caller must rewrite.</summary>
    public bool TryRebuild(GameState state, PlayerId? viewer, int level, ICollection<int> changed)
    {
        if (state != _state || _width != state.Map.Width || _cells.Length != _width * state.Map.Height)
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

    /// <summary>Whether the last update changed the terrain, paths, trees or fog. Moving a marker alone leaves the chart intact.</summary>
    public bool GroundChanged { get; private set; }

    /// <summary>How many times it was built whole (for tests).</summary>
    internal int WholeBuilds { get; private set; }

    /// <summary>As <see cref="Minimap.Pictograms"/> gives them. A hero-only update keeps this snapshot when all visible flags match.</summary>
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
            case KnownObjectsChanged known:
                if (Viewer is null || known.Player == Viewer)
                {
                    ObjectsChanged(known.Objects);
                }

                return true;
            case HeroMoved or HeroTeleported or HeroDefeated or HeroDismissed or HeroPlaced or HeroRemoved or HeroRepositioned
                or HeroHired or HeroFreed or HeroEnteredGarrison or HeroLeftGarrison or MapEventHeroGiven or HeroStatusGained or HeroStatusesExpired:
                HeroesChanged();
                return true;
            case MapObjectPlaced or MapObjectRemoved or MapObjectMoved or MapObjectChanged or ObjectOwnerChanged:
                if (Viewer is null) // with a viewer, its memory's changes come as KnownObjectsChanged
                {
                    ObjectsChanged([LiveObject(e)]);
                }

                return true;
            default:
                return NoteGround(e);
        }
    }

    private bool NoteGround(IEvent e)
    {
        switch (e)
        {
            case TilesRevealed revealed:
                if (revealed.Player == Viewer)
                {
                    TilesChanged(revealed.Positions);
                }

                return true;
            case SightChanged sight:
                if (sight.Player == Viewer)
                {
                    TilesChanged(sight.Entered);
                    TilesChanged(sight.Left);
                }

                return true;
            case TerrainPainted terrain:
                TilesChanged(terrain.Positions);
                return true;
            case RoadsPainted roads:
                TilesChanged(roads.Positions);
                return true;
            case RiversPainted rivers:
                TilesChanged(rivers.Positions);
                return true;
            case GroundHeightsChanged heights:
                if (heights.Level == Level && !heights.Area.IsEmpty)
                {
                    var area = heights.Area.Clip(_state.Map);
                    for (var y = Math.Max(0, area.Top - 1); y <= Math.Min(area.Bottom, _state.Map.Height - 1); y++)
                    {
                        for (var x = Math.Max(0, area.Left - 1); x <= Math.Min(area.Right, _width - 1); x++)
                        {
                            _dirty.Add((y * _width) + x);
                        }
                    }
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
        typeof(RoadsPainted), typeof(RiversPainted), typeof(GroundHeightsChanged), typeof(HeroRepositioned),
        typeof(HeroHired), typeof(HeroFreed), typeof(HeroEnteredGarrison), typeof(HeroLeftGarrison), typeof(MapEventHeroGiven),
        typeof(HeroStatusGained), typeof(HeroStatusesExpired),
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
                _dirty.Add(IndexOf(position));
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
        GroundChanged = false;
        if (_dirty.Count == 0 && _objects.Count == 0 && !_heroes)
        {
            return false;
        }

        var sitesChanged = _objects.Count > 0;
        if (sitesChanged && !PlaceObjects())
        {
            BuildWhole(changed);
            return true;
        }

        // A sight change need not change the stored snapshot of a site. Its symbol still switches between live and remembered.
        if (Viewer.HasValue && _shared.Overlaps(_dirty))
        {
            BuildWhole(changed);
            return true;
        }

        _heroes = false;
        _dirty.UnionWith(_heroCells);
        foreach (var index in _dirty)
        {
            WriteGround(index, changed);
            if (_cover[index] is { } known && Minimap.Site(_state, Viewer, known) is { } symbol)
            {
                sitesChanged |= !_sites.TryGetValue(known.Id.Value, out var previous) || symbol != previous;
                _sites[known.Id.Value] = symbol;
            }
        }

        _dirty.Clear();
        PlaceHeroes(changed, sitesChanged);
        return true;
    }

    /// <summary>
    /// The noted objects' cells: freed where they were drawn, taken where they are known now. False when a cell they reach is shared by two
    /// objects (the order of a whole build decides it).
    /// </summary>
    private bool PlaceObjects()
    {
        foreach (var id in _objects)
        {
            if (_drawn.Remove(id, out var old))
            {
                _sites.Remove(id.Value);
                foreach (var index in CellsOf(old))
                {
                    if (_shared.Contains(index))
                    {
                        return false;
                    }

                    _cover[index] = null;
                    _dirty.Add(index);
                }
            }
        }

        foreach (var id in _objects)
        {
            if (Find(id) is { } known && known.Position.Level == Level)
            {
                _drawn[id] = known;
                foreach (var index in CellsOf(known))
                {
                    if (_cover[index] is not null)
                    {
                        return false;
                    }

                    _cover[index] = known;
                    _dirty.Add(index);
                }
            }
        }

        _objects.Clear();
        return true;
    }

    /// <summary>The heroes over the ground, as <see cref="Minimap.Build"/> marks them (the last of a cell's heroes shows), and their pictograms.</summary>
    private void PlaceHeroes(ICollection<int> changed, bool sitesChanged)
    {
        _flags.Clear();
        _heroCells.Clear();
        foreach (var hero in _state.Heroes)
        {
            if (hero.Position.Level != Level || (Viewer is { } viewer && !_state.CanSee(viewer, hero)))
            {
                continue;
            }

            var index = IndexOf(hero.Position);
            Write(index, _cells[index] with { Marker = MinimapMarker.Hero, Owner = hero.Owner }, changed);
            _heroCells.Add(index);
            _flags.Add(Minimap.Flag(hero));
        }

        if (sitesChanged || !SameFlags())
        {
            Pictograms = [.. _sites.Values, .. _flags];
        }
    }

    private bool SameFlags()
    {
        if (Pictograms.Count != _sites.Count + _flags.Count)
        {
            return false;
        }

        for (var i = 0; i < _flags.Count; i++)
        {
            if (_flags[i] != Pictograms[_sites.Count + i])
            {
                return false;
            }
        }

        return true;
    }

    private void BuildWhole(ICollection<int>? changed)
    {
        WholeBuilds++;
        GroundChanged = false;
        _dirty.Clear();
        _objects.Clear();
        _heroes = false;
        _drawn.Clear();
        _sites.Clear();
        _shared.Clear();
        Array.Clear(_cover);

        foreach (var known in Viewer is { } viewer ? _state.Memory.Of(viewer) : _state.Objects.Select(KnownObject.Of))
        {
            if (known.Position.Level != Level)
            {
                continue;
            }

            _drawn[known.Id] = known;
            if (Minimap.Site(_state, Viewer, known) is { } symbol)
            {
                _sites[known.Id.Value] = symbol;
            }

            foreach (var index in CellsOf(known))
            {
                if (_cover[index] is not null)
                {
                    _shared.Add(index);
                }

                _cover[index] = known;
            }
        }

        for (var index = 0; index < _cells.Length; index++)
        {
            WriteGround(index, changed);
        }

        PlaceHeroes(changed ?? [], sitesChanged: true);
    }

    private void WriteGround(int index, ICollection<int>? changed)
    {
        var position = new MapPosition(index % _width, index / _width, Level);
        var cell = Minimap.Ground(_state, Viewer, position);
        Write(index, _cover[index] is { } known ? Minimap.Mark(cell, known) : cell, changed);
    }

    private void Write(int index, MinimapCell cell, ICollection<int>? changed)
    {
        var previous = _cells[index];
        if (previous != cell)
        {
            if (!GroundChanged && previous with { Marker = cell.Marker, Owner = cell.Owner } != cell)
            {
                GroundChanged = true;
            }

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

    private int IndexOf(MapPosition position) => (position.Y * _width) + position.X;
}
