using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Per-level meshes shared by every site that uses the same fog mask.</summary>
internal sealed class SiteEffects(Texture2D? mask, Func<Mesh, Vector3, CellBatch> batch)
{
    private readonly Dictionary<Mesh, Mesh> _siteMeshes = [];
    private Mesh? _siteLight;
    private Mesh? _smoke;

    // The catalog spans multiple levels. Copy only the surfaces with airborne effects.
    public Mesh SiteMesh(Mesh source)
    {
        if (!_siteMeshes.TryGetValue(source, out var mesh))
        {
            mesh = LastingEffects.WithFogMask(source, mask);
            _siteMeshes.Add(source, mesh);
        }

        return mesh;
    }

    public (CellBatch Batch, int Slot) Smoke(Vector3 at)
    {
        var smoke = _smoke ??= LastingEffects.SmokeMesh(mask);
        return batch(smoke, at).Add(new Transform3D(Basis.Identity, at), Colors.White);
    }

    // Share the object's lifetime, draw layer and exact placement, including the fallback art and snow.
    // The GPU tests both the source and the receiving surface against this level's fog (ADR-639).
    public void AddLights(string id, string? style, Transform3D place, List<(CellBatch Batch, int Slot)> cells)
    {
        foreach (var light in SiteLighting.For(id, style))
        {
            var at = place * new Vector3(light.X, light.Y, light.Z);
            if (light.Motion == SiteMotion.Smoke)
            {
                cells.Add(Smoke(at));
                continue;
            }

            var mesh = _siteLight ??= LastingEffects.SiteLightMesh(mask);
            var data = new Color((light.Rgb << 8) | 255u).SrgbToLinear();
            data.A = (int)light.Motion / 8f;
            var basis = place.Basis.Scaled(Vector3.One * light.Radius);
            cells.Add(batch(mesh, at).Add(new Transform3D(basis, at), data));
        }
    }
}
