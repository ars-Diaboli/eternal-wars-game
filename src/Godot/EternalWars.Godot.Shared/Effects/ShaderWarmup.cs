using Godot;

namespace EternalWars.Godot.Shared.Effects;

/// <summary>
/// Shader warm-up (ADR-494): a few frames after a game's world is built, every distinct way the world is drawn — each mesh surface's material
/// and vertex format, each batch's (multimesh) format, each particle system, fog volume, caption and sprite, and one of each of the effects
/// made later (<see cref="Vfx"/>) — is drawn once, tiny, in a hidden 64 × 64 viewport with a world of its own, lit by a copy of the sun and
/// seen through the map's environment, for <see cref="Frames"/> frames; then the viewport frees itself. So the render pipelines the glow,
/// water, terrain, foliage and particle shaders need are compiled at the start (Godot keeps them in its pipeline cache), not the first time
/// the camera comes upon one in play. Looks only.
/// </summary>
public partial class ShaderWarmup : SubViewport
{
    /// <summary>How many frames the copies are drawn: the first compiles, the next take the specialised variants and the particles' second step.</summary>
    public const int Frames = 3;

    private const int Side = 64;

    private readonly Node3D _stage = new() { Name = "Stage" };
    private IReadOnlyList<Node> _roots = [];
    private Func<IEnumerable<Node3D>> _extras = () => [];
    private DirectionalLight3D? _sun;
    private global::Godot.Environment? _environment;
    private int _delay;
    private int _frame = -1;
    private PipelineCounts _before;

    /// <summary>The warm-up has drawn everything: how many copies, and the pipelines compiled meanwhile.</summary>
    public event Action<int, PipelineCounts>? Finished;

    /// <summary>How many copies were drawn (known once the warm-up has begun drawing).</summary>
    public int Copies { get; private set; }

    /// <summary>
    /// Adds a warm-up under <paramref name="host"/>: after <paramref name="delayFrames"/> frames (the views build their pieces meanwhile) it
    /// copies what is under <paramref name="roots"/> (hidden nodes too) and what <paramref name="extras"/> makes, lit by a copy of
    /// <paramref name="sun"/>, seen through <paramref name="environment"/>.
    /// </summary>
    public static ShaderWarmup Start(
        Node host, IReadOnlyList<Node> roots, DirectionalLight3D? sun, global::Godot.Environment? environment, Func<IEnumerable<Node3D>>? extras = null,
        int delayFrames = 2)
    {
        var warmup = new ShaderWarmup
        {
            Name = "ShaderWarmup", Size = new Vector2I(Side, Side), OwnWorld3D = true, TransparentBg = false,
            RenderTargetUpdateMode = UpdateMode.Disabled, _roots = roots, _sun = sun, _environment = environment, _delay = delayFrames,
            _extras = extras ?? (() => []),
        };
        // A replay seek can discard the viewport during the delay, before Build runs.
        warmup.AddChild(warmup._stage);
        host.AddChild(warmup);
        return warmup;
    }

    /// <summary>
    /// One of each effect <see cref="Vfx"/> makes, for <paramref name="extras"/>: their materials exist only once they play; and one of each batch
    /// the map's objects draw their pieces, sparkles and smoke with (ADR-529), which exist only once an object the person knows has them.
    /// </summary>
    public static IEnumerable<Node3D> Effects() =>
        [
            Vfx.Dust(Colors.Tan), Vfx.Burst(Colors.Orange), Vfx.Aura(Colors.Green), Vfx.Fireflies(Vector3.One), .. Map.PieceMeshes.Samples(),
            .. Map.LastingEffects.Samples(),
            .. Battle.BattleEffects.Samples(), .. Battle.BattleZoneView.Samples(),
        ];

    public override void _Process(double delta)
    {
        if (_delay-- > 0)
        {
            return;
        }

        if (_frame < 0)
        {
            Build();
            _before = PipelineCounts.Now();
            RenderTargetUpdateMode = UpdateMode.Always;
            _frame = 0;
            return;
        }

        if (++_frame < Frames)
        {
            return;
        }

        Finished?.Invoke(Copies, PipelineCounts.Now() - _before);
        QueueFree();
    }

    private void Build()
    {
        var camera = new Camera3D { Name = "Camera", Position = new Vector3(0, 1.2f, 3f), Far = 100f, Environment = _environment };
        AddChild(camera);
        camera.LookAt(Vector3.Zero);
        camera.Current = true;
        if (_sun is not null)
        {
            AddChild(new DirectionalLight3D
            {
                Name = "Sun", Rotation = _sun.GlobalRotation, ShadowEnabled = _sun.ShadowEnabled, LightColor = _sun.LightColor,
                DirectionalShadowMode = _sun.DirectionalShadowMode, ShadowBlur = _sun.ShadowBlur, LightAngularDistance = _sun.LightAngularDistance,
            });
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var root in _roots.Where(GodotObject.IsInstanceValid))
        {
            Collect(root, seen);
        }

        foreach (var extra in _extras())
        {
            Place(extra, extra is GeometryInstance3D geometry ? geometry.GetAabb() : new Aabb(-Vector3.One / 2, Vector3.One));
        }
    }

    /// <summary>Copies the first of each way of drawing under <paramref name="node"/>; another viewport's world (a picture) is left alone.</summary>
    private void Collect(Node node, HashSet<string> seen)
    {
        if (node is Viewport || node == this)
        {
            return;
        }

        switch (node)
        {
            case MultiMeshInstance3D { Multimesh.Mesh: { } mesh } batch when seen.Add("multi" + Key(batch, mesh) + Format(batch.Multimesh)):
                Place(Batch(batch), mesh.GetAabb());
                break;
            case MeshInstance3D { Mesh: { } mesh } instance when seen.Add("mesh" + Key(instance, mesh)):
                Place(Copy(instance), mesh.GetAabb());
                break;
            case GpuParticles3D particles when seen.Add("particles" + Rid(particles.ProcessMaterial) + Rid(particles.DrawPass1) + Rid(particles.MaterialOverride)):
                Place(Copy(particles), new Aabb(-Vector3.One / 2, Vector3.One));
                break;
            case FogVolume fog when seen.Add("fog" + Rid(fog.Material) + fog.Shape):
                Place(Copy(fog), new Aabb(-Vector3.One / 2, Vector3.One));
                break;
            case Label3D label when seen.Add($"label{label.Billboard}{label.Shaded}{label.NoDepthTest}{label.AlphaCut}{label.DoubleSided}{label.FixedSize}{label.RenderPriority}"):
                Place(Copy(label), new Aabb(-Vector3.One / 2, Vector3.One));
                break;
            case Sprite3D sprite when seen.Add($"sprite{sprite.Billboard}{sprite.Shaded}{sprite.NoDepthTest}{sprite.AlphaCut}{sprite.DoubleSided}{sprite.TextureFilter}"):
                Place(Copy(sprite), new Aabb(-Vector3.One / 2, Vector3.One));
                break;
        }

        foreach (var child in node.GetChildren())
        {
            Collect(child, seen);
        }
    }

    /// <summary>Puts a copy at the middle of the stage, shrunk to about a unit, visible, its own children gone.</summary>
    private void Place(Node3D copy, Aabb box)
    {
        foreach (var child in copy.GetChildren())
        {
            copy.RemoveChild(child);
            child.QueueFree();
        }

        var size = Math.Max(box.Size.X, Math.Max(box.Size.Y, box.Size.Z));
        var scale = size > 0.001f ? 1f / size : 1f;
        copy.Transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * scale), -box.GetCenter() * scale);
        copy.Visible = true;
        if (copy is GeometryInstance3D geometry)
        {
            geometry.VisibilityRangeBegin = 0;
            geometry.VisibilityRangeEnd = 0;
            geometry.Layers = 1;
        }

        if (copy is GpuParticles3D particles)
        {
            particles.OneShot = false;
            particles.Emitting = true;
            particles.Amount = Math.Min(particles.Amount, 4);
        }

        _stage.AddChild(copy);
        Copies++;
    }

    /// <summary>A copy without scripts, signals or groups (a script's node becomes its engine class).</summary>
    private static T Copy<T>(T node)
        where T : Node3D => (T)node.Duplicate(0);

    /// <summary>A batch of one: the same mesh, materials and per-instance data, without the original's thousands of instances.</summary>
    private static MultiMeshInstance3D Batch(MultiMeshInstance3D batch)
    {
        var source = batch.Multimesh;
        var multimesh = new MultiMesh
        {
            TransformFormat = source.TransformFormat, UseColors = source.UseColors, UseCustomData = source.UseCustomData, Mesh = source.Mesh, InstanceCount = 1,
        };
        if (source.TransformFormat == MultiMesh.TransformFormatEnum.Transform3D)
        {
            multimesh.SetInstanceTransform(0, Transform3D.Identity);
        }
        else
        {
            multimesh.SetInstanceTransform2D(0, Transform2D.Identity);
        }

        if (source.UseColors)
        {
            multimesh.SetInstanceColor(0, Colors.White);
        }

        return new MultiMeshInstance3D
        {
            Multimesh = multimesh, MaterialOverride = batch.MaterialOverride, MaterialOverlay = batch.MaterialOverlay, CastShadow = batch.CastShadow,
        };
    }

    /// <summary>What decides how a geometry is drawn: each surface's material, vertex format and primitive, the overrides, the shadow.</summary>
    private static string Key(GeometryInstance3D geometry, Mesh mesh)
    {
        var parts = new List<string> { Rid(geometry.MaterialOverride), Rid(geometry.MaterialOverlay), geometry.CastShadow.ToString(), geometry.Transparency > 0 ? "t" : "" };
        for (var i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            var material = geometry is MeshInstance3D instance ? instance.GetSurfaceOverrideMaterial(i) ?? mesh.SurfaceGetMaterial(i) : mesh.SurfaceGetMaterial(i);
            var format = mesh is ArrayMesh array ? ((long)array.SurfaceGetFormat(i)).ToString(System.Globalization.CultureInfo.InvariantCulture) : mesh.GetClass();
            parts.Add($"{Rid(material)}/{format}");
        }

        return string.Join('|', parts);
    }

    private static string Format(MultiMesh multimesh) => $"|{multimesh.TransformFormat}{multimesh.UseColors}{multimesh.UseCustomData}";

    private static string Rid(Resource? resource) => resource is null ? "-" : resource.GetRid().Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>
/// The render pipelines compiled so far, by why (Godot's rendering information, ADR-494): <see cref="Draw"/> ones were compiled while a frame
/// was drawn, the stutters the warm-up is there to prevent.
/// </summary>
public readonly record struct PipelineCounts(ulong Canvas, ulong Mesh, ulong Surface, ulong Draw, ulong Specialization)
{
    public static PipelineCounts Now() => new(
        Info(RenderingServer.RenderingInfo.PipelineCompilationsCanvas), Info(RenderingServer.RenderingInfo.PipelineCompilationsMesh),
        Info(RenderingServer.RenderingInfo.PipelineCompilationsSurface), Info(RenderingServer.RenderingInfo.PipelineCompilationsDraw),
        Info(RenderingServer.RenderingInfo.PipelineCompilationsSpecialization));

    public static PipelineCounts operator -(PipelineCounts a, PipelineCounts b) =>
        new(a.Canvas - b.Canvas, a.Mesh - b.Mesh, a.Surface - b.Surface, a.Draw - b.Draw, a.Specialization - b.Specialization);

    public override string ToString() => $"canvas {Canvas}, mesh {Mesh}, surface {Surface}, draw {Draw}, specialization {Specialization}";

    private static ulong Info(RenderingServer.RenderingInfo info) => RenderingServer.GetRenderingInfo(info);
}

/// <summary>
/// <c>--pipelines</c> (ADR-494): logs the render pipelines compiled in each frame that compiled any, by why, so a smoke or perf run shows
/// where play would hitch on a first run (a pipeline compiled for a surface or while drawing holds that frame up); and the totals when it
/// leaves.
/// </summary>
public partial class PipelineWatch : Node
{
    private PipelineCounts _last;
    private long _frame;

    public override void _Ready() => _last = PipelineCounts.Now();

    public override void _Process(double delta)
    {
        _frame++;
        var now = PipelineCounts.Now();
        var added = now - _last;
        if (added.Mesh + added.Surface + added.Draw > 0)
        {
            GD.Print($"pipelines: frame {_frame}: {added}");
        }

        _last = now;
    }

    public override void _ExitTree() => GD.Print($"pipelines: at the end: {PipelineCounts.Now()}");
}
