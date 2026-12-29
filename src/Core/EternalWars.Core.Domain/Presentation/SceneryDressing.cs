using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// One model of a dressed scenery piece (ADR-554): where it stands from the piece's top-left tile's centre (<paramref name="X"/> east,
/// <paramref name="Y"/> south, in tiles), how far it is turned clockwise seen from above (<paramref name="Turn"/>, in turns), its size against
/// the model's own drawn size (<paramref name="Size"/>: 1 ± <see cref="SceneryDressing.SizeJitter"/>, times the part's own share) and whether
/// it is mirrored.
/// </summary>
public readonly record struct DressedModel(SceneryArtModel Model, float X, float Y, float Turn, float Size, bool Mirrored)
{
    public bool SnowCovered { get; init; }

    /// <summary>Linear multiplier for vertex-tinted surfaces. Independent of order and simulation draws.</summary>
    public float Brightness { get; init; } = 1f;
}

/// <summary>
/// Which nature models draw a scenery piece, and where (ADR-554). A look only, worked out from the piece and its tiles alone, so the same piece
/// always looks the same and nothing of it is saved:
/// <list type="bullet">
/// <item>a row with a model of its own (an obstacle) is that model on the piece's middle;</item>
/// <item>trees, forests, dead trees, bushes, mushrooms, bones and flower beds are dressed from the catalog: a model for every blocked cell, made
/// for that cell's ground and of the stand it grows in (<see cref="StandTiles"/>: most trees of a stand are of its one or two species, a few of
/// the others), so neighbouring pieces are mixed but read as woods of their ground, not as a random collection;</item>
/// <item>a group of trees gets more trees where four of its cells meet, and shrubs, logs and stones along its open sides; a lone tree now and
/// then a shrub or a stone at its foot; a dead tree a snag or a tangle;</item>
/// <item>every model is turned at random (one made to be seen from the front, <see cref="SceneryFacing.Front"/>, within
/// <see cref="FrontJitter"/> of the way the piece lies) and sized within <see cref="SizeJitter"/> of its size.</item>
/// </list>
/// Rows of other kinds (rocks, ponds, walls, ruins, mountains…) are not dressed: <see cref="Of"/> gives none, and the view draws them as before.
/// </summary>
public static class SceneryDressing
{
    /// <summary>The most a model's size differs from its own, either way (a tenth).</summary>
    public const float SizeJitter = 0.1f;

    /// <summary>The most a front-facing model is turned off the way its piece lies, either way, in turns (45°).</summary>
    public const float FrontJitter = 0.125f;

    /// <summary>Maximum turn for a multi-cell obstacle (about 7°). Hamlet buildings use <see cref="BuildingLayout"/>.</summary>
    public const float LyingJitter = 0.02f;

    /// <summary>The side of a stand, in tiles: the square whose trees are mostly of its one or two species.</summary>
    public const int StandTiles = 7;

    /// <summary>The shares of a stand's first species, then of its second; the rest are of any species the ground suits.</summary>
    public const float FirstShare = 0.55f;

    public const float SecondShare = 0.25f;

    /// <summary>
    /// The models a piece of <paramref name="definition"/> at <paramref name="position"/>, lying as <paramref name="footprint"/> and
    /// <paramref name="orientation"/> say, is drawn with; none for a row that is not dressed.
    /// </summary>
    public static IReadOnlyList<DressedModel> Of(AdventureMap map, MapObjectDefinition definition, MapPosition position, Footprint footprint,
        Orientation orientation, SceneryArt? art = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(footprint);
        art ??= SceneryArt.Default;
        var dressing = new Dressing(map, definition, position, footprint, orientation, art);
        if (art.OfRow(definition.Id) is { } own)
        {
            dressing.Own(own);
            return dressing.Pieces;
        }

        switch (SceneryTable.KindOf(definition))
        {
            case "tree" or "forest":
                dressing.Trees(definition.Id.Contains("pine", StringComparison.Ordinal) ? SceneryArt.Pine : SceneryArt.Tree);
                break;
            case "dead-tree":
                dressing.DeadTrees();
                break;
            case "bush":
                dressing.Bushes();
                break;
            case "mushrooms":
                dressing.Single(SceneryArt.Mushrooms);
                break;
            case "bones":
                dressing.Single(SceneryArt.Bones);
                break;
            case "flowers":
                dressing.Flowers();
                break;
        }

        return dressing.Pieces;
    }

    /// <summary>Whether a row is drawn from the catalog (<see cref="Of"/> gives models for it), not from its family models or boxes.</summary>
    public static bool Dresses(MapObjectDefinition definition, SceneryArt? art = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        art ??= SceneryArt.Default;
        return art.OfRow(definition.Id) is not null
            || SceneryTable.KindOf(definition) is "tree" or "forest" or "dead-tree" or "bush" or "mushrooms" or "bones" or "flowers";
    }

    internal static float Sample(MapPosition tile, int channel) =>
        Unit(Hash((uint)tile.X, (uint)tile.Y, (uint)tile.Level, 0xD5ED86F3UL), channel);

    /// <summary>A piece's models while they are worked out.</summary>
    private sealed class Dressing
    {
        private static readonly (int Dx, int Dy)[] Sides = [(0, -1), (1, 0), (0, 1), (-1, 0)];

        private readonly AdventureMap _map;
        private readonly MapObjectDefinition _definition;
        private readonly MapPosition _position;
        private readonly Footprint _footprint;
        private readonly Orientation _orientation;
        private readonly SceneryArt _art;
        private readonly List<(int Dx, int Dy)> _cells;
        private readonly HashSet<(int Dx, int Dy)> _blocked;

        public Dressing(AdventureMap map, MapObjectDefinition definition, MapPosition position, Footprint footprint, Orientation orientation, SceneryArt art)
        {
            (_map, _definition, _position, _footprint, _orientation, _art) = (map, definition, position, footprint, orientation, art);
            _cells = [.. footprint.OccupiedCells.Where(c => c.Cell == FootprintCell.Blocked).Select(c => (c.Dx, c.Dy))];
            if (_cells.Count == 0)
            {
                _cells.Add((0, 0));
            }

            _blocked = [.. _cells];
        }

        public List<DressedModel> Pieces { get; } = [];

        /// <summary>
        /// Centre the model on its footprint. Hamlet buildings keep their facing even on one cell (ADR-811).
        /// Other single-cell models follow their facing. Larger pieces can turn end for end or, on a square, by quarters.
        /// </summary>
        public void Own(SceneryArtModel model)
        {
            var snow = _cells.Count(c => SnowCover.Frozen(Ground(_position.Offset(c.Dx, c.Dy)))) * 2 > _cells.Count;
            var draw = Draw(0, 0, 1);
            var (x, y) = ((_footprint.Width - 1) / 2f, (_footprint.Height - 1) / 2f);
            var hamlet = _definition.Id.StartsWith("scenery.hamlet.", StringComparison.Ordinal);
            if (!hamlet && _footprint.Width * _footprint.Height == 1)
            {
                Add(model, x, y, draw, 1f, snow);
                return;
            }

            var quarters = model.Facing == SceneryFacing.Front ? 0 : (int)(Unit(draw, 6) * (_footprint.Width == _footprint.Height ? 4 : 2)) * (_footprint.Width == _footprint.Height ? 1 : 2);
            // A full-size workshop has less spare room for the corners of its two-cell yard.
            var tight = model.Scale > 0.9f && model.Model.StartsWith("workshop_", StringComparison.Ordinal);
            var variation = hamlet
                ? BuildingLayout.DegreesAt(_position) * (tight ? 6f / BuildingLayout.MaxDegrees : 1f) / 360f
                : Spread(draw, 4, LyingJitter);
            var turn = (_orientation.Turns + quarters) / 4f + variation;
            var size = 1f + Spread(draw, 5, tight ? 0.04f : SizeJitter);
            Pieces.Add(new DressedModel(model, x, y, turn - MathF.Floor(turn), size, model.Facing == SceneryFacing.Front && _orientation.Mirrored)
            {
                SnowCovered = snow,
            });
        }

        /// <summary>A tree on every blocked cell; a group's corners filled and its open sides grown over; a lone tree's foot now and then.</summary>
        public void Trees(string dress)
        {
            var group = _cells.Count >= 4;
            foreach (var (dx, dy) in _cells)
            {
                var draw = Draw(dx, dy, 1);
                var open = Open(dx, dy);
                var reach = _cells.Count == 1 ? 0.1f : 0.18f;
                var x = dx + Spread(draw, 2, reach);
                var y = dy + Spread(draw, 3, reach);
                // Pull trunks back from an exposed lip. Leave room for a lower layer at the edge.
                foreach (var side in open)
                {
                    x -= side.Dx * 0.08f;
                    y -= side.Dy * 0.08f;
                }

                Grow(dress, dx, dy, x, y, draw, 1f);

                if (group && _blocked.Contains((dx + 1, dy)) && _blocked.Contains((dx, dy + 1)) && _blocked.Contains((dx + 1, dy + 1)))
                {
                    // Leave small breaks in the canopy. The lower growth still fills blocked ground.
                    var gap = Unit(draw, 6);
                    if (gap < 0.55f)
                    {
                        Grow(gap < 0.36f ? dress : SceneryArt.Undergrowth, dx, dy,
                            dx + 0.5f + Spread(draw, 7, 0.1f), dy + 0.5f + Spread(draw, 8, 0.1f), Draw(dx, dy, 2), 0.85f);
                    }
                }

                if (_cells.Count == 1)
                {
                    // A lone tree: a shrub (one in five) or a stone or log (one in ten) at its foot.
                    var roll = Unit(draw, 9);
                    if (roll < 0.3f && open.Count > 0)
                    {
                        var side = open[(int)(Unit(draw, 10) * open.Count) % open.Count];
                        Foot(roll < 0.2f ? SceneryArt.Undergrowth : SceneryArt.Accent, dx, dy, side, Draw(dx, dy, 3), roll < 0.2f ? 0.7f : 0.75f);
                    }

                    continue;
                }

                // Young growth favours sheltered pockets. Thin it on steep faces and exposed ledges.
                var tile = _position.Offset(dx, dy);
                var patch = Sample(new MapPosition(tile.X / 3, tile.Y / 3, tile.Level), 23);
                var cover = 0.19f + (0.32f * patch);
                for (var i = 0; i < open.Count; i++)
                {
                    var sideDraw = Draw(dx, dy, 10 + i);
                    var roll = Unit(sideDraw, 0);
                    var side = open[i];
                    var drop = _map.Contains(tile) ? _map.GroundHeightAt(tile) -
                        _map.GroundHeightAt(tile.Level, tile.X + side.Dx * 0.5f, tile.Y + side.Dy * 0.5f) : 0f;
                    var chance = cover - Math.Clamp(drop, -0.1f, 0.18f);
                    if (roll < chance)
                    {
                        Foot(SceneryArt.Undergrowth, dx, dy, side, sideDraw, 0.56f + (0.36f * patch));
                    }
                    else if (roll < chance + 0.1f)
                    {
                        Foot(SceneryArt.Accent, dx, dy, side, sideDraw, 0.64f);
                    }
                }
            }
        }

        /// <summary>A dead tree on every blocked cell, a snag, stump or tangle at the foot of one in five.</summary>
        public void DeadTrees()
        {
            foreach (var (dx, dy) in _cells)
            {
                var draw = Draw(dx, dy, 1);
                Grow(SceneryArt.DeadTree, dx, dy, dx + Spread(draw, 2, 0.15f), dy + Spread(draw, 3, 0.15f), draw, 1f);
                var open = Open(dx, dy);
                if (open.Count > 0 && Unit(draw, 9) < 0.2f)
                {
                    Foot(SceneryArt.DeadAccent, dx, dy, open[(int)(Unit(draw, 10) * open.Count) % open.Count], Draw(dx, dy, 3), 0.8f);
                }
            }
        }

        /// <summary>One shrub on a cell, or two smaller ones side by side.</summary>
        public void Bushes()
        {
            foreach (var (dx, dy) in _cells)
            {
                var draw = Draw(dx, dy, 1);
                if (Unit(draw, 9) < 0.5f)
                {
                    Grow(SceneryArt.Bush, dx, dy, dx + Spread(draw, 2, 0.08f), dy + Spread(draw, 3, 0.08f), draw, 1.05f);
                    continue;
                }

                var across = Unit(draw, 10) < 0.5f;
                var (ox, oy) = across ? (0.2f, 0.08f) : (0.08f, 0.2f);
                Grow(SceneryArt.Bush, dx, dy, dx - ox, dy - oy, Draw(dx, dy, 2), 0.82f);
                Grow(SceneryArt.Bush, dx, dy, dx + ox, dy + oy, Draw(dx, dy, 3), 0.82f);
            }
        }

        /// <summary>One model of <paramref name="dress"/> on every blocked cell (mushrooms, bones).</summary>
        public void Single(string dress)
        {
            foreach (var (dx, dy) in _cells)
            {
                var draw = Draw(dx, dy, 1);
                Grow(dress, dx, dy, dx + Spread(draw, 2, 0.08f), dy + Spread(draw, 3, 0.08f), draw, 1f);
            }
        }

        /// <summary>A bed of seven flowering plants on every blocked cell.</summary>
        public void Flowers()
        {
            foreach (var (dx, dy) in _cells)
            {
                for (var slot = 0; slot < 7; slot++)
                {
                    var draw = Draw(dx, dy, 20 + slot);
                    Grow(SceneryArt.Flower, dx, dy, dx + Spread(draw, 2, 0.36f), dy + Spread(draw, 3, 0.36f), draw, 1f);
                }
            }
        }

        /// <summary>The sides of a cell no blocked cell of the piece lies on.</summary>
        private List<(int Dx, int Dy)> Open(int dx, int dy) => [.. Sides.Where(s => !_blocked.Contains((dx + s.Dx, dy + s.Dy)))];

        /// <summary>A model of <paramref name="dress"/> at the foot of cell (<paramref name="dx"/>, <paramref name="dy"/>), toward <paramref name="side"/>.</summary>
        private void Foot(string dress, int dx, int dy, (int Dx, int Dy) side, ulong draw, float size)
        {
            var along = Spread(draw, 2, 0.22f);
            var (x, y) = (dx + (side.Dx * 0.36f) + (side.Dy * along), dy + (side.Dy * 0.36f) + (side.Dx * along));
            Grow(dress, dx, dy, x, y, draw, size);
        }

        /// <summary>A model of <paramref name="dress"/> for cell (<paramref name="dx"/>, <paramref name="dy"/>)'s ground and stand, at (x, y).</summary>
        private void Grow(string dress, int dx, int dy, float x, float y, ulong draw, float size)
        {
            var tile = _position.Offset(dx, dy);
            var terrain = Ground(tile);
            if (SnowCover.Frozen(terrain) && dress == SceneryArt.Tree)
            {
                dress = SceneryArt.Pine;
            }

            if (Choose(dress, terrain, tile, draw) is { } model)
            {
                Add(model, x, y, draw, size, SnowCover.Frozen(terrain));
            }
        }

        private TerrainType Ground(MapPosition tile) => _map.Contains(tile) ? _map.GetTerrain(tile)
            : _definition.Terrains.Count > 0 ? _definition.Terrains[0] : TerrainType.Grass;

        private void Add(SceneryArtModel model, float x, float y, ulong draw, float size, bool snow)
        {
            var front = model.Facing == SceneryFacing.Front;
            var turn = front ? (_orientation.Turns / 4f) + Spread(draw, 4, FrontJitter) : Unit(draw, 4);
            turn -= MathF.Floor(turn);
            var jitter = 1f + Spread(draw, 5, SizeJitter);
            Pieces.Add(new DressedModel(model, x, y, turn, size * jitter, front && _orientation.Mirrored)
            {
                SnowCovered = snow,
                // Use a separate part of the existing tile/level/slot draw. Leave directed and special art alone.
                Brightness = !front && model.Role is SceneryRole.Tree or SceneryRole.DeadTree or SceneryRole.Shrub
                    ? 1f + Spread(draw, 13, 0.05f) : 1f,
            });
        }

        /// <summary>
        /// A model of <paramref name="dress"/> for a tile of <paramref name="terrain"/>: the stand's first species, its second, or any the ground
        /// suits by weight (a pine row's conifers, else any tree; a ground none suits draws from all).
        /// </summary>
        private SceneryArtModel? Choose(string dress, TerrainType terrain, MapPosition tile, ulong draw)
        {
            var pool = _art.Dressing(dress, terrain);
            if (pool.Count == 0 && terrain == TerrainType.Ice)
            {
                pool = _art.Dressing(dress, TerrainType.Snow);
            }

            if (pool.Count == 0 && dress == SceneryArt.Pine)
            {
                pool = _art.Dressing(SceneryArt.Tree, terrain);
            }

            if (pool.Count == 0)
            {
                pool = _art.Dressing(dress == SceneryArt.Pine ? SceneryArt.Tree : dress);
            }

            if (pool.Count == 0)
            {
                return null;
            }

            var stand = Hash((ulong)(uint)(tile.X / StandTiles), (ulong)(uint)(tile.Y / StandTiles), (ulong)(uint)tile.Level, Salt(dress) ^ ((ulong)terrain * 0x9E37UL));
            var roll = Unit(draw, 11);
            return roll < FirstShare ? Weighted(pool, Unit(stand, 0))
                : roll < FirstShare + SecondShare ? Weighted(pool, Unit(stand, 1))
                : Weighted(pool, Unit(draw, 12));
        }

        /// <summary>The random draws of slot <paramref name="slot"/> of cell (<paramref name="dx"/>, <paramref name="dy"/>), from the tile alone.</summary>
        private ulong Draw(int dx, int dy, int slot)
        {
            var tile = _position.Offset(dx, dy);
            return Hash((ulong)(uint)tile.X, (ulong)(uint)tile.Y, (ulong)(uint)tile.Level, ((ulong)(uint)slot * 0xD1B54A32D192ED03UL) ^ 0x5EC0D5EEDUL);
        }
    }

    private static SceneryArtModel Weighted(IReadOnlyList<SceneryArtModel> pool, float unit)
    {
        var total = 0;
        foreach (var model in pool)
        {
            total += model.Weight;
        }

        var pick = unit * total;
        foreach (var model in pool)
        {
            if (pick < model.Weight)
            {
                return model;
            }

            pick -= model.Weight;
        }

        return pool[^1];
    }

    /// <summary>A number in (-<paramref name="reach"/>, <paramref name="reach"/>) from part <paramref name="part"/> of a draw.</summary>
    private static float Spread(ulong draw, int part, float reach) => ((Unit(draw, part) * 2) - 1) * reach;

    /// <summary>A number in [0, 1) from the bits of <paramref name="draw"/> mixed with <paramref name="part"/>.</summary>
    private static float Unit(ulong draw, int part) => (Mix(draw ^ ((ulong)(part + 1) * 0xBF58476D1CE4E5B9UL)) >> 40) / (float)(1 << 24);

    private static ulong Hash(ulong x, ulong y, ulong level, ulong salt) =>
        Mix((x * 0x9E3779B97F4A7C15UL) ^ Mix((y * 0xC2B2AE3D27D4EB4FUL) ^ Mix((level * 0x165667B19E3779F9UL) ^ salt)));

    /// <summary>A stable number for a word (FNV-1a): the same every run, unlike <see cref="string.GetHashCode()"/>.</summary>
    private static ulong Salt(string text)
    {
        var hash = 0xCBF29CE484222325UL;
        foreach (var c in text)
        {
            hash = (hash ^ c) * 0x100000001B3UL;
        }

        return hash;
    }

    /// <summary>SplitMix64's finaliser.</summary>
    private static ulong Mix(ulong z)
    {
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
