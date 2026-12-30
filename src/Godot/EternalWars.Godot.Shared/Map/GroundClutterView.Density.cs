using System.Runtime.InteropServices;
using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class GroundClutterView
{
    private readonly Dictionary<MultiMeshInstance3D, CoverBatch> _density = [];
    private float _coverPixels = float.PositiveInfinity;
    private float _eyeHeight = float.NegativeInfinity;

    // Fit the whole chunk once at upload. Thinning a visible prefix must not
    // change the mesh thresholds or feed back into density selection.
    private static void FitCover(SceneryBatch node, ClutterModels.Model model, ReadOnlySpan<float> data)
    {
        var part = model.Mesh.GetAabb();
        var maxScaleSquared = 0f;
        Aabb? bounds = null;
        foreach (ref readonly var r in MemoryMarshal.Cast<float, System.Numerics.Matrix4x4>(data))
        {
            var basis = new Basis(new(r.M11, r.M21, r.M31), new(r.M12, r.M22, r.M32), new(r.M13, r.M23, r.M33));
            var box = new Transform3D(basis, new(r.M14, r.M24, r.M34)) * part;
            bounds = bounds?.Merge(box) ?? box;
            // Ground cover is uniformly scaled, including on slopes.
            maxScaleSquared = Math.Max(maxScaleSquared, basis.X.LengthSquared());
        }

        if (bounds is { } fitted)
        {
            node.Multimesh.CustomAabb = fitted;
            node.Bind(fitted, model.Bias * Mathf.Sqrt(maxScaleSquared));
        }
    }

    internal void SelectDensity(Transform3D pose, bool orthographic, float projection, bool close)
    {
        if (!_built || !IsVisibleInTree()) return;
        if (_closeCover is not null && _closeCover.Visible != close)
        {
            _wideCover!.Visible = !close;
            _closeCover.Visible = close;
        }
        if (LaunchArguments.FullCover) return;

        // Project at the plane of this level. Panning at fixed zoom must not shuffle the meadow.
        var height = pose.Origin.Y + (_level * MapSpace.LevelSpacing);
        var pixels = orthographic ? projection : projection * Math.Abs(pose.Basis.Z.Y) / Math.Max(0.01f, height);
        if (_coverPixels == pixels && _eyeHeight == pose.Origin.Y)
        {
            return;
        }

        _coverPixels = pixels;
        _eyeHeight = pose.Origin.Y;
        foreach (var batch in _density.Values)
        {
            batch.Select(pixels, _eyeHeight);
        }
    }

    // Keep the entire buffer, changing only the visible prefix as the lens or render scale changes.
    private sealed class CoverBatch(MultiMeshInstance3D node, ClutterModels.Model model, int index)
    {
        private float[] _thresholds = [];
        private int _count;
        private int _visible;
        private float _highest;

        public void Order(Span<float> data, int level, float pixels, float eyeHeight, float highest)
        {
            // Each 16-float record contains three transform rows and the colour. Move them together.
            var records = MemoryMarshal.Cast<float, System.Numerics.Matrix4x4>(data);
            _count = records.Length;
            if (_thresholds.Length < _count)
            {
                Array.Resize(ref _thresholds, _count);
            }

            // Both partitions use the same height bound for shader flattening.
            _highest = highest;
            for (var i = 0; i < _count; i++)
            {
                ref readonly var record = ref records[i];
                var scale = new Vector3(record.M11, record.M21, record.M31).Length();
                _thresholds[i] = CoverDensity.Threshold(record.M14, record.M34, level, index, model.DensitySide * scale);
                _highest = Math.Max(_highest, record.M24);
            }

            _thresholds.AsSpan(0, _count).Sort(records);
            _visible = -1;
            Select(pixels, eyeHeight);
        }

        public void Select(float pixels, float eyeHeight)
        {
            // Actual root distance can only be greater, so we never assume more flattening than the shader.
            if (model.Family == "grass")
            {
                pixels *= CoverDensity.GrassExtent(eyeHeight - _highest);
            }

            var count = LaunchArguments.FullCover ? _count : CoverDensity.Visible(_thresholds.AsSpan(0, _count), pixels);
            if (count != _visible)
            {
                node.Multimesh.VisibleInstanceCount = _visible = count;
                node.Visible = count > 0;
            }
        }
    }
}
