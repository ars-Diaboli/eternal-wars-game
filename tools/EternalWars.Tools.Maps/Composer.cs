using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Tools.Maps;

/// <summary>
/// Puts one map together from its recipe (<see cref="Atlas"/>). The recipe draws the land and names its places; the composer finds each place the
/// nearest tile where it fits, leads roads and rivers over the ground, keeps a way open to everything, stocks the regions with finds and guards and
/// dresses what is left. The same recipe always gives the same map. The result is an ordinary map file: what ships is the file.
/// </summary>
internal sealed partial class Composer
{
    private readonly ulong _seed;
    private readonly Use[][,] _use;
    private readonly List<Placed> _placed = [];
    private readonly List<MapObjectDocument> _objects = [];
    private readonly Dictionary<int, Placed> _siteGuards = [];

    /// <summary>Keep the original lots of recipes with exact scenery coordinates. Their buildings still use the current catalog.</summary>
    public bool FixedPlots { get; init; }

    private MapObjectDefinition Plot(string id, string? creature = null)
    {
        var site = Content.Objects.Get(id);
        if (FixedPlots) return BuiltInMapObjects.Legacy(site);
        return creature is null ? site : BuiltInMapObjects.DwellingFor(site, creature);
    }

    /// <summary>The entrances where a hero's route ends (<see cref="Core.Domain.Editing.MapConnectivity"/>): nothing leads on through them.</summary>
    private readonly HashSet<MapPosition> _doors = [];

    public Composer(string name, string description, int width, int height, TerrainType ground, int levels = 1)
    {
        Map = new AdventureMap(width, height, levels, ground) { Name = name, Description = description };
        _seed = Draw.Named(name);
        _use = [.. Enumerable.Range(0, levels).Select(_ => new Use[width, height])];
    }

    /// <summary>What a tile is taken for.</summary>
    [Flags]
    private enum Use : byte
    {
        None = 0,

        /// <summary>A blocked cell of an object.</summary>
        Body = 1,

        /// <summary>The interaction point, including sites visited from beside it.</summary>
        Entrance = 2,

        /// <summary>Kept clear beside an entrance, so it can be reached and seen.</summary>
        Apron = 4,

        /// <summary>A way that has to stay open.</summary>
        Way = 8,

        /// <summary>Beside a monster.</summary>
        Guarded = 16,
    }

    public AdventureMap Map { get; }

    public int Width => Map.Width;

    public int Height => Map.Height;

    /// <summary>The level the recipe works on: 0 the surface, 1 the underground.</summary>
    public int Level { get; set; }

    /// <summary>What went wrong: a place that found no room, a way that does not exist. The map is not written while there is any.</summary>
    public List<string> Problems { get; } = [];

    private static ContentCatalogs Content => ContentCatalogs.Default;

    private TerrainType Ground(MapPosition p) => Map.GetTerrain(p);

    private void Set(MapPosition p, TerrainType terrain) => Map.SetTerrain(p, terrain);

    private bool Contains(MapPosition p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

    private bool Passable(MapPosition p) => Contains(p) && Content.Terrains.IsPassable(Ground(p));

    private IEnumerable<MapPosition> Tiles() => Map.Positions(Level);

    /// <summary>Whether a hero walks on over the object once it is beaten or picked up.</summary>
    private static bool Clears(MapObjectDefinition definition) =>
        definition.Kind is MapObjectKind.Monster or MapObjectKind.ResourcePile or MapObjectKind.TreasureChest or MapObjectKind.Artifact;

    private Use UseOf(MapPosition p) => Contains(p) ? _use[p.Level][p.X, p.Y] : Use.Body;

    private bool Is(MapPosition p, Use any) => (UseOf(p) & any) != 0;

    private void Mark(MapPosition p, Use use)
    {
        if (Contains(p))
        {
            _use[p.Level][p.X, p.Y] |= use;
        }
    }

    private bool OnRoad(MapPosition p) => Map.GetRoad(p) != RoadType.None;

    private bool InRiver(MapPosition p) => Map.GetRiver(p) != RiverType.None;

    /// <summary>
    /// Which of the many ways to stock the same land is taken: another lot moves the finds, not the land. <see cref="Atlas"/> names the lot
    /// that treats a map's starts most alike.
    /// </summary>
    public int Lot { get; set; }

    /// <summary>The seed of a part of the map by its name.</summary>
    private ulong Part(string name) => _seed ^ Draw.Named($"{Level}/{name}");

    /// <summary>The seed of something that the lot decides.</summary>
    private ulong Drawn(string name) => Part($"{name} of lot {Lot}");

    private static IEnumerable<MapPosition> Around(MapPosition p)
    {
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                if ((dx, dy) != (0, 0))
                {
                    yield return p.Offset(dx, dy);
                }
            }
        }
    }

    private static readonly (int Dx, int Dy, double Away)[] Spiral =
        [.. from dy in Enumerable.Range(-24, 49) from dx in Enumerable.Range(-24, 49) let away = Math.Sqrt((dx * dx) + (dy * dy)) orderby away, dy, dx select (dx, dy, away)];

    /// <summary>An object on the map: its row in the catalogue, where it stands and the tile it is visited on.</summary>
    internal sealed record Placed(int Id, MapObjectDefinition Definition, MapPosition At, MapPosition Entrance)
    {
        public bool IsPickup => Definition.Footprint.OccupiedCells.Count == 1 && Definition.Kind != MapObjectKind.Monster;
    }
}
