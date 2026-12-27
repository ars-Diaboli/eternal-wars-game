using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Fit existing scenery to the ground without moving its contact point (ADR-624).</summary>
internal static class SceneryFit
{
    public static Transform3D Resize(SceneryModel art, Transform3D place, float width, float height)
    {
        var basis = place.Basis * Basis.FromScale(new Vector3(width, height, width));
        var root = place.Origin + ((place.Basis.Y - basis.Y) * art.Bounds.Position.Y);
        return new Transform3D(basis, root);
    }

    // These formations carry their own talus. The separate named landmarks keep their taller foothills.
    public static bool HasTalus(string id) =>
        id is "scenery.mountain.small" or "scenery.mountain.medium" or "scenery.mountain.large"
        || id.StartsWith("scenery.mountain.art-mountain-", StringComparison.Ordinal);

    public static bool HasLevelWater(string id) =>
        id.StartsWith("scenery.lake.", StringComparison.Ordinal)
        || id.StartsWith("scenery.pond.", StringComparison.Ordinal)
        || id.StartsWith("scenery.mire.", StringComparison.Ordinal)
        || id is "scenery.ruins.art-landmark-cold-spring" or "scenery.ruins.art-landmark-frost-hollow"
            or "scenery.ruins.art-landmark-sealed-spring";

    public static bool HasSlopingBed(string id) =>
        id.StartsWith("scenery.crater.", StringComparison.Ordinal)
        || id.StartsWith("scenery.dune.", StringComparison.Ordinal)
        || id.StartsWith("scenery.fissure.", StringComparison.Ordinal);

    // Fit the shallow bed to the local slope. Shear only in Y so diagonal gaps,
    // overhangs and the occupied cells stay aligned after rotation (ADR-781).
    public static Transform3D Bed(AdventureMap map, KnownObject known, Vector3 centre, Basis facing)
    {
        var level = known.Position.Level;
        var footprint = known.Footprint;
        float Height(float x, float z) => MapSpace.GroundY(map, level, centre.X + x, centre.Z + z);
        var dx = footprint.Width * MapSpace.TileSize / 3;
        var dz = footprint.Height * MapSpace.TileSize / 3;
        var slope = new Vector3(
            (Height(dx, 0) - Height(-dx, 0)) / (2 * dx), 0,
            (Height(0, dz) - Height(0, -dz)) / (2 * dz)).LimitLength(0.35f);

        var floor = float.MaxValue;
        foreach (var (x, z, _) in footprint.OccupiedCells)
        {
            var at = known.Position.Offset(x, z);
            if (map.Contains(at))
            {
                var sample = MapSpace.ToGround(map, at);
                floor = Math.Min(floor, sample.Y - slope.Dot(sample - centre));
            }
        }

        if (floor != float.MaxValue)
        {
            centre.Y = floor - (0.02f * MapSpace.TileSize);
        }

        var shear = new Basis(new Vector3(1, slope.X, 0), Vector3.Up, new Vector3(0, slope.Z, 1));
        return new Transform3D(shear * facing, centre);
    }

    // Small outcrops still mark blocked tiles where a drift buries the talus (ADR-779).
    public static Vector3 LedgeScale(string id, Foothill shelf)
    {
        var size = new Vector3(shelf.Across, shelf.Height, shelf.Depth);
        return HasTalus(id) ? size * new Vector3(0.57f, 0.30f, 0.57f) : size;
    }

    // Snow has already been fitted by SceneryModel.Place.
    public static Transform3D Mountain(AdventureMap map, KnownObject known, SceneryModel art, Transform3D place) =>
        known.Definition.Id.StartsWith("scenery.mountain.", StringComparison.Ordinal)
        && !SnowCover.Applies(map, known.Definition, known.Position, known.Footprint)
            ? Resize(art, place, 1f, 0.52f) : place;

    // Keep an authored fallen tree lying along its footprint. Tilt the log about its base,
    // sampling the ground under both ends instead of letting one hang in the air.
    public static Transform3D Seat(AdventureMap map, KnownObject known, SceneryModel art, Transform3D place)
    {
        var id = known.Definition.Id;
        // Fit furrows, root flares and low earthen skirts to the occupied slope.
        // Keep trunks vertical and the horizontal sweep identical to the editor preview.
        if (SceneryContact.IsOrchard(id) || SceneryContact.IsField(id)
            || id == "scenery.farmyard.harvest-kitchen-garden"
            || id.StartsWith("scenery.mound.", StringComparison.Ordinal))
        {
            var root = place.Origin + (place.Basis.Y * art.Bounds.Position.Y);
            var bed = Bed(map, known, root, place.Basis);
            return bed.Translated(-bed.Basis.Y * art.Bounds.Position.Y);
        }

        if (id is "scenery.outcrop.granite-erratic" or "scenery.outcrop.moss-twins" or "scenery.tor.glacial-erratic")
        {
            var sink = Math.Min(0.12f, art.Bounds.Size.Y * place.Basis.Y.Length() * 0.13f);
            return place.Translated(Vector3.Down * sink);
        }

        if (id is not ("scenery.deadwood.windthrow" or "scenery.thicket.nurse-log" or "scenery.thicket.uprooted-fir"
            or "scenery.thicket.fallen-spruce-crown" or "scenery.blight.bracket-fall"))
        {
            return place;
        }

        var level = known.Position.Level;
        var centre = place.Origin + (place.Basis.Y * art.Bounds.Position.Y);
        var across = known.Footprint.Width - known.Footprint.Height;
        Vector3 normal;
        if (across == 0)
        {
            normal = MapSpace.GroundNormal(map, level, centre.X, centre.Z);
        }
        else
        {
            var axis = across > 0 ? Vector3.Right : Vector3.Back;
            var a = centre - (axis * 0.75f);
            var b = centre + (axis * 0.75f);
            var atA = MapSpace.GroundY(map, level, a.X, a.Z);
            var atB = MapSpace.GroundY(map, level, b.X, b.Z);
            normal = (Vector3.Up + (axis * ((atA - atB) / 1.5f))).Normalized();
            centre.Y = Math.Min(centre.Y, (atA + atB) * 0.5f - 0.03f);
        }

        var tilt = new Quaternion(Vector3.Up, normal);
        var basis = new Basis(tilt) * place.Basis;
        return new Transform3D(basis, centre - (basis.Y * art.Bounds.Position.Y));
    }
}
