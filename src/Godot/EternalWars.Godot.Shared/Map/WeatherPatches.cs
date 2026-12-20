using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>A bounded set of world-anchored wisps sampled with the camera's air mix.</summary>
internal partial class WeatherPatches : MultiMeshInstance3D
{
    private const int Radius = 4;
    private Func<MapPosition, bool> _known = null!;
    private (int X, int Y, int Level, float Quality, Texture2D Marks, ParticleTier Budget)? _last;
    private readonly ShaderMaterial _material = new() { Shader = GD.Load<Shader>("res://shared/shaders/local_weather.gdshader") };

    public WeatherPatches()
    {
        CastShadow = ShadowCastingSetting.Off;
        MaterialOverride = _material;
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = new QuadMesh { Size = new Vector2(2, 2) },
            InstanceCount = (2 * Radius + 1) * (2 * Radius + 1),
            VisibleInstanceCount = 0,
        };
        ExtraCullMargin = 2;
    }

    public void Bind(MapViewContext context)
    {
        _known = context.IsExplored;
        this.SubscribeWhileInTree<AtmospherePainted>(context.Events, _ => _last = null);
        this.SubscribeWhileInTree<TerrainPainted>(context.Events, _ => _last = null);
        this.SubscribeWhileInTree<RoadsPainted>(context.Events, _ => _last = null);
        this.SubscribeWhileInTree<RiversPainted>(context.Events, _ => _last = null);
        this.SubscribeWhileInTree<GroundHeightsChanged>(context.Events, _ => _last = null);
        this.SubscribeWhileInTree<TilesRevealed>(context.Events, e =>
        {
            if (e.Player == context.Viewer)
            {
                _last = null;
            }
        });
    }

    public void Clear()
    {
        Visible = false;
        _last = null;
    }

    public void Place(MapViewContext context, Vector3 focus, float quality, float dusk, ParticleTier budget)
    {
        if (quality <= 0 || !context.WeatherMaps.TryGetValue(context.Level, out var weather))
        {
            Clear();
            return;
        }

        Visible = true;
        _material.SetShaderParameter("daylight", 1f - dusk);
        var anchor = (Mathf.RoundToInt(focus.X), Mathf.RoundToInt(focus.Z), context.Level, quality, weather.Footprints, budget);
        if (_last == anchor)
        {
            return;
        }

        _last = anchor;
        _material.SetShaderParameter("footprints", weather.Footprints);
        var map = context.State.Map;
        var count = 0;
        var cx = Mathf.FloorToInt(focus.X / 3);
        var cy = Mathf.FloorToInt(focus.Z / 3);
        for (var y = cy - Radius; y <= cy + Radius; y++)
        {
            for (var x = cx - Radius; x <= cx + Radius; x++)
            {
                if (x < 0 || y < 0)
                {
                    continue;
                }

                var seed = unchecked(((uint)x * 73856093u) ^ ((uint)y * 19349663u));
                var p = new MapPosition((3 * x) + (int)(seed % 3), (3 * y) + (int)((seed >> 5) % 3), context.Level);
                // Keep the same centre patches and thin the fringe. Omit fully
                // faded quads before querying a site or sampling terrain.
                var distance = new Vector2(p.X * MapSpace.TileSize - focus.X, p.Y * MapSpace.TileSize - focus.Z).Length();
                if (distance >= budget.PatchRadius) continue;
                var kind = map.Contains(p) ? WeatherSites.At(map, p, _known) : LocalWeather.None;
                if (kind == LocalWeather.None)
                {
                    continue;
                }

                var pos = MapSpace.ToGround(map, p);
                var fade = 1 - Mathf.SmoothStep(budget.PatchRadius - 4f, budget.PatchRadius, distance);
                var intensity = (map.GetAtmosphere(p)?.Intensity ?? 100) * 0.01f;
                Multimesh.SetInstanceTransform(count, new Transform3D(Basis.Identity, pos));
                Multimesh.SetInstanceCustomData(count++, new Color((float)kind, (seed % 997) / 997f, quality * fade * intensity));
            }
        }

        Multimesh.VisibleInstanceCount = count;
    }
}
