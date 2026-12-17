// Diagnostic only. range.ps1 inserts this into the disposable copy's settled performance probes.
using Godot;

namespace EternalWars.Godot.UI;

internal sealed class RangeProbe
{
    private readonly List<MultiMeshInstance3D> _objects = [];
    private readonly HashSet<MultiMeshInstance3D> _crowns = [];
    private readonly HashSet<MultiMeshInstance3D> _wind = [];
    private readonly Dictionary<MultiMeshInstance3D, int> _triangles = [];
    private readonly List<MultiMeshInstance3D> _clutter = [];
    private readonly Dictionary<MultiMeshInstance3D, GeometryInstance3D.ShadowCastingSetting> _shadows = [];
    private readonly List<double> _gpu = [];
    private float _threshold;
    private int _frames;
    private readonly Dictionary<MultiMeshInstance3D, float> _bias = [];
    private readonly Dictionary<DirectionalLight3D, (float A, float B, float C, float Far)> _splits = [];
    private static readonly string[] Stages =
        ["reference", "no-lods", "coarser", "bias-half", "bias-quarter", "bias-eighth", "near-splits", "range-50", "range-40", "range-36", "range-32", "fit-splits", "no-crown-shadows", "no-wind-shadows", "no-heavy-shadows", "no-object-shadows",
         "no-crowns", "no-objects", "no-clutter", "overdraw", "overdraw-no-crowns", "restored"];

    private void Collect(Viewport viewport)
    {
        _threshold = viewport.MeshLodThreshold;
        foreach (var sun in viewport.GetTree().Root.FindChildren("*", "DirectionalLight3D", true, false).OfType<DirectionalLight3D>())
        {
            if (sun.IsVisibleInTree() && sun.ShadowEnabled && sun.DirectionalShadowMode == DirectionalLight3D.ShadowMode.Parallel4Splits)
                _splits.Add(sun, (sun.DirectionalShadowSplit1, sun.DirectionalShadowSplit2, sun.DirectionalShadowSplit3, sun.DirectionalShadowMaxDistance));
        }
        var seen = new HashSet<Mesh>();
        var levels = new List<int>();
        foreach (var node in viewport.GetTree().Root.FindChildren("*", "MultiMeshInstance3D", true, false).OfType<MultiMeshInstance3D>())
        {
            if (!node.IsVisibleInTree() || node.Multimesh is not { InstanceCount: > 0, Mesh: { } mesh }) continue;
            if (node.GetParent().Name == "Clutter")
            {
                _clutter.Add(node);
                continue;
            }

            if (node.GetParent().Name != "Objects") continue;
            _objects.Add(node);
            _bias.Add(node, node.LodBias);
            _shadows.Add(node, node.CastShadow);
            if (mesh is not ArrayMesh array) continue;
            _triangles[node] = Enumerable.Range(0, mesh.GetSurfaceCount())
                .Sum(i => Math.Max(array.SurfaceGetArrayIndexLen(i), array.SurfaceGetArrayLen(i)) / 3) * node.Multimesh.VisibleInstanceCount;
            if (node.MaterialOverride != null) continue;
            var masked = false;
            for (var i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                if (mesh.SurfaceGetMaterial(i) is ShaderMaterial shader &&
                    shader.Shader.ResourcePath.EndsWith("/foliage.gdshader", StringComparison.Ordinal))
                {
                    _wind.Add(node);
                    masked |= shader.GetShaderParameter("alpha_scissor").AsSingle() > 0;
                }
            }

            if (!masked) continue;
            _crowns.Add(node);
            if (seen.Add(mesh))
            {
                foreach (var value in mesh.Get("_surfaces").AsGodotArray())
                {
                    var surface = value.AsGodotDictionary();
                    levels.Add(surface.TryGetValue("lods", out var lods) ? lods.AsGodotArray().Count / 2 : 0);
                }
            }
        }

        foreach (var (node, count) in _triangles.OrderByDescending(p => p.Value).Take(8))
        {
            var mesh = node.Multimesh.Mesh;
            GD.Print($"RANGE top {count} in {node.Multimesh.VisibleInstanceCount} wind={_wind.Contains(node)} {mesh.ResourceName} {mesh.ResourcePath}");
        }

        GD.Print($"RANGE batches={_objects.Count} crowns={_crowns.Count} clutter={_clutter.Count} threshold={_threshold} crown_surface_lods=" +
            string.Join(',', levels.GroupBy(x => x).OrderBy(g => g.Key).Select(g => $"{g.Key}x{g.Count()}")));
    }

    // One static camera throughout. Restore all settings and allow the renderer to settle before normal timing.
    public bool Measuring(Viewport viewport)
    {
        const int interval = 60;
        var step = _frames / interval;
        if (step >= Stages.Length) return false;
        var stage = Stages[step];
        var frame = _frames++ % interval;
        if (frame == 0)
        {
            if (step == 0) Collect(viewport);
            _gpu.Clear();
            viewport.MeshLodThreshold = stage == "no-lods" ? 0 : stage == "coarser" ? _threshold * 2 : _threshold;
            viewport.DebugDraw = stage.StartsWith("overdraw", StringComparison.Ordinal)
                ? Viewport.DebugDrawEnum.Overdraw : Viewport.DebugDrawEnum.Disabled;
            foreach (var (sun, splits) in _splits)
            {
                (sun.DirectionalShadowSplit1, sun.DirectionalShadowSplit2, sun.DirectionalShadowSplit3) = stage switch
                {
                    "near-splits" => (0.05f, 0.1f, 0.25f),
                    "fit-splits" => (0.08f, 0.16f, 0.50f),
                    _ => (splits.A, splits.B, splits.C),
                };
                sun.DirectionalShadowMaxDistance = stage switch
                {
                    "range-50" => 50f,
                    "range-40" or "fit-splits" => 40f,
                    "range-36" => 36f,
                    "range-32" => 32f,
                    _ => splits.Far,
                };
            }

            foreach (var node in _objects)
            {
                var crown = _crowns.Contains(node);
                node.LodBias = stage switch
                {
                    "bias-half" => 0.5f,
                    "bias-quarter" => 0.25f,
                    "bias-eighth" => 0.125f,
                    _ => _bias[node],
                };
                node.Visible = stage != "no-objects" && !(crown && stage is "no-crowns" or "overdraw-no-crowns");
                node.CastShadow = stage == "no-object-shadows" || crown && stage == "no-crown-shadows"
                    || stage == "no-wind-shadows" && _wind.Contains(node)
                    || stage == "no-heavy-shadows" && _triangles.GetValueOrDefault(node) >= 30000
                    ? GeometryInstance3D.ShadowCastingSetting.Off : _shadows[node];
            }

            foreach (var node in _clutter) node.Visible = stage != "no-clutter";
        }

        if (frame >= 20) _gpu.Add(RenderLoads.RenderTimes(viewport).Item1);
        if (frame == interval - 1)
        {
            var load = RenderLoads.Sample(0, viewport);
            var heat = "";
            if (viewport.DebugDraw == Viewport.DebugDrawEnum.Overdraw)
            {
                using var image = viewport.GetTexture().GetImage();
                image.Convert(Image.Format.Rgb8);
                var pixels = image.GetData();
                heat = $" channelMean={pixels.Average(b => (double)b):F3}";
            }
            _gpu.Sort();
            GD.Print($"RANGE {stage} draws={load.DrawCalls} primitives={load.Primitives} shadow={load.ShadowDrawCalls}/{load.ShadowPrimitives} gpu={_gpu[20]:F3}{heat}");
        }

        return true;
    }
}
