using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Per-level meshes shared by every site that uses the same fog mask.</summary>
internal sealed partial class SiteEffects(Texture2D? mask, Func<Mesh, Vector3, CellBatch> batch)
{
    private readonly Dictionary<Mesh, Material?> _siteFinishes = [];
    private Mesh? _siteLight;
    private Mesh? _smoke;

    public Material? SiteFinish(Mesh source)
    {
        if (!_siteFinishes.TryGetValue(source, out var finish))
        {
            _siteFinishes.Add(source, finish = LastingEffects.WithFogMask(source, mask));
        }

        return finish;
    }

    public (CellBatch Batch, int Slot) Smoke(Vector3 at) => Smoke(at, Colors.White);

    private (CellBatch Batch, int Slot) Smoke(Vector3 at, Color plume)
    {
        var smoke = _smoke ??= LastingEffects.SmokeMesh(mask);
        return batch(smoke, at).Add(new Transform3D(Basis.Identity, at), plume);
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

            cells.Add(Light(light, place.Basis, at));
        }
    }

    // The fitted town's braziers are in the perimeter's local coordinates. Stack outlets and
    // the Inferno grate follow the smithy, which first appears when the fort is built.
    public void AddTownLights(string faction, Transform3D place, Transform3D? forge, List<(CellBatch Batch, int Slot)> cells)
    {
        foreach (var light in SiteLighting.For(BuiltInMapObjects.TownId(faction)))
        {
            if (light.Motion == SiteMotion.Lantern)
            {
                var at = place * new Vector3(MathF.CopySign(.75f, light.X), .56f, 2.15f);
                cells.Add(Light(light with { Radius = 1.05f }, place.Basis, at));
            }
            else if (light.Motion == SiteMotion.Furnace && forge is { } hearth)
            {
                cells.Add(Light(light with { Radius = .65f }, place.Basis, hearth * new Vector3(0, 1.07f, 1.78f)));
            }
        }

        if (forge is not { } smithy) return;
        // Linear smoke colour and opacity multiplier. Closely spaced stacks overlap as they drift.
        var plume = faction switch
        {
            TownIds.Inferno => new Color(.15f, .11f, .09f, .32f),
            TownIds.Dungeon => new Color(.16f, .14f, .21f, .36f),
            TownIds.Necropolis => new Color(.17f, .19f, .21f, .38f),
            _ => new Color(.31f, .29f, .26f, .46f)
        };
        foreach (var outlet in TownAir.ForgeStacks(faction))
            cells.Add(Smoke(smithy * outlet, plume));
    }

    private (CellBatch Batch, int Slot) Light(SiteLight light, Basis basis, Vector3 at)
    {
        var mesh = _siteLight ??= LastingEffects.SiteLightMesh(mask);
        var data = new Color((light.Rgb << 8) | 255u).SrgbToLinear();
        data.A = (int)light.Motion / 8f;
        return batch(mesh, at).Add(new Transform3D(basis.Scaled(Vector3.One * light.Radius), at), data);
    }
}
