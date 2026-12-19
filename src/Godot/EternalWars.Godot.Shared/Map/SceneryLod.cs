using System.Security.Cryptography;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Reviewed index buffers for the adventure map. Godot selects a level per surface and region (ADR-651).</summary>
internal static class SceneryLod
{
    private const string Group = "map_scenery_lod";
    private const string Bias = "scenery_lod_bias";

    // Resolve once per cached model, before mirroring. Only the explicit experiment uses smaller groups.
    public static int RegionTiles(Mesh source)
    {
        if (LaunchArguments.GeometryTiles is { } tiles)
        {
            var name = source.ResourceName;
            foreach (var mesh in LaunchArguments.GeometryMeshes)
            {
                if (name.StartsWith(mesh, StringComparison.Ordinal) && (name.Length == mesh.Length || name[mesh.Length] == '_'))
                {
                    return tiles;
                }
            }
        }

        return MapObjectsView.RegionTiles;
    }

    // Effective model-space side at travel, corrected for Godot measuring to the closest
    // point of the fitted bounds. The two authored edge lengths are 1 and 3.5.
    private static float Side(string file) => file switch
    {
        "obstacle_pine_gate.glb" => 5.85f,
        "obstacle_spruce_bowl.glb" => 7.10f,
        "obstacle_stormfall.glb" => 5.85f,
        "obstacle_tumble_snare.glb" => 3.00f,
        "obstacle_rust_window.glb" => 8.80f,
        "scenery_landmark_sootthorn_brake.glb" => 1.80f,
        "scenery_landmark_heather_court.glb" => 1.80f,
        "scenery_rock_large_rock.glb" => 1.75f,
        _ => 0f,
    };

    public static string? LevelsFor(string path)
    {
        if (LaunchArguments.ImportedSceneryLods)
        {
            return null;
        }

        var file = path.GetFile();
        return Side(file) > 0 ? $"res://shared/models/lods/{file.GetBaseName()}.res" : null;
    }

    // Work on a private copy once per loaded model. Reimports can reorder the vertices
    // without changing their count, so reject both sets if either fingerprint changed.
    public static Mesh Prepare(string path, Mesh mesh, Resource levels)
    {
        if (mesh is ArrayMesh { ShadowMesh: { } shadow } source
            && WithLevels(source, levels, "main") is { } copy && WithLevels(shadow, levels, "shadow") is { } depth)
        {
            copy.ShadowMesh = depth;
            copy.SetMeta(Bias, Side(path.GetFile()) / 150f);
            return copy;
        }

        GD.PushWarning($"Stale scenery LOD for {path}. Keeping the imported mesh.");
        return mesh;
    }

    private static ArrayMesh? WithLevels(ArrayMesh source, Resource levels, string role)
    {
        var surfaces = source.Get("_surfaces").AsGodotArray();
        var cuts = levels.GetMeta(role + "_levels").AsGodotArray();
        if (cuts.Count != surfaces.Count)
        {
            return null;
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (var i = 0; i < surfaces.Count; i++)
        {
            var surface = surfaces[i].AsGodotDictionary();
            foreach (var key in new[] { "vertex_data", "attribute_data", "index_data" })
            {
                if (surface.TryGetValue(key, out var stream))
                {
                    hash.AppendData(stream.AsByteArray());
                }
            }

            // Empty cuts deliberately retain every triangle on thin branches and cutouts.
            if (cuts[i].AsGodotArray().Count == 0)
            {
                surface.Remove("lods");
            }
            else
            {
                surface["lods"] = cuts[i];
            }
        }

        if (!hash.GetHashAndReset().AsSpan().SequenceEqual(levels.GetMeta(role + "_signature").AsByteArray()))
        {
            return null;
        }

        var copy = new ArrayMesh { ResourceName = source.ResourceName };
        copy.Set("_surfaces", surfaces);
        return copy;
    }

    public static float BiasOf(Mesh mesh) => mesh.GetMeta(Bias, 0f).AsSingle();

    public static void CopyBias(Mesh source, Mesh target)
    {
        if (source.HasMeta(Bias))
        {
            target.SetMeta(Bias, source.GetMeta(Bias));
        }
    }

    // Godot handles FOV, window size and zoom. Per-instance scaling lives inside the
    // MultiMesh buffer, and the viewport's internal resolution can change independently.
    public static void Fit(MultiMeshInstance3D node, float bias)
    {
        if (!node.IsInGroup(Group))
        {
            node.AddToGroup(Group);
        }

        node.SetMeta(Bias, bias);
        node.LodBias = bias * node.GetViewport().Scaling3DScale;
    }

    public static void Refresh(Viewport viewport)
    {
        foreach (var member in viewport.GetTree().GetNodesInGroup(Group))
        {
            if (member is MultiMeshInstance3D node && node.GetViewport() == viewport)
            {
                node.LodBias = node.GetMeta(Bias).AsSingle() * viewport.Scaling3DScale;
            }
        }
    }
}
