using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Batched light, sparkles, dust and smoke on the adventure map (ADR-529).
/// Each effect uses a shared quad mesh. Its shader derives the motion from time
/// and position, and the level's fog pass draws over the result.
/// </summary>
internal static class LastingEffects
{
    /// <summary>Sparkles over one pickup at a time.</summary>
    public const int Sparkles = 4;

    /// <summary>Puffs in one chimney's column at a time.</summary>
    public const int Puffs = 10;

    /// <summary>Draw before the map's default-priority effects and the fog.</summary>
    private const int UnderFogPriority = -1;

    /// <summary>The last quad carries the depth-tested light volume and terrain spill in the same draw call.</summary>
    public static Mesh SparkleMesh() => Quads(Sparkles + 1, "res://shared/shaders/map_sparkles.gdshader");

    /// <summary>One soft backlight per ordinary pickup, without the artifact sparkles.</summary>
    public static Mesh CollectableMesh(Texture2D? mask) => Quads(1, "res://shared/shaders/collectable_light.gdshader", mask);

    /// <summary>A depth-tested light volume and six optional flecks in one batch per region (ADR-639).</summary>
    public static Mesh SiteLightMesh(Texture2D? mask) => Quads(7, "res://shared/shaders/site_light.gdshader", mask);

    /// <summary>Loose materials use the same drifting puffs and fog mask as the corresponding sites.</summary>
    public static Mesh PileAir(Texture2D? mask, bool sulfur)
    {
        var mesh = Quads(5, "res://shared/shaders/mine_air.gdshader", mask);
        ((ShaderMaterial)mesh.SurfaceGetMaterial(0)).SetShaderParameter(sulfur ? "sulfur_pile" : "lumber_pile", true);
        return mesh;
    }

    /// <summary>A chimney's smoke: <see cref="Puffs"/> quads, made once.</summary>
    public static Mesh SmokeMesh(Texture2D? mask = null) => Quads(Puffs, "res://shared/shaders/map_smoke.gdshader", mask);

    private static bool Airborne(Material? material) => material?.ResourceName is "MineAir" or "MineHeat" or "Rainbow";

    /// <summary>Draw airborne effects underneath the fog and suppress their sources when out of sight.</summary>
    public static Material? WithFogMask(Mesh source, Texture2D? mask)
    {
        if (source.GetSurfaceCount() != 1 || source.SurfaceGetMaterial(0) is not ShaderMaterial material || !Airborne(material))
        {
            return null;
        }

        var effect = (ShaderMaterial)material.Duplicate();
        effect.RenderPriority = material.ResourceName == "MineHeat" ? UnderFogPriority - 1 : UnderFogPriority;
        if (mask is not null)
        {
            effect.SetShaderParameter("fog_mask", mask);
        }

        return effect;
    }

    // Isolate only the airborne surfaces at import. All levels then reference the
    // same geometry, with their own fog sampler supplied by the batch override.
    public static IEnumerable<Mesh> SiteParts(Mesh mesh)
    {
        if (mesh is not ArrayMesh source || mesh.GetSurfaceCount() <= 1 ||
            !Enumerable.Range(0, mesh.GetSurfaceCount()).Any(i => Airborne(mesh.SurfaceGetMaterial(i))))
        {
            yield return mesh;
            yield break;
        }

        var surfaces = mesh.Get("_surfaces").AsGodotArray();
        var solid = new global::Godot.Collections.Array();
        using var shadows = source.ShadowMesh?.Get("_surfaces").AsGodotArray();
        using var depth = new global::Godot.Collections.Array();
        for (var i = 0; i < surfaces.Count; i++)
        {
            if (Airborne(mesh.SurfaceGetMaterial(i)))
            {
                var effect = new ArrayMesh();
                effect.Set("_surfaces", new global::Godot.Collections.Array { surfaces[i] });
                yield return effect;
            }
            else
            {
                solid.Add(surfaces[i]);
                if (shadows is not null) depth.Add(shadows[i]);
            }
        }

        if (solid.Count > 0)
        {
            // Fog-masked effects retain broad bounds. The remaining surfaces share
            // the building's projected size and matching shadow index buffers.
            var body = new ArrayMesh { ResourceName = mesh.ResourceName };
            body.Set("_surfaces", solid);
            if (depth.Count > 0)
            {
                var shadow = new ArrayMesh();
                shadow.Set("_surfaces", depth);
                body.ShadowMesh = shadow;
            }
            SceneryLod.CopyBias(mesh, body);
            yield return body;
        }
    }

    /// <summary>One of each, for the shader warm-up (ADR-494): their pipelines exist only once a batch draws them.</summary>
    public static IEnumerable<Node3D> Samples() =>
        [PieceMeshes.Sample(SparkleMesh()), PieceMeshes.Sample(SmokeMesh()), PieceMeshes.Sample(CollectableMesh(null)),
         PieceMeshes.Sample(SiteLightMesh(null)), PieceMeshes.Sample(PileAir(null, sulfur: true))];

    /// <summary>
    /// <paramref name="count"/> quads, every corner at the instance's origin (the shader places them): a corner's UV is where it lies on its quad,
    /// its UV2 the quad index and fractional phase. Its bounds are left to the batch's (<see cref="CellBatch"/>).
    /// </summary>
    private static ArrayMesh Quads(int count, string shader, Texture2D? mask = null)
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
                numbers[(i * 4) + c] = new Vector2(i, (float)i / count);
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
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(shader), RenderPriority = UnderFogPriority };
        if (mask is not null)
        {
            material.SetShaderParameter("fog_mask", mask);
        }

        mesh.SurfaceSetMaterial(0, material);
        return mesh;
    }
}
