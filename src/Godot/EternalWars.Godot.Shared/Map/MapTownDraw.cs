using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One assembly per faction and remembered fort level, shared across the map's levels.</summary>
internal sealed class MapTownDraw(SceneryModels scenery)
{
    private readonly MapTownModels _models = new(scenery);
    private readonly ArrayMesh _court = Court();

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
        var entry = MapSpace.GroundY(map, known.Position.Level, gate.X, gate.Z);
        var drop = Mathf.Clamp((place.Origin.Y - entry + .012f) / depth, 0, 1);
        var footing = new Transform3D(place.Basis.Orthonormalized() * Basis.FromScale(new Vector3(
            place.Basis.X.Length(), depth, place.Basis.Z.Length())), place.Origin);
        var paint = new Color(drop, known.Look.FortLevel / 3f, (int)region / 8f, 1f);
        cells.Add(regions.Batch(_court, null, place.Origin, fitTiles: tiles).Add(footing, paint));
    }

    // 12 sides, 36 triangles for the entire 6×5.7 tile plinth, including the entrance ramp.
    // The top stops short of the walkable cell. Its skirt extends to the lowest occupied corner.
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
            tool.SetNormal(Vector3.Up.Cross(b - a).Normalized());
            tool.AddVertex(a);
            tool.AddVertex(a + Vector3.Down);
            tool.AddVertex(b);
            tool.AddVertex(b);
            tool.AddVertex(a + Vector3.Down);
            tool.AddVertex(b + Vector3.Down);
        }

        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/map_town_ground.gdshader") };
        material.SetShaderParameter("stone", GD.Load<Texture2D>("res://shared/textures/terrain/rocky_ground.png"));
        material.SetShaderParameter("earth", GD.Load<Texture2D>("res://shared/textures/terrain/dirt.png"));
        tool.SetMaterial(material);
        var mesh = tool.Commit();
        mesh.ResourceName = "town_courtyard";
        return mesh;
    }
}
