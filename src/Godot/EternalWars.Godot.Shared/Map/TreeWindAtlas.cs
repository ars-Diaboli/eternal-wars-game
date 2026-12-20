using System.Buffers;
using System.Runtime.InteropServices;
using EternalWars.Godot.Shared.Cameras;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One HDR texel per tree on Low. Only membership changes upload roots.
/// The canvas samples the same shader clock, gust and rider as the full path (ADR-729).</summary>
internal sealed class TreeWindAtlas(MapObjectsView owner, MapViewContext context)
{
    public const int Width = 128;
    private const int BytesPerRoot = 12 * sizeof(float);
    private static readonly StringName Map = "tree_wind";
    private static readonly StringName Enabled = "use_tree_wind";
    private static TreeWindAtlas? _current;
    private readonly Stack<int> _free = [];
    private byte[] _data = [];
    private int _count;
    private bool _dirty;
    private SubViewport? _viewport;
    private ImageTexture? _texture;
    private ShaderMaterial? _material;

    public bool Low => context.LowGround;

    public int Add(ReadOnlySpan<float> row)
    {
        var basis = new Basis(new(row[0], row[4], row[8]), new(row[1], row[5], row[9]), new(row[2], row[6], row[10]));
        if (basis.Determinant() == 0) return 0;
        if (!_free.TryPop(out var id))
        {
            if (_count == Width * Width) return 0; // Additional trees use the ordinary shader.
            id = ++_count;
            if (_data.Length < id * BytesPerRoot)
                Array.Resize(ref _data, Math.Max(Width * 2 * BytesPerRoot, _data.Length * 2));
        }

        var inverse = basis.Inverse();
        var scale = Math.Max(0.0001f, basis.Y.Length());
        var root = MemoryMarshal.Cast<byte, Vector4>(_data.AsSpan((id - 1) * BytesPerRoot, BytesPerRoot));
        root[0] = new(row[3], row[7], row[11], (row[3] * 0.73f) + (row[11] * 0.91f));
        var x = inverse.X * scale;
        var z = inverse.Z * scale;
        root[1] = new(x.X, x.Y, x.Z, 0);
        root[2] = new(z.X, z.Y, z.Z, 0);
        _dirty = true;
        return id;
    }

    public void Free(int id) => _free.Push(id);

    public void Flush()
    {
        if (!Low || context.SceneryVisibility.TemporalTrees || !context.AtmosphereEnabled ||
            _count == _free.Count || !owner.IsVisibleInTree() ||
            owner.GetViewport().GetCamera3D() is not StrategyCamera { Cinematic: false })
        {
            Disable();
            return;
        }

        if (_dirty)
        {
            var height = _data.Length / (BytesPerRoot * Width);
            using var image = Image.CreateFromData(Width * 3, height, false, Image.Format.Rgbaf, _data);
            if (_viewport is null)
            {
                _texture = ImageTexture.CreateFromImage(image);
                _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/tree_wind.gdshader") };
                _material.SetShaderParameter("roots", _texture);
                _viewport = new SubViewport
                {
                    Name = "TreeWind", Disable3D = true, UseHdr2D = true, Size = new(Width, height),
                    RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
                };
                var rect = new ColorRect { Material = _material };
                _viewport.AddChild(rect);
                rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                owner.AddChild(_viewport);
            }
            else if (_viewport.Size.Y != height)
            {
                _texture!.SetImage(image);
                _viewport.Size = new(Width, height);
            }
            else _texture!.Update(image);
            _dirty = false;
        }

        if (_current == this || _viewport is null) return;
        _current?.Disable();
        _current = this;
        _viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        RenderingServer.GlobalShaderParameterSet(Map, _viewport.GetTexture());
        RenderingServer.GlobalShaderParameterSet(Enabled, true);
    }

    public void Disable()
    {
        if (_current != this) return;
        _current = null;
        RenderingServer.GlobalShaderParameterSet(Enabled, false);
        RenderingServer.GlobalShaderParameterSet(Map, default);
        _viewport!.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
    }

    public void Release()
    {
        Disable();
        _viewport?.QueueFree();
        _texture?.Dispose();
        _material?.Dispose();
    }
}

/// <summary>Visible and shadow draws may have different ordering. The logical slot
/// carries one shared texel address through both packed prefixes (ADR-729).</summary>
internal sealed class TreeWindBatch(TreeWindAtlas atlas)
{
    private int[] _indices = [];
    public bool Enabled => atlas.Low;

    public void Reset()
    {
        foreach (var id in _indices)
        {
            if (id > 0) atlas.Free(id);
        }

        Array.Clear(_indices);
    }

    public void Upload(MultiMesh multi, ReadOnlySpan<float> source, ReadOnlySpan<int> slots)
    {
        const int stride = CellBatch.Stride + 4;
        var size = multi.InstanceCount * stride;
        var packed = ArrayPool<float>.Shared.Rent(size);
        try
        {
            var output = packed.AsSpan(0, size);
            output.Clear();
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (_indices.Length <= slot) Array.Resize(ref _indices, Math.Max(_indices.Length * 2, slot + 1));
                var row = source.Slice(i * CellBatch.Stride, CellBatch.Stride);
                var target = output.Slice(i * stride, stride);
                row.CopyTo(target);
                ref var id = ref _indices[slot];
                if (id == 0) id = atlas.Add(row);
                if (id == 0) continue;
                target[16] = (id - 1) % TreeWindAtlas.Width;
                target[17] = (id - 1) / TreeWindAtlas.Width;
                target[19] = -1f; // Only tagged tree MultiMeshes with ordinary stems sample the atlas.
            }

            RenderingServer.MultimeshSetBuffer(multi.GetRid(), output);
        }
        finally
        {
            ArrayPool<float>.Shared.Return(packed);
        }
    }
}
