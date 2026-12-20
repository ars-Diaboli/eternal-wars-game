using System.Runtime.InteropServices;
using Godot;
using RD = Godot.RenderingDevice;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Strategy camera only. Shade opaque surfaces before the screen copy used by the grade and fog (ADR-719).</summary>
internal partial class MapAmbientLight : CompositorEffect
{
    private static readonly StringName Context = "map_ambient_light";
    private static readonly StringName Even = "even";
    private static readonly StringName Odd = "odd";
    private static readonly StringName Attenuation = "attenuation";
    private static readonly StringName Clustered = "forward_clustered";
    private static readonly StringName Normals = "normal_roughness";

    private readonly Pass _integrate = new();
    private readonly Pass _resolve = new();
    private RD? _device;
    private Rid _sampler;
    private Transform3D _pose;
    private Projection _lens;
    private Vector2I _size;
    private Rid _last;
    private int _revision;
    private int _applied;
    private int _frame;
    private bool _temporal;
    private bool _showReuse;
    private volatile bool _released;
    private Action? _fallback;

    public MapAmbientLight()
    {
        EffectCallbackType = EffectCallbackTypeEnum.PostSky;
        AccessResolvedColor = true;
        AccessResolvedDepth = true;
        NeedsNormalRoughness = true;
    }

    public static MapAmbientLight? Attach(Camera3D camera, Action fallback)
    {
        if (LaunchArguments.NativeSsao || camera.Compositor is not null || RenderingServer.GetRenderingDevice() is null)
            return null;

        var light = new MapAmbientLight
        {
            _temporal = !LaunchArguments.NoLightHistory, _showReuse = LaunchArguments.ShowLightHistory, _fallback = fallback,
        };
        if (!light._integrate.Load("map_gtao") || !light._resolve.Load("map_gtao_resolve"))
        {
            light.Dispose();
            return null;
        }

        camera.Compositor = new Compositor { CompositorEffects = [light] };
        return light;
    }

    // Main-thread events invalidate history without touching render-thread resources.
    public void Invalidate() => Interlocked.Increment(ref _revision);

    public void Detach(Camera3D camera)
    {
        _released = true;
        if (IsInstanceValid(camera)) camera.Compositor = null;
        RenderingServer.CallOnRenderThread(Callable.From(Release));
    }

    private void Release()
    {
        if (_device is not { } rd) return;
        _integrate.Release(rd);
        _resolve.Release(rd);
        if (_sampler.IsValid) rd.FreeRid(_sampler);
        _device = null;
    }

    public override void _RenderCallback(int effectCallbackType, RenderData renderData)
    {
        if (_released || effectCallbackType != (int)EffectCallbackTypeEnum.PostSky) return;
        if (renderData.GetRenderSceneBuffers() is not RenderSceneBuffersRD buffers || buffers.GetViewCount() != 1
            || !buffers.HasTexture(Clustered, Normals))
        {
            Fail();
            return;
        }

        var size = buffers.GetInternalSize();
        if (size.X <= 0 || size.Y <= 0) return;
        if (_device is null)
        {
            _device = RenderingServer.GetRenderingDevice();
            using var state = new RDSamplerState();
            _sampler = _device.SamplerCreate(state);
            if (!_sampler.IsValid || !_integrate.Create(_device) || !_resolve.Create(_device))
            {
                Fail();
                return;
            }
        }

        var half = (size + Vector2I.One) / 2;
        if (_size != size) buffers.ClearContext(Context);
        var previous = Buffer(buffers, (_frame & 1) == 0 ? Odd : Even, half);
        var next = Buffer(buffers, (_frame & 1) == 0 ? Even : Odd, half);
        var attenuation = Buffer(buffers, Attenuation, half, RD.DataFormat.R16G16Sfloat);
        var colour = buffers.GetColorLayer(0);
        var depth = buffers.GetDepthLayer(0);
        var normals = buffers.GetTextureSlice(Clustered, Normals, 0, 0, 1, 1);
        var scene = renderData.GetRenderSceneData();
        var pose = scene.GetCamTransform();
        var lens = scene.GetCamProjection();
        if (lens.Z.W != -1f || lens.W.Z <= 0f || lens.Z.Z < 0f)
        {
            Fail();
            return;
        }

        var revision = Volatile.Read(ref _revision);
        var reuse = _temporal && _last == previous && _size == size && _applied == revision && CanReproject(pose, lens);
        var motion = reuse ? new Projection(_pose.AffineInverse() * pose) : Projection.Identity;
        // RenderSceneData supplies the GPU perspective matrix, including reverse Z.
        // depth = -Z.z + W.z / distance. Projection.GetZNear expects a CPU projection.
        Span<Vector4> parameters = stackalloc Vector4[7];
        parameters[0] = motion.X;
        parameters[1] = motion.Y;
        parameters[2] = motion.Z;
        parameters[3] = motion.W;
        parameters[4] = new(lens.X.X, lens.Y.Y, 1f / lens.W.Z, lens.Z.Z / lens.W.Z);
        parameters[5] = new(1f / size.X, 1f / size.Y, (_frame & 1) + (LaunchArguments.LegacyGtao ? 2 : 0),
            !reuse ? 0f : _showReuse ? 2f : 1f);
        parameters[6] = new(lens.Z.X, lens.Z.Y, _lens.Z.X, _lens.Z.Y);

        if (!_integrate.Dispatch(_device, _sampler, [depth, normals, colour, previous, next, attenuation], 0b001011, parameters, half)
            || !_resolve.Dispatch(_device, _sampler, [depth, attenuation, colour], 0b011, parameters.Slice(4, 2), size))
        {
            Fail();
            return;
        }

        _pose = pose;
        _lens = lens;
        _applied = revision;
        _size = size;
        _last = next;
        _frame++;
    }

    // Subpixel jitter changes only the projection centre. Reproject that shift in
    // the shader and discard previous samples on real changes of lens or cuts.
    private bool CanReproject(Transform3D pose, Projection lens) =>
        _lens.X == lens.X && _lens.Y == lens.Y && _lens.W == lens.W && _lens.Z.Z == lens.Z.Z
        && pose.Origin.DistanceSquaredTo(_pose.Origin) < 4f && pose.Basis.Z.Dot(_pose.Basis.Z) > 0.99f
        && pose.Basis.X.Dot(_pose.Basis.X) > 0.99f;

    private static Rid Buffer(RenderSceneBuffersRD buffers, StringName name, Vector2I size,
        RD.DataFormat format = RD.DataFormat.R16G16B16A16Sfloat) =>
        buffers.CreateTexture(Context, name, format,
            (uint)(RD.TextureUsageBits.SamplingBit | RD.TextureUsageBits.StorageBit), RD.TextureSamples.Samples1,
            size, 1, 1, true, false);

    private void Fail()
    {
        _released = true;
        GD.PushWarning("Map ambient light unavailable. Restoring native SSAO.");
        Callable.From(_fallback!).CallDeferred();
    }

    // Godot owns the per-viewport textures and caches descriptor sets by binding.
    private sealed class Pass
    {
        private RDShaderSpirV? _code;
        private Rid _shader;
        private Rid _pipeline;
        private readonly global::Godot.Collections.Array<RDUniform> _bindings = [];

        public bool Load(string file)
        {
            _code = GD.Load<RDShaderFile>($"res://shared/shaders/{file}.glsl")?.GetSpirV();
            return _code is not null && string.IsNullOrEmpty(_code.CompileErrorCompute);
        }

        public bool Create(RD rd)
        {
            _shader = rd.ShaderCreateFromSpirV(_code!);
            if (!_shader.IsValid) return false;
            _pipeline = rd.ComputePipelineCreate(_shader);
            return _pipeline.IsValid;
        }

        public bool Dispatch(RD rd, Rid sampler, ReadOnlySpan<Rid> textures, int sampled,
            ReadOnlySpan<Vector4> parameters, Vector2I size)
        {
            for (var i = 0; i < textures.Length; i++)
            {
                if (!textures[i].IsValid) return false;
                var reads = (sampled & (1 << i)) != 0;
                if (_bindings.Count == i)
                    _bindings.Add(new RDUniform { Binding = i, UniformType = reads ? RD.UniformType.SamplerWithTexture : RD.UniformType.Image });
                var binding = _bindings[i];
                binding.ClearIds();
                if (reads) binding.AddId(sampler);
                binding.AddId(textures[i]);
            }

            var set = UniformSetCacheRD.GetCache(_shader, 0, _bindings);
            if (!set.IsValid) return false;
            var bytes = MemoryMarshal.AsBytes(parameters);
            var list = rd.ComputeListBegin();
            rd.ComputeListBindComputePipeline(list, _pipeline);
            rd.ComputeListBindUniformSet(list, set, 0);
            rd.ComputeListSetPushConstant(list, bytes, (uint)bytes.Length);
            rd.ComputeListDispatch(list, (uint)(size.X + 7) / 8, (uint)(size.Y + 7) / 8, 1);
            rd.ComputeListEnd();
            return true;
        }

        public void Release(RD rd)
        {
            foreach (var binding in _bindings) binding.Dispose();
            _bindings.Clear();
            if (_shader.IsValid) rd.FreeRid(_shader); // also frees the dependent pipeline
        }
    }
}
