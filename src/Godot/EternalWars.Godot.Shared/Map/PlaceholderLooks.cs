using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using Godot;
using static EternalWars.Godot.Shared.Map.TownLooks;
using static EternalWars.Godot.Shared.Map.SiteLooks;
using static EternalWars.Godot.Shared.Map.SceneryLooks;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The stand-in looks of the map objects without art (<see cref="PlaceholderModel"/>), built of simple shapes on their footprint: a town
/// filling its 7 × 7 footprint, walled on the cut-cornered outline with towers and a gatehouse, a citadel, its faction's landmark, streets
/// of houses and a market square, in its faction's colours; a mine's hill and timbered adit with its resource heaped in front (the
/// sawmill, the alchemist's lab and the sulfur dune their own); a dwelling's lodge; the other buildings each a shape that tells them apart
/// (a fountain, a windmill, a tower, a temple, tents, a ring of stones); and the scenery kinds (peaks for a mountain, water for a lake, trees,
/// walls, ruins, rocks). Every piece stands on the tile of the footprint nearest it, so the map puts it on that tile's ground. Variation is
/// drawn from the definition's id, so a look is the same every time.
/// </summary>
internal static class PlaceholderLooks
{
    /// <summary>Adds <paramref name="definition"/>'s look to <paramref name="parts"/>; false when it has none (it keeps the blocks).</summary>
    public static bool Add(MapObjectDefinition definition, Footprint footprint, List<ModelPart> parts)
    {
        var kit = new Kit(footprint, parts, definition.Id);
        if (kit.Cells.Count == 0)
        {
            return false;
        }

        var tint = definition.Colour is { } colour ? Palette.ForColour(colour) : Palette.ForObject(definition.Kind);
        switch (definition.Kind)
        {
            case MapObjectKind.Town:
                Town(kit, definition.Town?.Value);
                return true;
            case MapObjectKind.Mine:
                Mine(kit, definition.Resource, definition.Id.Contains("abandoned", StringComparison.Ordinal));
                return true;
            case MapObjectKind.Deposit:
                Deposit(kit, definition.Resource);
                return true;
            case MapObjectKind.Dwelling:
                Lodge(kit, tint);
                return true;
            case MapObjectKind.Scenery:
                Scenery(kit, SceneryTable.KindOf(definition), definition.Id);
                return true;
            case MapObjectKind.ResourceProvider:
                Provider(kit, definition.Provider, definition.Resource);
                return true;
            case MapObjectKind.Buff:
                Buff(kit, definition.Buff, tint);
                return true;
            case MapObjectKind.Training:
                Training(kit, definition.Training, tint);
                return true;
            case MapObjectKind.CreatureBank:
                Bank(kit, definition.Bank, tint);
                return true;
            case MapObjectKind.TwoWayGate or MapObjectKind.OneWayGateEntrance or MapObjectKind.OneWayGateExit or MapObjectKind.TownGate:
                Portal(kit, tint);
                return true;
            case MapObjectKind.Loot when kit.Blocked.Count > 0:
                Tomb(kit);
                return true;
            default:
                return Building(kit, definition, tint);
        }
    }

    /// <summary>The buildings a visit trades, teaches or rewards at.</summary>
    private static bool Building(Kit kit, MapObjectDefinition definition, Color tint)
    {
        switch (definition.Kind)
        {
            case MapObjectKind.Marketplace:
                Hall(kit, Paint.Plaster, Paint.RedRoof);
                Stall(kit, kit.FrontLeft, Paint.Awning);
                Stall(kit, kit.FrontRight, Paint.Awning2);
                return true;
            case MapObjectKind.MapTavern:
                Hall(kit, Paint.Timber, Paint.BrownRoof);
                Barrels(kit, kit.FrontLeft);
                SignBoard(kit, kit.FrontRight);
                return true;
            case MapObjectKind.ArtifactMerchant:
                Hall(kit, Paint.Stone, new Color(0.45f, 0.28f, 0.58f), towerRight: true);
                return true;
            case MapObjectKind.WarMachineFactory:
                Hall(kit, Paint.DarkStone, Paint.Slate);
                kit.Cyl(0.09f, 0.75f, kit.Back + new Vector3(-0.35f * kit.BackWidth, 0.5f, -0.1f), Paint.DarkStone);
                Cannon(kit, kit.FrontRight);
                return true;
            case MapObjectKind.HillFort:
                HillFort(kit);
                return true;
            case MapObjectKind.Sanctuary:
                Temple(kit, kit.Back + new Vector3(0, 0, 0.1f), 0.8f * kit.BackWidth, 0.85f, Paint.Marble, Paint.Marble.Darkened(0.15f));
                return true;
            case MapObjectKind.SkillSchool:
                Hall(kit, Paint.Stone, definition.Id.Contains("war", StringComparison.Ordinal) ? Paint.RedRoof : Paint.BlueRoof, towerRight: true);
                return true;
            case MapObjectKind.Sphinx:
                Sphinx(kit);
                return true;
            case MapObjectKind.DenOfThieves:
                Hall(kit, Paint.DarkTimber, Paint.Slate.Darkened(0.3f));
                return true;
            case MapObjectKind.Cartographer:
                Hall(kit, Paint.Plaster, Paint.BrownRoof, towerRight: true);
                kit.Ball(0.16f, 0, kit.Back + new Vector3((0.4f * kit.BackWidth) - 0.05f, 1.38f, 0.1f), new Color(0.25f, 0.5f, 0.8f));
                return true;
            case MapObjectKind.RefugeeCamp:
                Tents(kit, Paint.Canvas);
                return true;
            case MapObjectKind.AstrologersTower:
                Tower(kit, kit.Mid, 0.3f, 1.4f, Paint.DarkStone, new Color(0.25f, 0.28f, 0.5f), 0.55f);
                kit.Add(ModelShape.Cylinder, new Vector3(0.05f, 0.5f, 0), kit.Mid + new Vector3(0.2f, 1.6f, 0.1f), Paint.Brass, new Vector3(50, 0, -30));
                return true;
            case MapObjectKind.Observatory:
                kit.Cyl(0.42f, 0.8f, kit.Mid, Paint.Stone);
                kit.Ball(0.44f, 0.36f, kit.Mid + new Vector3(0, 0.8f, 0), Paint.Marble);
                kit.Add(ModelShape.Cylinder, new Vector3(0.06f, 0.5f, 0), kit.Mid + new Vector3(0.15f, 1.15f, 0.15f), Paint.Brass, new Vector3(45, 0, -20));
                return true;
            case MapObjectKind.WitchHut:
                WitchHut(kit);
                return true;
            case MapObjectKind.KeymasterTent:
                kit.Pyr(0.55f, 0.85f, kit.Mid, tint, 10);
                kit.Cyl(0.03f, 1.15f, kit.Mid, Paint.Timber);
                kit.Box(new Vector3(0.28f, 0.17f, 0.02f), kit.Mid + new Vector3(0.15f, 0.95f, 0), tint.Lightened(0.2f));
                return true;
            case MapObjectKind.BorderPost:
                BorderPost(kit, tint, definition.Stays);
                return true;
            case MapObjectKind.QuestGate:
                BorderPost(kit, tint, gate: true);
                return true;
            case MapObjectKind.MagiWindow:
                kit.Box(new Vector3(0.9f, 0.12f, 0.5f), kit.Mid, Paint.Stone);
                kit.Add(ModelShape.Cylinder, new Vector3(0.45f, 0.12f, 0), kit.Mid + new Vector3(0, 0.6f, 0), Paint.Stone, new Vector3(90, 0, 0));
                kit.Add(ModelShape.Cylinder, new Vector3(0.33f, 0.14f, 0), kit.Mid + new Vector3(0, 0.6f, 0), tint, new Vector3(90, 0, 0));
                return true;
            case MapObjectKind.MagiEye:
                kit.Cyl(0.11f, 0.6f, kit.Mid, Paint.Stone);
                kit.Ball(0.17f, 0, kit.Mid + new Vector3(0, 0.75f, 0), tint);
                return true;
            case MapObjectKind.Shrine:
                Shrine(kit, definition.Amount);
                return true;
            case MapObjectKind.SacrificialAltar:
                kit.Box(new Vector3(1.2f, 0.14f, 1.0f), kit.Mid, Paint.DarkStone);
                kit.Box(new Vector3(0.85f, 0.14f, 0.7f), kit.Mid + new Vector3(0, 0.14f, 0), Paint.Stone);
                kit.Box(new Vector3(0.6f, 0.2f, 0.35f), kit.Mid + new Vector3(0, 0.28f, 0), Paint.DarkStone);
                kit.Ball(0.12f, 0, kit.Mid + new Vector3(0, 0.6f, 0), new Color(0.8f, 0.1f, 0.08f));
                return true;
            default:
                return Small(kit, definition, tint);
        }
    }

    /// <summary>The small sites: markers, posts, altars, a guard's prison or garrison.</summary>
    private static bool Small(Kit kit, MapObjectDefinition definition, Color tint)
    {
        switch (definition.Kind)
        {
            case MapObjectKind.Obelisk:
                kit.Box(new Vector3(0.5f, 0.14f, 0.5f), kit.Mid, Paint.Sandstone.Darkened(0.2f));
                kit.Box(new Vector3(0.24f, 1.1f, 0.24f), kit.Mid + new Vector3(0, 0.14f, 0), Paint.Sandstone);
                kit.Pyr(0.12f, 0.22f, kit.Mid + new Vector3(0, 1.24f, 0), Paint.Gold);
                return true;
            case MapObjectKind.Sign:
                kit.Cyl(0.04f, 0.65f, kit.Mid, Paint.Timber);
                kit.Box(new Vector3(0.45f, 0.26f, 0.04f), kit.Mid + new Vector3(0, 0.38f, 0.04f), Paint.Timber.Lightened(0.15f));
                return true;
            case MapObjectKind.CombatPlace:
                kit.Ball(0.35f, 0.06f, kit.Mid, Paint.DarkStone);
                kit.Add(ModelShape.Box, new Vector3(0.06f, 0.75f, 0.04f), kit.Mid + new Vector3(0, 0.4f, 0), Paint.Steel, new Vector3(0, 0, 30));
                kit.Add(ModelShape.Box, new Vector3(0.06f, 0.75f, 0.04f), kit.Mid + new Vector3(0, 0.4f, 0), Paint.Steel, new Vector3(0, 0, -30));
                kit.Ball(0.16f, 0.06f, kit.Mid + new Vector3(0, 0.42f, 0.05f), tint);
                return true;
            case MapObjectKind.Prison:
                Prison(kit);
                return true;
            case MapObjectKind.Garrison:
                Garrison(kit);
                return true;
            case MapObjectKind.SeerHut:
                kit.Cyl(0.45f, 0.5f, kit.Mid, Paint.Timber); // its roof and lamp are the quest look's (PlaceholderModel)
                return true;
            default:
                return false;
        }
    }

    /// <summary>The colours the looks share.</summary>
    internal static class Paint
    {
        public static readonly Color Stone = new(0.56f, 0.54f, 0.5f);
        public static readonly Color DarkStone = new(0.32f, 0.31f, 0.3f);
        public static readonly Color Sandstone = new(0.78f, 0.66f, 0.45f);
        public static readonly Color Marble = new(0.88f, 0.87f, 0.83f);
        public static readonly Color Rock = new(0.46f, 0.43f, 0.4f);
        public static readonly Color Earth = new(0.42f, 0.34f, 0.26f);
        public static readonly Color Plaster = new(0.82f, 0.76f, 0.64f);
        public static readonly Color Timber = new(0.45f, 0.31f, 0.19f);
        public static readonly Color DarkTimber = new(0.28f, 0.21f, 0.15f);
        public static readonly Color Thatch = new(0.66f, 0.56f, 0.32f);
        public static readonly Color Canvas = new(0.84f, 0.8f, 0.68f);
        public static readonly Color RedRoof = new(0.62f, 0.24f, 0.16f);
        public static readonly Color BrownRoof = new(0.4f, 0.27f, 0.17f);
        public static readonly Color BlueRoof = new(0.24f, 0.36f, 0.6f);
        public static readonly Color Slate = new(0.3f, 0.32f, 0.38f);
        public static readonly Color Doorway = new(0.1f, 0.08f, 0.07f);
        public static readonly Color Iron = new(0.22f, 0.22f, 0.24f);
        public static readonly Color Steel = new(0.72f, 0.74f, 0.78f);
        public static readonly Color Brass = new(0.72f, 0.58f, 0.3f);
        public static readonly Color Gold = new(0.95f, 0.78f, 0.25f);
        public static readonly Color Bone = new(0.88f, 0.85f, 0.75f);
        public static readonly Color Awning = new(0.75f, 0.2f, 0.18f);
        public static readonly Color Awning2 = new(0.2f, 0.4f, 0.7f);
    }

    /// <summary>
    /// Builds a look on a footprint: its tiles and bounds, where its back row and entrance are, and pieces given by where they stand (a box's,
    /// cylinder's, cone's or pyramid's base, a ball's centre), each put on the footprint's tile nearest it.
    /// </summary>
    internal sealed class Kit
    {
        private readonly List<ModelPart> _parts;
        private readonly string _seed;
        private readonly HashSet<(int, int)> _blocked;
        private Vector3 _origin;
        private float _scale = 1f;

        public Kit(Footprint footprint, List<ModelPart> parts, string seed)
        {
            _parts = parts;
            _seed = seed;
            Cells = [.. footprint.OccupiedCells.Select(c => (c.Dx, c.Dy))];
            Blocked = [.. footprint.OccupiedCells.Where(c => c.Cell == FootprintCell.Blocked).Select(c => (c.Dx, c.Dy))];
            _blocked = [.. Blocked];
            var visit = footprint.OccupiedCells.Where(c => c.Cell is FootprintCell.Visit or FootprintCell.Adjacent).Select(c => (c.Dx, c.Dy)).ToList();
            Entrance = visit.Count > 0 ? new Vector3(visit[0].Dx, 0, visit[0].Dy) : null;
            var body = Blocked.Count > 0 ? Blocked : Cells;
            if (body.Count == 0)
            {
                return;
            }

            (X0, X1, Z0, Z1) = (body.Min(c => c.Dx), body.Max(c => c.Dx), body.Min(c => c.Dy), body.Max(c => c.Dy));
            Mid = new Vector3((float)body.Average(c => c.Dx), 0, (float)body.Average(c => c.Dy));
            var back = body.Where(c => c.Dy == Z0).ToList();
            var (left, right) = (back.Min(c => c.Dx), back.Max(c => c.Dx));
            Back = new Vector3((left + right) / 2f, 0, Z0);
            BackWidth = right - left + 1;
            var front = Blocked.Where(c => c.Dy > Z0).OrderBy(c => c.Dx).ToList();
            FrontLeft = front.Count > 0 ? new Vector3(front[0].Dx, 0, front[0].Dy) : Back + new Vector3(-0.3f, 0, 0.6f);
            FrontRight = front.Count > 1 ? new Vector3(front[^1].Dx, 0, front[^1].Dy) : Back + new Vector3(0.3f, 0, 0.6f);
        }

        /// <summary>Every tile of the footprint.</summary>
        public IReadOnlyList<(int Dx, int Dy)> Cells { get; }

        public IReadOnlyList<(int Dx, int Dy)> Blocked { get; }

        public Vector3? Entrance { get; }

        public int X0 { get; }

        public int X1 { get; }

        public int Z0 { get; }

        public int Z1 { get; }

        /// <summary>The middle of the blocked tiles (of every tile when none is blocked), on the ground.</summary>
        public Vector3 Mid { get; }

        /// <summary>The middle of the back row of blocked tiles, on the ground.</summary>
        public Vector3 Back { get; }

        public int BackWidth { get; }

        /// <summary>The leftmost blocked tile in front of the back row (beside the entrance), or a spot before the back row's left.</summary>
        public Vector3 FrontLeft { get; }

        /// <summary>The rightmost blocked tile in front of the back row, or a spot before the back row's right.</summary>
        public Vector3 FrontRight { get; }

        /// <summary>A number in [0, 1) that is the same for this look, the tile and <paramref name="salt"/> every time.</summary>
        public float Noise(int dx, int dy, int salt)
        {
            var hash = 2166136261u;
            foreach (var c in _seed)
            {
                hash = (hash ^ c) * 16777619u;
            }

            foreach (var n in new[] { dx, dy, salt })
            {
                hash = (hash ^ (uint)n) * 16777619u;
                hash ^= hash >> 13;
            }

            return (hash % 10000) / 10000f;
        }

        /// <summary>A small offset on the ground, at most <paramref name="reach"/> along X and Z.</summary>
        public Vector3 Jitter(int dx, int dy, float reach) =>
            new((Noise(dx, dy, 101) - 0.5f) * 2 * reach, 0, (Noise(dx, dy, 102) - 0.5f) * 2 * reach);

        /// <summary>A tile with a side on no other blocked tile: the shore of a lake, the rim of a crater.</summary>
        public bool IsEdge(int dx, int dy) =>
            !_blocked.Contains((dx - 1, dy)) || !_blocked.Contains((dx + 1, dy)) || !_blocked.Contains((dx, dy - 1)) || !_blocked.Contains((dx, dy + 1));

        /// <summary>
        /// Which way a run of tiles (a wall, a fissure) goes through this tile, as a turn about Y in degrees: along X (0), along Z (90) or along
        /// a diagonal (±45).
        /// </summary>
        public float Turn(int dx, int dy) =>
            _blocked.Contains((dx - 1, dy)) || _blocked.Contains((dx + 1, dy)) ? 0
            : _blocked.Contains((dx, dy - 1)) || _blocked.Contains((dx, dy + 1)) ? 90
            : _blocked.Contains((dx + 1, dy + 1)) || _blocked.Contains((dx - 1, dy - 1)) ? -45
            : _blocked.Contains((dx + 1, dy - 1)) || _blocked.Contains((dx - 1, dy + 1)) ? 45
            : 0;

        /// <summary>A step of <paramref name="length"/> along a run turned <paramref name="turn"/> degrees.</summary>
        public Vector3 Along(float turn, float length) => new Vector3(1, 0, 0).Rotated(Vector3.Up, Mathf.DegToRad(turn)) * length;

        /// <summary>A step of <paramref name="length"/> across a run turned <paramref name="turn"/> degrees.</summary>
        public Vector3 Across(float turn, float length) => new Vector3(0, 0, 1).Rotated(Vector3.Up, Mathf.DegToRad(turn)) * length;

        /// <summary>A piece centred at <paramref name="centre"/>, on the footprint's tile nearest it.</summary>
        public void Add(ModelShape shape, Vector3 size, Vector3 centre, Color color, Vector3 rotation = default)
        {
            var at = _origin + ((centre - _origin) * _scale);
            _parts.Add(new ModelPart(shape, size * _scale, at * MapSpace.TileSize, color, Nearest(at), rotation));
        }

        /// <summary>From now on every piece is drawn <paramref name="factor"/> times its size, towards or away from <paramref name="origin"/>.</summary>
        public void ScaleAbout(Vector3 origin, float factor) => (_origin, _scale) = (origin, factor);

        /// <summary>A box standing on <paramref name="at"/>.</summary>
        public void Box(Vector3 size, Vector3 at, Color color) => Add(ModelShape.Box, size, at + (Vector3.Up * size.Y / 2), color);

        /// <summary>A cylinder standing on <paramref name="at"/>.</summary>
        public void Cyl(float radius, float height, Vector3 at, Color color) =>
            Add(ModelShape.Cylinder, new Vector3(radius, height, 0), at + (Vector3.Up * height / 2), color);

        /// <summary>A cone standing on <paramref name="at"/>.</summary>
        public void Cone(float radius, float height, Vector3 at, Color color) =>
            Add(ModelShape.Cone, new Vector3(radius, height, 0), at + (Vector3.Up * height / 2), color);

        /// <summary>A pyramid standing on <paramref name="at"/>, turned <paramref name="turn"/> degrees.</summary>
        public void Pyr(float half, float height, Vector3 at, Color color, float turn = 0) =>
            Add(ModelShape.Pyramid, new Vector3(half, height, 0), at + (Vector3.Up * height / 2), color, new Vector3(0, turn, 0));

        /// <summary>A ball (flattened to <paramref name="halfHeight"/>, 0 = round) centred at <paramref name="centre"/>.</summary>
        public void Ball(float radius, float halfHeight, Vector3 centre, Color color) => Add(ModelShape.Sphere, new Vector3(radius, halfHeight, 0), centre, color);

        /// <summary>A gable roof on <paramref name="at"/>, <paramref name="width"/> along X, its ridge along X when <paramref name="alongX"/>.</summary>
        public void Roof(float width, float depth, float height, Vector3 at, Color color, bool alongX)
        {
            var centre = at + (Vector3.Up * height / 2);
            if (alongX)
            {
                Add(ModelShape.Prism, new Vector3(depth, height, width), centre, color, new Vector3(0, 90, 0));
            }
            else
            {
                Add(ModelShape.Prism, new Vector3(width, height, depth), centre, color);
            }
        }

        private (int, int) Nearest(Vector3 at) =>
            Cells.MinBy(c => ((c.Dx - at.X) * (c.Dx - at.X)) + ((c.Dy - at.Z) * (c.Dy - at.Z)));
    }
}
