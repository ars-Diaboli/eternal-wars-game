using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The adventure map's lasting effects (ADR-487) as batch instances (ADR-529): the golden sparkles rising over a thing to pick up and the smoke
/// from a town's chimney. Each is one instance of a mesh of a few quads, which its shader (<c>shaders/map_sparkles.gdshader</c>,
/// <c>shaders/map_smoke.gdshader</c>) moves, sizes and fades over the effect's life from the time and the instance's place, as the particle
/// systems they stand for did; so they need no node, no simulation and no warm-up of their own, and a square's pickups sparkle in one draw.
/// Both are drawn before the fog of war (<see cref="UnderFogPriority"/>), so a remembered pickup or town out of sight does not sparkle or smoke
/// through it.
/// </summary>
internal static class LastingEffects
{
    /// <summary>Sparkles over one pickup at a time.</summary>
    public const int Sparkles = 4;

    /// <summary>Puffs in one chimney's column at a time.</summary>
    public const int Puffs = 10;

    /// <summary>Before the fog (<see cref="FogView"/>, at the default 0), as the other effects on the map (<c>Vfx</c>).</summary>
    private const int UnderFogPriority = -1;

    /// <summary>The last quad carries the depth-tested light volume and terrain spill in the same draw call.</summary>
    public static Mesh SparkleMesh() => Quads(Sparkles + 1, "res://shared/shaders/map_sparkles.gdshader");

    /// <summary>A chimney's smoke: <see cref="Puffs"/> quads, made once.</summary>
    public static Mesh SmokeMesh(Texture2D? mask = null)
    {
        var mesh = Quads(Puffs, "res://shared/shaders/map_smoke.gdshader");
        if (mask is not null)
        {
            ((ShaderMaterial)mesh.SurfaceGetMaterial(0)).SetShaderParameter("fog_mask", mask);
        }

        return mesh;
    }

    /// <summary>Draw airborne effects underneath the fog and suppress their sources when out of sight.</summary>
    public static Mesh WithFogMask(Mesh source, Texture2D? mask)
    {
        Mesh? copy = null;
        for (var i = 0; i < source.GetSurfaceCount(); i++)
        {
            if (source.SurfaceGetMaterial(i) is not ShaderMaterial { ResourceName: "MineAir" or "MineHeat" } material)
            {
                continue;
            }

            copy ??= (Mesh)source.Duplicate();
            var effect = (ShaderMaterial)material.Duplicate();
            effect.RenderPriority = material.ResourceName == "MineHeat" ? UnderFogPriority - 1 : UnderFogPriority;
            if (mask is not null)
            {
                effect.SetShaderParameter("fog_mask", mask);
            }

            copy.SurfaceSetMaterial(i, effect);
        }

        return copy ?? source;
    }

    /// <summary>One of each, for the shader warm-up (ADR-494): their pipelines exist only once a batch draws them.</summary>
    public static IEnumerable<Node3D> Samples() => [PieceMeshes.Sample(SparkleMesh()), PieceMeshes.Sample(SmokeMesh())];

    /// <summary>
    /// <paramref name="count"/> quads, every corner at the instance's origin (the shader places them): a corner's UV is where it lies on its quad,
    /// its UV2's x the quad's number. Its bounds are left to the batch's (<see cref="CellBatch"/>).
    /// </summary>
    private static ArrayMesh Quads(int count, string shader)
    {
        var vertices = new Vector3[count * 4];
        var uvs = new Vector2[count * 4];
        var numbers = new Vector2[count * 4];
        var indices = new int[count * 6];
        Vector2[] corners = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
        for (var i = 0; i < count; i++)
        {
            for (var c = 0; c < 4; c++)
            {
                uvs[(i * 4) + c] = corners[c];
                numbers[(i * 4) + c] = new Vector2(i, 0);
            }

            int[] quad = [0, 1, 2, 0, 2, 3];
            for (var k = 0; k < 6; k++)
            {
                indices[(i * 6) + k] = (i * 4) + quad[k];
            }
        }

        var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.TexUV2] = numbers;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, new ShaderMaterial { Shader = GD.Load<Shader>(shader), RenderPriority = UnderFogPriority });
        return mesh;
    }
}
