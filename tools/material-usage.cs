#:property PublishAot=false
#:project ../src/Core/EternalWars.Core.Data/EternalWars.Core.Data.csproj
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;

// Run from the repository root. Ask the same catalog and dressing rules as SceneryModels.
var root = "src/Godot/EternalWars.Godot.Assets/models";
var available = Directory.GetDirectories(root).SelectMany(d => Directory.GetFiles(d, "*.glb"))
    .Select(Path.GetFileNameWithoutExtension).ToHashSet();
var names = SceneryVariants.All.Select(v => v.Model).Concat(SceneryArt.Default.Models.Select(m => m.Model)).ToHashSet();
foreach (string size in new[] { "small", "medium", "large", "huge" })
foreach (var family in SceneryFamilies.All)
{
    var name = $"scenery_rock_{size}_{family}";
    if (RockArt.For(name) != null) names.Add(name);
}
var records = new List<string>();
var catalog = SceneryArt.Default.Models.Select(m => m.Model).ToHashSet();
var generic = Directory.GetFiles(root + "/clutter", "*.glb").Select(f => Path.GetFileNameWithoutExtension(f))
    .Where(n => !catalog.Contains(n)).Order(StringComparer.Ordinal).ToArray();
var choices = new Dictionary<(TerrainType, ClutterKind), (string[], int)>();
foreach (var terrain in Enum.GetValues<TerrainType>())
{
    var prefix = "clutter_" + string.Concat(terrain.ToString().Select((c, i) =>
        (i > 0 && char.IsUpper(c) ? "-" : "") + char.ToLowerInvariant(c))) + "_";
    var stones = generic.Where(n => n.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
    string[] Models(string dress) => SceneryArt.Default.Dressing(dress, terrain).Select(m => m.Model).ToArray();
    choices[(terrain, ClutterKind.Pebbles)] = ([.. stones, .. Models(SceneryArt.Pebbles), "clutter_pebbles"], 3);
    choices[(terrain, ClutterKind.Bone)] = ([.. stones, "clutter_bones"], 0);
    foreach (var (kind, dress) in new[] { (ClutterKind.Tuft, SceneryArt.Tuft), (ClutterKind.Flower, SceneryArt.Flower),
                                         (ClutterKind.Reed, SceneryArt.Reed) })
    {
        var plants = Models(dress);
        choices[(terrain, kind)] = plants.Length == 0 ? ([.. stones, "clutter_" + kind.ToString().ToLowerInvariant() + "s"], 0)
            : (plants, kind == ClutterKind.Tuft ? 3 : 2);
    }
}
foreach (var file in args)
{
    var state = MapConverter.ToGameState(MapSerializer.Load(file));
    var map = state.Map;
    void Note(MapPosition p, string name)
    {
        names.Add(name);
        records.Add($"{Path.GetFileName(file)}\t{p.X}\t{p.Y}\t{p.Level}\t{name}");
    }
    foreach (var obj in state.Objects)
    {
        var p = obj.Position;
        var d = obj.Definition;
        if (obj is not Scenery scenery)
        {
            var id = "object_" + d.Id.Replace('.', '_');
            if (available.Contains(id)) Note(p, id);
            continue;
        }
        var pieces = SceneryDressing.Of(map, d, p, obj.Footprint, scenery.Orientation);
        foreach (var piece in pieces) Note(p, piece.Model.Model);
        if (pieces.Count != 0) continue;
        var model = SceneryVariants.Select(map, d, p, obj.Footprint) ??
            SceneryFamilies.Order(SceneryFamilies.Of(map, p, obj.Footprint))
                .Select(f => SceneryFamilies.ModelName(d, f))
                .FirstOrDefault(n => available.Contains(RockArt.For(n)?.Mesh ?? n));
        if (model != null) Note(p, model);
    }
    // Full knowledge, like the editor. Mirror ClutterModels.Select without loading Godot.
    var occupied = state.Objects.SelectMany(o => o.Footprint.OccupiedCells.Select(c => o.Position.Offset(c.Dx, c.Dy))).ToHashSet();
    for (int level = 0; level < map.Levels; level++)
    for (int y = 0; y < map.Height; y++)
    for (int x = 0; x < map.Width; x++)
    {
        var p = new MapPosition(x, y, level);
        var terrain = map.GetTerrain(p);
        foreach (var piece in GroundClutter.On(map, p, occupied.Contains(p)))
        {
            var (pool, cap) = choices[(terrain, piece.Kind)];
            int count = cap == 0 ? pool.Length : Math.Min(cap, pool.Length);
            int pick = (int)(((piece.Shade + piece.Turn) % 1f) * count) % count;
            if (count < pool.Length)
            {
                var salt = (int)terrain * 8 + (int)piece.Kind;
                var hash = (uint)((x / 16 * 73856093) ^ (y / 16 * 19349663) ^ (salt * 83492791));
                hash ^= hash >> 13;
                hash *= 0x5bd1e995;
                hash ^= hash >> 15;
                int step = 1 + (int)((hash >> 8) % (uint)(pool.Length - 1));
                while (System.Numerics.BigInteger.GreatestCommonDivisor(step, pool.Length) != 1) step++;
                pick = ((int)(hash % (uint)pool.Length) + pick * step) % pool.Length;
            }
            if (available.Contains(pool[pick]) || ScreeArt.For(pool[pick]) != null) Note(p, pool[pick]);
        }
    }
}
foreach (var name in names.Order())
{
    var s = ScreeArt.For(name);
    var t = TerrainArt.For(name);
    var w = WallArt.For(name);
    var r = RockArt.For(name);
    var mesh = s?.Mesh ?? t?.Mesh ?? (w != null ? WallArt.Segment : r?.Mesh ?? name);
    var texture = s?.Texture ?? t?.Texture ?? w?.Texture ?? r?.Texture;
    Console.WriteLine($"binding\t{name}\t{mesh}\t{texture}\t{w?.Cells.Count ?? 1}\t{s?.EmissionTexture ?? t?.EmissionTexture}");
}
foreach (var record in records) Console.WriteLine(record);
