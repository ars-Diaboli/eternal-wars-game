using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One assembly per faction and remembered fort level, shared across the map's levels.</summary>
internal sealed class MapTownDraw(SceneryModels scenery)
{
    private readonly MapTownModels _models = new(scenery);
    private readonly ArrayMesh _court = Court();
    private readonly Dictionary<RoadType, ArrayMesh> _tracks = [];

    public static bool Supports(KnownObject known) =>
        known.Definition.Town is { } faction && !known.Look.IsRandom &&
        BuiltInMapObjects.PlayableTowns.Contains(faction) &&
        known.Definition.Footprint.Rows.SequenceEqual(BuiltInMapObjects.TownFootprint.Rows);

    // Nothing goes into the region batches until the entire model is available. If an import is
    // missing, the caller can still draw the single-piece town and its ordinary ownership banner.
    public Transform3D? Draw(KnownObject known, MapViewContext context, RegionBatches regions, MapBanners banners, SiteEffects sites,
        List<(CellBatch Batch, int Slot)> cells)
    {
        if (known.Definition.Town is not { } faction || _models.Find(faction.Value, known.Look.FortLevel) is not { } model)
            return null;

        var map = context.State.Map;
        var (place, depth) = Place(map, known);
        var region = SnowCover.Finish(map, known.Definition, known.Position, known.Footprint);
        var tint = banners.Colour(known);
        // A 7×7 compound fills its own group at travel zoom. Fit the parts to their own
        // extents so a second town beyond the camera cannot keep the nearest detail level.
        var tiles = context.InteractiveRegionTiles ?? 7;
        AddCourt(map, known, place, depth, region, regions, tiles, cells);
        Transform3D? forge = null;
        foreach (var (source, part) in model.Parts)
        {
            var transform = place * part;
            var flag = MapTownModels.IsFlag(source);
            if (source.HasMeta("town_forge")) forge = transform;
            if (source.HasMeta("town_border"))
            {
                // The same plant mesh is used both in the courtyard (radius < 2.8) and in
                // the perimeter ring (radius ≥ 2.96). Only the latter follows the hillside.
                var local = part * source.GetAabb().GetCenter();
                if (new Vector2(local.X, local.Z).LengthSquared() >= 2.9f * 2.9f)
                {
                    var middle = place * local;
                    transform.Origin.Y += MapSpace.GroundY(map, known.Position.Level, middle.X, middle.Z) - place.Origin.Y;
                }
            }

            var mesh = scenery.ForInstance(source, transform);
            var winter = region == RegionalFinish.Snow && Foliage.SupportsBatchParameters(mesh);
            object look = winter ? (mesh, true) : mesh;
            var batch = regions.Batch(look, winter ? WinterMesh(mesh) : null, place.Origin,
                finish: flag ? banners.Standards : null, fitTiles: tiles, winter: winter,
                contact: flag ? RegionBatches.Contact.None : RegionBatches.Contact.Foundation);
            if (flag)
            {
                batch.Node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                batch.Node.ExtraCullMargin = .25f;
            }
            cells.Add(batch.Add(transform, flag ? tint : Colors.White, place.Origin));
        }

        sites.AddTownLights(faction.Value, place, forge, cells);
        return place;
    }

    // Only the winter variant uses a composite key. Other batches take the mesh directly from their key.
    private static Func<Mesh> WinterMesh(Mesh mesh) => () => mesh;

    private static (Transform3D Place, float Depth) Place(AdventureMap map, KnownObject known)
    {
        // All four stages use the same local gate and court, even when a pennant or a taller
        // treetop changes the bounds. Recentring on the AABB would move the entrance on upgrade.
        var layout = BuildingLayout.Fit(known.Definition, 7, 6.5f, BuildingLayout.DegreesAt(known.Position));
        var facing = new Basis(Vector3.Up, -Mathf.Pi / 2 * known.Orientation.Turns);
        var basis = facing * new Basis(Vector3.Up, -Mathf.DegToRad(layout.Degrees));
        var middle = MapSpace.ToWorld(known.Position.Offset(3, 3));
        var (low, high) = MapSpace.FootprintGroundRange(map, known.Position, known.Footprint, sampleCorners: true);
        middle.Y = high + .018f;
        var center = middle + facing * new Vector3(layout.OffsetX, 0, layout.OffsetZ);
        return (new Transform3D(basis.Scaled(Vector3.One * layout.Scale), center), high - low + .22f);
    }

    private void AddCourt(AdventureMap map, KnownObject known, Transform3D place, float depth, RegionalFinish region,
        RegionBatches regions, int tiles, List<(CellBatch Batch, int Slot)> cells)
    {
        var gate = place * new Vector3(0, 0, 2.45f);
        var forward = place.Basis.Z.Normalized().Round();
        var visit = MapSpace.ToWorld(known.Position.Offset(3, 3)) + forward * 3;
        var end = visit + forward * .49f;
        var inner = Ground(gate) + .022f;
        var outer = Ground(visit) + .018f;
        var lip = Ground(end) + .009f;
        depth = Math.Max(depth, place.Origin.Y - Math.Min(inner, Math.Min(outer, lip)) + .15f);
        var footing = new Transform3D(place.Basis.Orthonormalized() * Basis.FromScale(new Vector3(
            place.Basis.X.Length(), depth, place.Basis.Z.Length())), place.Origin);
        var paint = new Color(Drop(inner), Drop(outer), Drop(lip), Finish(known, region));
        cells.Add(regions.Batch(_court, null, place.Origin, fitTiles: tiles).Add(footing, paint));

        float Ground(Vector3 point) => MapSpace.GroundY(map, known.Position.Level, point.X, point.Z);
        float Drop(float height) => (place.Origin.Y - height) / depth;
    }

    // Keep all 288 courtyard finishes in one instance channel.
    private static float Finish(KnownObject known, RegionalFinish region)
    {
        var faction = known.Definition.Town?.Value switch
        {
            TownIds.Sylvan => 1, TownIds.Academy => 2, TownIds.Necropolis => 3,
            TownIds.Inferno => 4, TownIds.Dungeon => 5, TownIds.Stronghold => 6,
            TownIds.SwampBestiary => 7, _ => 0,
        };
        var look = (int)region * 32 + known.Look.FortLevel * 8 + faction;
        return look / 287f;
    }

    // Called after SiteTracks approves an explored, unobstructed straight exit.
    // Leave distant roads to the existing track mask and never pave over a ford.
    public void JoinRoad(KnownObject known, Transform3D gate, MapViewContext context, DrawnObjectTiles tiles,
        RegionBatches regions, List<(CellBatch Batch, int Slot)> pieces)
    {
        var map = context.State.Map;
        var forward = gate.Basis.Z.Normalized().Round();
        var visit = known.VisitPosition;
        var next = visit.Offset((int)forward.X, (int)forward.Z);
        if (!map.Contains(next) || !context.IsExplored(next) || tiles.At(next) is not null ||
            map.GetRoad(next) == RoadType.None || map.GetRiver(visit) != RiverType.None ||
            map.GetRiver(next) != RiverType.None || !context.State.Terrains.IsPassable(map.GetTerrain(next)) ||
            known.Definition.Town is not { } town || _models.Find(town.Value, known.Look.FortLevel) is null)
            return;

        // Generated roads can reach the visit tile itself. Blend into that
        // first half-strip before a change of paving on the next tile.
        var kind = map.GetRoad(visit);
        var connected = kind != RoadType.None;
        if (!connected) kind = map.GetRoad(next);
        var start = gate.Origin - forward * (connected ? .52f : .36f);
        var target = gate.Origin + forward * (connected ? .54f : 1f);
        var bent = RoadBed.Bend(new Vector2(target.X, target.Z));
        var end = new Vector3(bent.X, 0, bent.Y);
        if (connected)
        {
            var entrance = RoadBed.Bend(new Vector2(visit.X, visit.Y));
            start += (new Vector3(entrance.X, gate.Origin.Y, entrance.Y) - gate.Origin) * .68f;
        }
        else end += forward * .14f;
        start.Y = MapSpace.GroundY(map, visit.Level, start.X, start.Z) + .042f;
        end.Y = MapSpace.GroundY(map, visit.Level, end.X, end.Z) + .027f;
        var transform = new Transform3D(new Basis(Vector3.Up.Cross(forward), Vector3.Up, end - start), start);
        if (!_tracks.TryGetValue(kind, out var track))
            _tracks[kind] = track = Track(kind);
        // Sample at the known tile centre so unseen neighbours cannot tint the strip.
        var road = connected ? visit : next;
        var (cover, _) = RoadBed.Region(map, visit.Level, new Vector2(road.X, road.Y), rivers: false);
        pieces.Add(regions.Batch(track, null, start).Add(transform, cover));
    }

    private static ArrayMesh Track(RoadType kind)
    {
        using var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        // Lateral metres and longitudinal fraction are interpolated separately
        // so the shader can taper the verge without bending the wheel tracks.
        tool.AddVertex(new(-.62f, 0, 0));
        tool.AddVertex(new(.62f, 0, 0));
        tool.AddVertex(new(.62f, 0, 1));
        tool.AddVertex(new(-.62f, 0, 0));
        tool.AddVertex(new(.62f, 0, 1));
        tool.AddVertex(new(-.62f, 0, 1));
        var material = new ShaderMaterial
        {
            Shader = GD.Load<Shader>("res://shared/shaders/road.gdshader"),
            RenderPriority = AdventureMapView.RoadPriority + 2,
        };
        material.SetShaderParameter("kind", (int)kind);
        material.SetShaderParameter("town_link", true);
        tool.SetMaterial(material);
        return tool.Commit();
    }

    // 36 triangles for the court, plus two skirted strips of 6 each. The extensions
    // are flush with the visit tile and stop inside its far edge at every fitted angle.
    private static ArrayMesh Court()
    {
        Vector3[] edge =
        [
            new(-1.74f, 0, -2.83f), new(1.74f, 0, -2.83f), new(2.92f, 0, -1.65f),
            new(2.92f, 0, 1.65f), new(1.98f, 0, 2.60f), new(1, 0, 2.84f), new(.68f, 0, 2.45f),
            new(-.68f, 0, 2.45f), new(-1, 0, 2.84f), new(-1.98f, 0, 2.60f),
            new(-2.92f, 0, 1.65f), new(-2.92f, 0, -1.65f),
        ];
        using var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (var i = 0; i < edge.Length; i++)
        {
            var a = edge[i];
            var b = edge[(i + 1) % edge.Length];
            tool.SetNormal(Vector3.Up);
            tool.AddVertex(new Vector3(0, 0, .74f));
            tool.AddVertex(a);
            tool.AddVertex(b);
            if (i == 6)
            {
                Extend(new Vector3(.59f, 0, 3));
                Extend(new Vector3(.51f, 0, 3.49f));
            }
            Skirt(a, b);

            void Extend(Vector3 right)
            {
                var left = new Vector3(-right.X, 0, right.Z);
                tool.SetNormal(Vector3.Up);
                tool.AddVertex(b);
                tool.AddVertex(a);
                tool.AddVertex(right);
                tool.AddVertex(b);
                tool.AddVertex(right);
                tool.AddVertex(left);
                Skirt(a, right);
                Skirt(left, b);
                (a, b) = (right, left);
            }
        }

        void Skirt(Vector3 a, Vector3 b)
        {
            tool.SetNormal(Vector3.Up.Cross(b - a).Normalized());
            tool.AddVertex(a);
            tool.AddVertex(a + Vector3.Down);
            tool.AddVertex(b);
            tool.AddVertex(b);
            tool.AddVertex(a + Vector3.Down);
            tool.AddVertex(b + Vector3.Down);
        }

        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/map_town_ground.gdshader") };
        TerrainSplat.BindCourt(material);
        tool.SetMaterial(material);
        var mesh = tool.Commit();
        // The shader moves the last two rows into tile coordinates after fitting.
        mesh.CustomAabb = mesh.GetAabb().Expand(new Vector3(0, 1, 4.5f));
        mesh.ResourceName = "town_courtyard";
        return mesh;
    }
}
