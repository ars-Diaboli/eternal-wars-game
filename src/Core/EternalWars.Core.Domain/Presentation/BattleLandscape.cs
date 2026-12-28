using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Visual dressing in world units from the field's far left corner. No queries of the surrounding map (ADR-736).</summary>
public sealed class BattleLandscape
{
    private readonly uint _key;
    private readonly float _width;
    private const float Depth = BattleState.Height * CellSize;
    public const float CellSize = 0.5f;

    public BattleLandscape(TerrainType terrain, MapPosition location, int columns, bool ambush, SiegeLayout? siege,
        IReadOnlyList<BattleObstacle>? obstacles = null)
    {
        _width = columns * CellSize;
        Terrain = BattleBiome.Surface(terrain);
        Art = BattleBiome.Of(Terrain);
        Family = SceneryFamilies.Of(Terrain);
        Town = siege?.Town;
        Fort = siege?.FortLevel ?? 0;
        var key = Mix(1, (int)terrain, location.X, location.Y);
        key = Mix(key, location.Level, columns, BattleState.Height);
        foreach (var c in siege?.Town?.Value ?? string.Empty)
        {
            key = Mix(key, c, 0, 0);
        }

        _key = Mix(key, ambush ? 1 : 0, Fort, 0);
        Ground = new BattleGroundPattern(this, _width, Depth, obstacles ?? []);
    }

    public TerrainType Terrain { get; }
    public BattleBiome Art { get; }
    public string Family { get; }
    public TownTypeId? Town { get; }
    public int Fort { get; }
    public BattleGroundPattern Ground { get; }
    // The defender's yard has its own dark paving, even when the attacking army stands on snow.
    public int BrightColumns => !BattleBiome.Bright(Terrain) ? 0
        : Fort > 0 ? SiegeRules.WallX : (int)(_width / CellSize);

    public float Pattern => Sample(0, 0, 0) * 100;

    // Share the foot of the west landmark with the ground treatment.
    internal const float LandmarkX = -3.55f;
    internal float LandmarkZ => (Terrain == TerrainType.Subterranean ? 5.4f : 4.4f) + Sample(7, 0, 0) * 2.2f;
    private float FlankZ => LandmarkZ < 5.5f ? 7.6f : 3.2f;

    // Width previews only request art. Build the height samples once the player commits.
    private BattleRelief? _relief;
    public BattleRelief Relief => _relief ??= new BattleRelief(this, _width, Depth);

    public readonly record struct Prop(string Model, float X, float Z, float Size, float Turn, bool Casts, bool Pressed = false)
    {
        // A batch uses its largest scale. Do not let verge plants choose the detail
        // of the tiny litter scattered across the playable area.
        public bool Fine => Pressed || Size < 0.1f;
    }

    // Independent samples keep the same grove when an actor moves, a wall falls or a quality tier omits small plants.
    private static uint Mix(uint key, int group, int item, int channel)
    {
        unchecked
        {
            var h = key ^ ((uint)group * 0x9e3779b9u) ^ ((uint)item * 0x85ebca6bu) ^ ((uint)channel * 0xc2b2ae35u);
            h = (h ^ (h >> 16)) * 0x7feb352du;
            h = (h ^ (h >> 15)) * 0x846ca68bu;
            return h ^ (h >> 16);
        }
    }

    internal float Sample(int group, int item, int channel) => (Mix(_key, group, item, channel) >> 8) / 16777216f;

    /// <summary>Leave an apron for machines on either side, the two towers, the keep and the defender's street.</summary>
    public bool Fits(float x, float z, float size)
    {
        var pad = (size * 0.5f) + 0.65f;
        if (x > -1 - pad && x < _width + 1 + pad && z > -pad && z < Depth + pad)
        {
            return false;
        }

        if (Fort == 3 && Math.Abs(x - ((SiegeRules.WallX + 0.5f) * CellSize)) < pad + CellSize &&
            z > -1 - pad && z < Depth + 1 + pad)
        {
            return false;
        }

        // Every level has a paved yard and outlying houses beyond the north and south edges.
        return Fort == 0 || x + pad < SiegeRules.WallX * CellSize;
    }

    /// <summary>One-unit ridge segments with a half-unit cap for odd lengths. Both ends stay in the cliff.</summary>
    public static IEnumerable<(float Center, float Length)> CliffSpans(int rows)
    {
        for (var start = 0; start < rows; start += 2)
        {
            var length = Math.Min(2, rows - start) * CellSize;
            yield return ((start * CellSize) + (length / 2), length);
        }
    }

    public IEnumerable<Prop> Surround(bool sparse) =>
        Skyline(sparse).Concat(Approach(sparse)).Concat(Outcrops(sparse))
            .Concat(Understory(sparse)).Concat(NearBank(sparse)).Concat(GroundCover(sparse));

    private IEnumerable<Prop> Skyline(bool sparse)
    {
        // Keep the seaward side open. Elsewhere the distant skyline follows two
        // shoulders with a saddle between them, rather than a continuous tree line.
        for (var i = 0; i < 68; i++)
        {
            var back = i < 40;
            if (back && Terrain == TerrainType.Beach) continue;
            var x = back ? (_width / 2) + ((Sample(1, i, 0) - 0.5f) * 46)
                : i % 2 == 0 ? -3f - (Sample(1, i, 0) * 7) : _width + 3f + (Sample(1, i, 0) * 7);
            var z = back ? -2.6f - (Sample(1, i, 1) * 13) : (Sample(1, i, 1) * 11) - 2;
            if (Terrain == TerrainType.Beach && z < 0) continue;
            if (Family != SceneryFamilies.Deep && Math.Abs(x - _width * 0.5f) < 2.2f - z * 0.14f) continue;
            var size = 1.65f + (Sample(1, i, 2) * 2.45f);
            if (!Fits(x, z, size) || sparse && i % 3 == 0 || Sample(1, i, 4) * 100 >= Art.Density)
            {
                continue;
            }

            // Leave room for the authored groups, especially behind tall cave spires.
            if (!back && Art.Flank != null && Math.Abs(z - (x < 0 ? LandmarkZ : FlankZ)) < 2.2f + size / 2 &&
                (x < 0 ? -x : x - _width) < 5 + size / 2) continue;
            var model = i % 5 == 0 && Art.Flank == null ? Art.Landmark : Art.Skyline;
            if (Terrain == TerrainType.Grass && i % 5 is 1 or 2)
            {
                model = "tree_norway_spruce";
            }

            yield return new(model, x, z, size, Sample(1, i, 3) * 6.28f, z > -6 && x > -5);
        }
    }

    private IEnumerable<Prop> Approach(bool sparse) =>
        Art.Flank is { } flank ? Landmarks(flank, sparse) : Clearing(sparse);

    private IEnumerable<Prop> Clearing(bool sparse)
    {
        // Pull one shoulder into the meadow and wrap the clearing on both sides.
        var forest = Terrain == TerrainType.ForestFloor;
        var west = Fort > 0 || Sample(17, 0, 0) < 0.5f;
        for (var i = 0; i < (forest ? 6 : 3); i++)
        {
            var left = i < 3 ? west : !west;
            if (!left && Fort > 0 || sparse && i % 3 == 2) continue;
            var span = (forest ? 3.4f : 2.45f) + 1.15f * Sample(17, i, 1);
            var x = 1.72f + span * 0.5f + Sample(17, i, 2) * 1.35f;
            if (left && i % 3 == 1) x += 1.48f;
            var z = (i % 3) * 4.65f + Sample(17, i, 3) * 1.8f - 0.9f;
            x = left ? -x : _width + x;
            if (Fits(x, z, span))
                yield return new(i % 3 == 0 ? Art.Landmark : Art.Skyline, x, z, span, Sample(17, i, 4) * MathF.Tau, true);
        }
    }

    private IEnumerable<Prop> Landmarks(string flank, bool sparse)
    {
        yield return new(Art.Landmark, LandmarkX, LandmarkZ, 3.7f, -0.25f, true);
        if (Fort == 0)
            yield return new(flank, _width + 3.04f, FlankZ, 2.55f, 0.3f + Sample(7, 1, 0) * 0.6f, true);

        // Offset the two shoulders along the approach. Let a tree or spire rise
        // behind the smaller group and trail brush, scree and litter towards the ranks.
        for (var side = 0; side < (Fort == 0 ? 2 : 1); side++)
        {
            var west = side == 0;
            var z = west ? LandmarkZ : FlankZ;
            var x = west ? -4.25f : _width + 3.9f;
            yield return new(Art.Skyline, x, z - 3.1f, west ? 2.55f : 3.2f, Sample(7, side, 1) * MathF.Tau, true);
            for (var j = 0; j < (sparse ? 6 : 12); j++)
            {
                var n = side * 12 + j;
                var drift = (j % 6 + Sample(18, n, 0)) / 6;
                var offset = 2.18f + (1 - drift) * 0.85f + Sample(18, n, 1) * 0.8f;
                var px = west ? -offset : _width + offset;
                var pz = z + (west ? 1.65f : 1.15f) + drift * 3.35f;
                var model = j == 0 ? Art.Small : j is 1 or 3 or 8 ? Art.Brush : j % 2 == 0 ? Art.Tuft : Art.Litter;
                var span = j == 0 ? 1.32f : model == Art.Brush ? 0.65f + Sample(18, n, 2) * 0.45f
                    : 0.22f + (1 - drift) * 0.28f;
                if (Fits(px, pz, span))
                    yield return new(model, px, pz, span, Sample(18, n, 3) * MathF.Tau, span > 0.5f);
            }
        }
    }

    private IEnumerable<Prop> Outcrops(bool sparse)
    {
        // A broken shoulder either side of the opening. Repeat the same rocks
        // downhill at decreasing scale, with a skirt of the terrain's brush.
        var coast = Terrain == TerrainType.Beach;
        var enclosed = Family is SceneryFamilies.Deep or SceneryFamilies.Fire or SceneryFamilies.Rock;
        for (var bank = 0; bank < (Art.Flank == null ? 4 : 2); bank++)
        {
            var side = bank >= 2;
            var right = bank % 2 == 1;
            if (right && Fort > 0) continue;
            var direction = right ? -1 : 1;
            var inset = side ? -3.65f : coast ? -1.5f : 0.5f + 2.4f * Sample(8, bank, 0);
            var x = (right ? _width : 0) + direction * inset;
            var z = side ? 6.7f + Sample(8, bank, 1) * 2.2f : -2.6f - Sample(8, bank, 1);
            var size = side ? 1.65f : enclosed ? 3.35f : 2.45f;
            for (var j = 0; j < (sparse ? 5 : 8); j++)
            {
                var n = bank * 8 + j;
                var along = j == 0 ? 0 : (Sample(9, n, 0) - 0.42f) * 4.5f;
                var inward = j == 0 ? 0 : 0.6f + Sample(9, n, 1) * (side ? 0.94f : 1.25f);
                var px = x + direction * (side ? inward : along);
                var pz = z + (side ? along : inward);
                var span = j == 0 ? size : size * (0.18f + Sample(9, n, 2) * 0.34f);
                if (!Fits(px, pz, span) || coast && !side && px >= 0 && px <= _width) continue;
                var model = j < 3 ? Art.Big : Art.Brush;
                yield return new(model, px, pz, span, Sample(9, n, 3) * 6.28f, true);
            }
        }
    }

    private IEnumerable<Prop> Understory(bool sparse)
    {
        for (var i = 0; i < 80; i++)
        {
            var x = (Sample(2, i, 0) * (_width + 16)) - 8;
            var z = (Sample(2, i, 1) * 21) - 6;
            var size = (0.55f + Sample(2, i, 2)) * (z > Depth ? 0.5f : 1f);
            if (!Fits(x, z, size) || sparse && i % 2 == 0 || Terrain == TerrainType.Beach && z < -1)
            {
                continue;
            }

            if (Art.Flank != null && (x < 0 || x > _width) &&
                Math.Abs(z - (x < 0 ? LandmarkZ : FlankZ)) < 2.2f) continue;
            var brush = i % 4 == 0 ? Art.Big : Art.Brush;
            if (Terrain == TerrainType.Grass && i % 4 == 1)
            {
                brush = "shrub_dog_rose";
            }

            yield return new(brush, x, z, size, Sample(2, i, 3) * 6.28f, true);
        }
    }

    private IEnumerable<Prop> NearBank(bool sparse)
    {
        // Make space for a view into the clearing between two uneven near banks.
        var opening = _width * (0.25f + 0.5f * Sample(12, 0, 0));
        for (var i = 0; i < 10; i++)
        {
            var x = ((i + Sample(5, i, 0)) * (_width + 10) / 10) - 5;
            var z = Depth + 1.10f + (Sample(5, i, 1) * 1.65f);
            if (Math.Abs(x - opening) < 2.3f) continue;
            z += (Art.Flank == null ? 3.8f : 1.1f) * Sample(12, i, 1);
            for (var j = 0; j < (sparse ? 2 : 4); j++)
            {
                var n = (i * 4) + j;
                var px = x + (Sample(6, n, 0) * 1.9f);
                var pz = z + Sample(6, n, 1) * 0.8f;
                var size = Math.Min(0.38f + Sample(6, n, 2) * 1.9f, (pz - Depth) * 0.52f);
                if (Fits(px, pz, size) && (Fort == 0 || px < SiegeRules.WallX * CellSize))
                {
                    yield return new(j == 0 ? Art.Small : Art.Brush, px, pz, size, Sample(6, n, 3) * 6.28f, false);
                }
            }
        }

        // The near bank is often cropped to a single metre by the HUD. Only low
        // ground cover reaches its lip. Leave breaks and taper each patch at the ends.
        var frontage = Fort > 0 ? (SiegeRules.WallX - 2) * CellSize : _width;
        for (var i = 0; i < 5; i++)
        {
            var x = ((i + Sample(10, i, 0)) * (frontage + 4) / 5) - 2;
            var z = Depth + 1.02f + (Art.Flank == null ? 2.05f : 0.82f) * Sample(10, i, 1);
            for (var j = 0; j < (sparse ? 4 : 9); j++)
            {
                var n = i * 9 + j;
                var offset = Sample(11, n, 0) * 2 - 1;
                var px = x + offset * 1.65f;
                var pz = z + Sample(11, n, 1) * 0.38f;
                if (Fort > 0 && px > frontage || !Fits(px, pz, 0.5f)) continue;
                var size = 0.22f + (1 - Math.Abs(offset)) * 0.22f;
                yield return new(j % 3 == 0 ? Art.Litter : Art.Tuft, px, pz, size, Sample(11, n, 2) * 6.28f, false);
            }
        }
    }

    private IEnumerable<Prop> GroundCover(bool sparse)
    {
        foreach (var plant in Ground.Plants(sparse)) yield return plant;

        // Broken patches of low litter, never tall enough to suggest a blocker.
        for (var i = 0; i < (Family == SceneryFamilies.Green ? 115 : 68); i++)
        {
            var x = (Sample(3, i, 0) * (_width + 10)) - 5;
            var z = (Sample(3, i, 1) * 18) - 4;
            if (Terrain == TerrainType.Beach && z < -1) continue;
            if (Fort > 0 && x > (SiegeRules.WallX - SiegeRules.MoatColumns - 2) * CellSize)
            {
                continue;
            }

            for (var j = 0; j < (sparse ? 2 : 5); j++)
            {
                var n = (i * 5) + j;
                var px = x + Sample(4, n, 0);
                var pz = z + Sample(4, n, 1);
                if (!Fits(px, pz, 0.50f)) continue;
                var size = 0.29f * (0.7f + Sample(4, n, 2));
                if (Terrain == TerrainType.Beach && pz - size / 2 < -1) continue;
                yield return new(j == 0 ? Art.Litter : Art.Tuft,
                    px, pz, size, Sample(4, n, 3) * 6.28f, false);
            }
        }
    }
}
