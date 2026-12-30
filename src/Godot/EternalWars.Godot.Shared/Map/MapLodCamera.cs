using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One camera sample for fitted batches and individual riders (ADR-658, ADR-842).</summary>
internal readonly record struct MapLodCamera(Vector3 Eye, bool Orthographic, float Projection, float RenderScale,
    Plane[] Planes, float DistanceScale)
{
    public float ProjectedPixels(Aabb bounds, float span)
    {
        // Match Forward+ distance to the nearest point of the world bounds. The
        // renderer already applies the node scale when it selects a native cut.
        var distance = Orthographic ? 1f : Eye.DistanceTo(Eye.Clamp(bounds.Position, bounds.End));
        return distance == 0 ? float.PositiveInfinity : span * Projection / distance;
    }

    public bool Outside(Aabb bounds)
    {
        foreach (var plane in Planes)
        {
            if (plane.IsPointOver(bounds.GetSupport(-plane.Normal))) return true;
        }

        return false;
    }

    public float Select(Aabb bounds, float bias, float nodeScale, ref SceneryDetail? previous) =>
        Select(bounds, bias, nodeScale, ref previous, out _, out _);

    public float Select(Aabb bounds, float bias, float nodeScale, ref SceneryDetail? previous,
        out float lodPixels, out SceneryDetail detail)
    {
        lodPixels = ProjectedPixels(bounds, bias * nodeScale * 150f) * DistanceScale;
        detail = SceneryDetailBands.Select(lodPixels, previous);
        // Keep the bias for off-screen casters but restart hysteresis on re-entry.
        previous = Outside(bounds) ? null : detail;
        return bias * RenderScale * DistanceScale * SceneryDetailBands.NativeBias(detail, lodPixels);
    }
}
