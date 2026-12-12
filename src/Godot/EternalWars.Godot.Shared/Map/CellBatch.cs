using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// One mesh (a unit piece of a shape, one scenery model's mesh, a halo, a banner, a pickup's sparkles) as instances of one
/// <see cref="MultiMesh"/>, each with its place and colour, within fixed bounds the renderer culls by. A freed instance is hidden (scaled to
/// nothing) and given to the next one. The instances are written into an array (a transform's 12 floats and the colour's 4 each) and go up
/// whole in one call (<see cref="Upload"/>); when they are all taken the instances are doubled.
/// </summary>
internal sealed class CellBatch
{
    private const int Stride = 16; // a Transform3D's 12 floats, row by row with the origin last in each, then the colour's 4

    private readonly MultiMesh _multi;
    private readonly Action<CellBatch> _changed;
    private readonly Stack<int> _free = new();
    private float[] _buffer = new float[64 * Stride];
    private int _count;
    private bool _dirty;

    /// <param name="changed">Told when the instances first change after an upload.</param>
    public CellBatch(Mesh mesh, Aabb bounds, Action<CellBatch> changed)
    {
        _multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, CustomAabb = bounds };
        Node = new MultiMeshInstance3D { Multimesh = _multi, Name = "Cells" };
        _changed = changed;
    }

    public MultiMeshInstance3D Node { get; }

    public (CellBatch Batch, int Slot) Add(Transform3D place, Color color)
    {
        if (!_free.TryPop(out var slot))
        {
            slot = _count++;
            if (_buffer.Length < _count * Stride)
            {
                Array.Resize(ref _buffer, _buffer.Length * 2);
            }
        }

        var at = _buffer.AsSpan(slot * Stride, Stride);
        var (basis, origin) = (place.Basis, place.Origin);
        (at[0], at[1], at[2], at[3]) = (basis.Row0.X, basis.Row0.Y, basis.Row0.Z, origin.X);
        (at[4], at[5], at[6], at[7]) = (basis.Row1.X, basis.Row1.Y, basis.Row1.Z, origin.Y);
        (at[8], at[9], at[10], at[11]) = (basis.Row2.X, basis.Row2.Y, basis.Row2.Z, origin.Z);
        (at[12], at[13], at[14], at[15]) = (color.R, color.G, color.B, color.A);
        Change();
        return (this, slot);
    }

    /// <summary>The instance is hidden: all zeros, a transform that scales to nothing.</summary>
    public void Remove(int slot)
    {
        _buffer.AsSpan(slot * Stride, Stride).Clear();
        _free.Push(slot);
        Change();
    }

    /// <summary>The instances as written, in one call; the instance count doubles (from 64) when they no longer fit.</summary>
    public void Upload()
    {
        _dirty = false;
        if (_count > _multi.InstanceCount)
        {
            var instances = Math.Max(64, _multi.InstanceCount);
            while (instances < _count)
            {
                instances *= 2;
            }

            _multi.InstanceCount = instances;
        }

        var size = _multi.InstanceCount * Stride;
        if (_buffer.Length < size)
        {
            Array.Resize(ref _buffer, size);
        }

        RenderingServer.MultimeshSetBuffer(_multi.GetRid(), _buffer.AsSpan(0, size));
        _multi.VisibleInstanceCount = _count;
    }

    private void Change()
    {
        if (!_dirty)
        {
            _dirty = true;
            _changed(this);
        }
    }
}

internal static class KnownObjectExtensions
{
    public static MapPosition VisitPosition(this KnownObject known) =>
        known.Position.Offset(known.Footprint.VisitOffset.Dx, known.Footprint.VisitOffset.Dy);
}
