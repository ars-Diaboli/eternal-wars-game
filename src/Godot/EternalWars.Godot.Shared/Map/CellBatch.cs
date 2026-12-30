using System.Buffers;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// One mesh (a unit piece of a shape, one scenery model's mesh, a halo, a banner, a pickup's sparkles) as instances of one
/// <see cref="MultiMesh"/>, each with its place and colour, culled as a group. A freed instance is hidden (scaled to
/// nothing) and given to the next one. The instances are written into an array (a transform's 12 floats and the colour's 4 each) and go up
/// whole in one call (<see cref="Upload"/>); when they are all taken the instances are doubled.
/// </summary>
internal sealed class CellBatch
{
    internal const int Stride = 16; // a Transform3D's 12 floats, row by row with the origin last in each, then the colour's 4

    private readonly MultiMesh _multi;
    private readonly Action<CellBatch> _changed;
    private readonly Stack<int> _free = new();
    private readonly Aabb? _part;
    private readonly float _wind;
    private readonly float _rise;
    private readonly float _lodBias;
    private float[] _buffer = new float[Stride];
    private int _count;
    private bool _dirty;
    private Aabb _bounds;
    private bool _filtered;
    private bool _singleHidden;
    private EditorOcclusion? _occlusion;
    private readonly ShadowFrustum? _shadows;
    private readonly bool _winter;
    private SceneryCasters? _casters;
    private readonly TreeWindBatch? _windBatch;
    private TreeRegions? _trees;
    private CloseTreeBatches? _close;

    public void EnableCloseTrees() => _trees = new TreeRegions();

    /// <param name="changed">Told when the instances first change after an upload.</param>
    public CellBatch(Mesh mesh, Aabb? bounds, Action<CellBatch> changed, Material? finish, bool guard, ShadowFrustum? shadows, bool winter,
        TreeShadowLevels? tree, TreeWindAtlas? wind, float rise = 0f, bool site = false)
    {
        _rise = rise;
        _winter = winter;
        var lodBias = bounds is null ? SceneryLod.BiasOf(mesh) : 0f;
        // A skinned guard already has its own animated material and motion bounds.
        if (lodBias > 0f && !guard)
        {
            // A single material can ride on the batch without duplicating any vertex or index buffers.
            if (finish is null && mesh.GetSurfaceCount() == 1)
            {
                finish = mesh.SurfaceGetMaterial(0);
            }

            if (finish is null) mesh = Foliage.ScenerySurface(mesh, site);
            else finish = Foliage.ScenerySurface(finish, mesh.GetAabb(), site);
        }

        _multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, CustomAabb = bounds ?? default };
        if (bounds is null)
        {
            _part = guard ? GuardBounds(mesh.GetAabb()) : mesh.GetAabb();
            _wind = Foliage.WindReach(mesh, finish, out var bounded);
            _shadows = bounded ? shadows : null;
            _lodBias = lodBias;
        }

        Node = _lodBias > 0 ? new SceneryBatch() : new MultiMeshInstance3D();
        Node.Multimesh = _multi;
        Node.MaterialOverride = finish;
        Node.Name = "Cells";
        if (_shadows is not null && tree is not null)
        {
            if (wind is not null) _windBatch = new TreeWindBatch(wind);
            _casters = new SceneryCasters(Node, _shadows, winter, tree, _windBatch);
        }
        _changed = changed;
    }

    public MultiMeshInstance3D Node { get; }

    public void RefreshWind()
    {
        if (_windBatch is not null) Change();
    }

    public void ShadowsChanged()
    {
        if (!_dirty && _free.Count != _count)
        {
            if (_casters is not null) SubmitCasters();
            else if (_shadows is not null) ShowSingle(_shadows, false);
        }
    }

    // A fitted singleton already has a tight motion-expanded box. Test it
    // directly, without allocating a group or rewriting its instance buffer.
    private void ShowSingle(ShadowFrustum view, bool upload)
    {
        var centre = _bounds.GetCenter();
        var half = _bounds.Size * 0.5f;
        var hidden = !view.CanReach(new(centre.X, centre.Y, centre.Z), new(half.X, half.Y, half.Z));
        if (upload || hidden != _singleHidden) Node.Visible = !hidden;
        _singleHidden = hidden;
    }

    public void ViewChanged(EditorOcclusion? occlusion)
    {
        _occlusion = occlusion;
        // The renderer already rejects a whole off-screen region. Recheck its prefix when
        // it re-enters the view, or restore it unconditionally for the full-map camera.
        if (!_dirty && _free.Count != _count && _part is { } part &&
            (occlusion is null ? _filtered : !occlusion.Outside(_bounds)))
        {
            UploadFitted(part, refit: false);
        }
    }

    // Include the idle wing and tail sweep, lift and map camera compensation.
    private static Aabb GuardBounds(Aabb rest)
    {
        var reach = rest.Position.Abs().Max(rest.End.Abs()).Length() * 1.6f + 0.3f;
        return new Aabb(-Vector3.One * reach, Vector3.One * (2 * reach));
    }

    // Only the MultiMesh belongs to this batch. The model mesh and materials may still be shared.
    public void Release()
    {
        _close?.Release();
        _casters?.Release();
        if (Node is SceneryBatch batch) batch.ReleaseCaster();
        Node.Multimesh = null;
        Node.MaterialOverride = null;
        Node.MaterialOverlay = null;
        _multi.Dispose();
    }

    public (CellBatch Batch, int Slot) Add(Transform3D place, Color color, Vector3? anchor = null)
    {
        if (!_free.TryPop(out var slot))
        {
            slot = _count++;
            if (_buffer.Length < _count * Stride)
            {
                Array.Resize(ref _buffer, _buffer.Length * 2);
            }
        }

        if (_trees is not null)
        {
            var root = anchor ?? place.Origin;
            _trees.Add(slot, root.X / MapSpace.TileSize, root.Z / MapSpace.TileSize);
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

    /// <summary>Hoist one banner without touching the other cloths in the batch.</summary>
    public void SetHeight(int slot, float y)
    {
        _buffer[(slot * Stride) + 7] = y;
        Change();
    }

    /// <summary>The instance is hidden: all zeros, a transform that scales to nothing.</summary>
    public void Remove(int slot)
    {
        _trees?.Remove(slot);
        _buffer.AsSpan(slot * Stride, Stride).Clear();
        _free.Push(slot);
        Change();
    }

    /// <summary>The instances as written, in one call; the instance count doubles when they no longer fit.</summary>
    public void Upload()
    {
        _windBatch?.Reset();
        _dirty = false;
        var capacity = _buffer.Length / Stride;
        if (_multi.InstanceCount != capacity)
        {
            _multi.InstanceCount = capacity;
        }

        if (_part is { } part)
        {
            UploadFitted(part);
            return;
        }

        RenderingServer.MultimeshSetBuffer(_multi.GetRid(), _buffer);
        _multi.VisibleInstanceCount = _free.Count == _count ? 0 : _count;
    }

    // Keep logical slot handles stable for removal and undo. Only the submitted prefix must be dense.
    private void UploadFitted(Aabb part, bool refit = true)
    {
        _close?.Hide();
        if (_free.Count == _count)
        {
            _casters?.ClearStaticShadow();
            Node.Visible = false;
            _multi.VisibleInstanceCount = 0;
            return;
        }

        if (_shadows is not null && (_casters is not null || _count - _free.Count >= 2))
        {
            _casters ??= new SceneryCasters(Node, _shadows, _winter);
            _casters.Reset(_buffer.Length / Stride);
            Pack(part, null, refit: true);
            SubmitCasters();
            return;
        }

        var packed = _free.Count == 0 && _occlusion is null ? null : ArrayPool<float>.Shared.Rent(_buffer.Length);
        try
        {
            var count = Pack(part, packed, refit);
            var filtered = count < _count - _free.Count;
            if (!refit && !filtered && !_filtered) return;
            _filtered = filtered;
            if (count == 0)
            {
                Node.Visible = false;
                _multi.VisibleInstanceCount = 0;
                return;
            }

            var upload = (packed ?? _buffer).AsSpan(0, _buffer.Length);
            if (packed is not null)
            {
                upload[(count * Stride)..].Clear();
            }

            RenderingServer.MultimeshSetBuffer(_multi.GetRid(), upload);
            _multi.VisibleInstanceCount = count;
            if (_shadows is not null) ShowSingle(_shadows, true);
            else Node.Visible = true;
        }
        finally
        {
            if (packed is not null)
            {
                ArrayPool<float>.Shared.Return(packed);
            }
        }
    }

    private void SubmitCasters()
    {
        if (_trees is { Split: true } && _shadows!.CloseTrees)
        {
            if (_close is not { Active: true })
            {
                var centre = _bounds.GetCenter();
                var half = _bounds.Size * 0.5f;
                if (!_shadows.CanReach(new(centre.X, centre.Y, centre.Z), new(half.X, half.Y, half.Z)))
                {
                    _casters!.Submit(_bounds, _buffer);
                    return;
                }
                // Dead trees can have a pending static shadow bake for the wide region.
                _casters!.ClearStaticShadow();
                Node.Visible = false;
                _close ??= new CloseTreeBatches(_casters);
                Pack(_part!.Value, null, refit: false, _close);
            }

            _close.Submit(_buffer, _lodBias);
            return;
        }

        if (_close is { Active: true })
        {
            // Refit the wide draw even when exactly the same slots are still visible.
            _close.Hide();
            _casters!.Reset(_buffer.Length / Stride);
            Pack(_part!.Value, null, refit: true);
        }
        _casters!.Submit(_bounds, _buffer);
    }

    // Fit only on a dirty upload or the first close submission for a grove.
    private int Pack(Aabb part, float[]? packed, bool refit, CloseTreeBatches? close = null)
    {
        Aabb? bounds = null;
        var scaleSquared = 0f;
        var count = 0;
        for (var slot = 0; slot < _count; slot++)
        {
            var at = _buffer.AsSpan(slot * Stride, Stride);
            var basis = new Basis(new(at[0], at[4], at[8]), new(at[1], at[5], at[9]), new(at[2], at[6], at[10]));
            if (basis == default)
            {
                continue;
            }

            var place = new Transform3D(basis, new(at[3], at[7], at[11]));
            var box = place * part;
            if (_rise > 0)
            {
                var vertical = Vector3.Up * _rise;
                box = new Aabb(box.Position - vertical, box.Size + vertical * 2);
            }
            if (refit && _lodBias > 0)
            {
                scaleSquared = Math.Max(scaleSquared, Math.Max(basis.X.LengthSquared(), Math.Max(basis.Y.LengthSquared(), basis.Z.LengthSquared())));
            }
            if (_wind > 0)
            {
                var margin = new Vector3(1, 0, 1) * (_wind * Math.Max(basis.Y.Length(), 0.0001f));
                box = new Aabb(box.Position - margin, box.Size + margin * 2);
            }

            // Fit and select native LOD on the original group before filtering either view.
            if (refit) bounds = bounds?.Merge(box) ?? box;
            if (close is not null)
            {
                var (cell, size) = _trees!.At(slot);
                close.Add(cell, slot, box, place, size);
            }
            else
            {
                _casters?.Add(slot, box, place);
            }
            if (_occlusion?.Hidden(box) == true) continue;
            if (packed is not null)
            {
                at.CopyTo(packed.AsSpan(count * Stride, Stride));
            }

            count++;
        }

        if (refit)
        {
            _multi.CustomAabb = _bounds = bounds ?? default;
            if (Node is SceneryBatch scenery && bounds is { } fitted)
            {
                scenery.Bind(fitted, _lodBias * Mathf.Sqrt(scaleSquared));
            }
        }

        return count;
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
