using System.Security.Cryptography;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Reviewed index buffers for the adventure map. Godot selects a level per surface and region (ADR-651).</summary>
internal static class SceneryLod
{
    private const string Bias = "scenery_lod_bias";
    internal const string ShadowWood = "imported_wood_lods";
    private static readonly string[] MeshStreams = ["vertex_data", "attribute_data", "index_data"];
    private static readonly string[] GuardStreams = [.. MeshStreams, "skin_data"];
    // Rider colours depend on the owner. The geometry and index order identify the two shapes.
    private static readonly string[] RiderStreams = ["vertex_data", "index_data"];

    // Resolve once per cached model, before mirroring. Debug comparisons can override the default.
    public static int RegionTiles(Mesh source)
    {
        var name = source.ResourceName;
        if (LaunchArguments.GeometryTiles is { } tiles)
        {
            foreach (var mesh in LaunchArguments.GeometryMeshes)
            {
                if (name.StartsWith(mesh, StringComparison.Ordinal) && (name.Length == mesh.Length || name[mesh.Length] == '_'))
                {
                    return tiles;
                }
            }
        }

        // Keep distant ruins and craters from sharing the nearest copy's LOD (ADR-850).
        if (name.StartsWith("scenery_ruins_", StringComparison.Ordinal) ||
            name.StartsWith("scenery_crater_", StringComparison.Ordinal)) return 8;

        // Large wetland stands otherwise keep distant copies in the nearest plant's LOD (ADR-846).
        return name switch
        {
            "obstacle_curtain_willow_mesh" or "obstacle_bald_cypress_mesh" or
            "obstacle_willow_stool_mesh" or "obstacle_red_mangrove_mesh" => 8,
            _ => MapObjectsView.RegionTiles,
        };
    }

    // Effective model-space side at travel, corrected for Godot measuring to the closest
    // point of the fitted bounds. The two authored edge lengths are 1 and 3.5.
    private static float PilotSide(string file) => file switch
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
        if (!(path.StartsWith(SceneryModels.NatureFolder, StringComparison.Ordinal) ||
              path.StartsWith(SceneryModels.GuardFolder, StringComparison.Ordinal) ||
              path.StartsWith(SceneryModels.Folder, StringComparison.Ordinal) ||
              path.StartsWith(SceneryModels.ObjectFolder, StringComparison.Ordinal)))
        {
            return null;
        }

        return ResourceFor(path.GetFile());
    }

    internal static string? ResourceFor(string file)
    {
        if (LaunchArguments.ImportedSceneryLods || (LaunchArguments.PilotSceneryLods && PilotSide(file) == 0f))
        {
            return null;
        }

        var levels = $"res://shared/models/lods/{file.GetBaseName()}.res";
        return ResourceLoader.Exists(levels) ? levels : null;
    }

    internal static string? ActorLevels(string key)
    {
        if (LaunchArguments.ImportedSceneryLods || LaunchArguments.PilotSceneryLods) return null;
        var path = $"res://shared/models/actor_lods/{key}.res";
        return ResourceLoader.Exists(path) ? path : null;
    }

    // Actors use the same vertices and skin for colour and depth. Never replace
    // the imported mesh used by the battle scene or its automatic LODs (ADR-842).
    internal static ArrayMesh PrepareActor(ArrayMesh source, Resource levels, bool skinned)
    {
        var side = levels.GetMeta("side", 0f).AsSingle();
        if (side > 0f && float.IsFinite(side) &&
            WithLevels(source, levels, "main", skinned ? GuardStreams : RiderStreams) is { } copy)
        {
            copy.SetMeta(Bias, side / 150f);
            return copy;
        }

        GD.PushWarning($"Stale actor LOD for {levels.ResourcePath}. Keeping the original mesh.");
        return source;
    }

    // Work on a private copy once per loaded model. Reimports can reorder the vertices
    // without changing their count, so reject both sets if either fingerprint changed.
    public static Mesh Prepare(string path, Mesh mesh, Resource levels)
    {
        var side = levels.GetMeta("side", PilotSide(path.GetFile())).AsSingle();
        if (side > 0f && float.IsFinite(side) && mesh is ArrayMesh { ShadowMesh: { } shadow } source
            && WithLevels(source, levels, "main", MeshStreams) is { } copy && WithLevels(shadow, levels, "shadow", MeshStreams) is { } depth)
        {
            copy.ShadowMesh = depth;
            copy.SetMeta(Bias, side / 150f);
            // The separate tree depth pass has its own validated cuts and thresholds.
            if (source.ResourceName.StartsWith("tree_", StringComparison.Ordinal) && source.GetSurfaceCount() == 2)
            {
                using var surfaces = source.Get("_surfaces").AsGodotArray();
                using var wood = surfaces[0].AsGodotDictionary();
                if (wood.TryGetValue("lods", out var lods)) copy.SetMeta(ShadowWood, lods);
            }
            return copy;
        }

        GD.PushWarning($"Stale scenery LOD for {path}. Keeping the imported mesh.");
        return mesh;
    }

    private static ArrayMesh? WithLevels(ArrayMesh source, Resource levels, string role, string[] streams)
    {
        using var surfaces = source.Get("_surfaces").AsGodotArray();
        using var cuts = levels.GetMeta(role + "_levels").AsGodotArray();
        if (cuts.Count != surfaces.Count)
        {
            return null;
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (var i = 0; i < surfaces.Count; i++)
        {
            using var surface = surfaces[i].AsGodotDictionary();
            foreach (var key in streams)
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
}
