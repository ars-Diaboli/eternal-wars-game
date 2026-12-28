using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Replace the layout's tree studies once, before the town enters the tree.</summary>
internal static class TownWoodland
{
    public static void Dress(Node3D root, string townType, SceneryModels models)
    {
        var land = root.GetNodeOrNull<Node3D>(townType == TownIds.Haven ? "Town" : "Land");
        if (land is null) return;
        Verges(land, townType, models);

        // Keep the skyline groves and side framing. Thin overlapping rows and leave the
        // near approach clear, particularly the two Bestiary trees in front of the hall.
        // Up to 18 living trees (~3,000 triangles each) or 22 bare oaks (~1,840 each).
        string[] retained = townType switch
        {
            "haven" => ["Pine54", "Pine4", "Pine28", "Pine58", "Pine35", "Pine17", "Pine21", "Pine33", "Pine2",
                        "Pine14", "Pine53", "Pine31", "Pine39", "Pine40", "Pine59", "PineRight2", "PineRight6", "PineRight14"],
            "academy" => ["Cyl91", "Cyl37", "Cyl106", "Cyl52", "Cyl31", "Cyl49", "Cyl73", "Cyl139", "Cyl28",
                          "Cyl55", "Cyl43", "Cyl142", "Cyl112", "Cyl64", "Cyl97", "Cyl34", "Cyl118", "Cyl109"],
            "swamp-bestiary" => ["Cyl148", "Cyl157", "Cyl88", "Cyl103", "Cyl13", "Cyl166", "Cyl130", "Cyl187", "Cyl55",
                                 "Cyl73", "Cyl133", "Cyl112", "Cyl16", "Cyl136", "Cyl94", "Cyl37", "Cyl10", "Cyl19"],
            "sylvan" => ["Cyl140", "Cyl107", "Cyl113", "Cyl119", "Cyl71", "Cyl65", "Cyl101", "Cyl104", "Cyl77", "Cyl83"],
            _ => [],
        };
        if (retained.Length == 0 && townType != "necropolis") return;

        var source = townType switch
        {
            "necropolis" => "deadtree_charred_oak",
            "swamp-bestiary" => "tree_subalpine_fir",
            "sylvan" => "tree_eastern_hemlock",
            _ => "tree_engelmann_spruce",
        };
        if (models.BattleProp(source) is not { } trees) return;
        if (townType == "academy") trees = models.SnowCovered(trees);
        var places = new List<Transform3D>();
        if (townType == "haven")
        {
            foreach (var pine in land.GetChildren().OfType<CsgCylinder3D>())
            {
                var name = pine.Name.ToString();
                if (!pine.Cone || !name.StartsWith("Pine", StringComparison.Ordinal)) continue;
                pine.Visible = false;
                if (retained.Contains(name))
                {
                    places.Add(Fit(trees, pine.Position, pine.Height, pine.Height, pine.Radius * 2));
                }
            }
        }
        else
        {
            var parts = land.GetChildren().OfType<MeshInstance3D>().ToArray();
            if (townType == "sylvan" && models.BattleProp("tree_rowan") is { } giants)
            {
                Giants(land, parts, giants);
            }

            CollectTrees(parts, trees, retained, townType == "necropolis", places);
        }

        Plant(land, trees, places);
    }

    // Break the line of the front plots, and anchor the bottom of the stair. Each batch
    // reuses one existing shrub or outcrop, up to 18 × 1,500 triangles with no shadow pass.
    private static void Verges(Node3D land, string town, SceneryModels models)
    {
        var source = town switch
        {
            TownIds.Haven => "shrub_dog_rose",
            TownIds.Sylvan => "wild_under_fern",
            TownIds.Academy => "winter_brush",
            TownIds.Necropolis => "wild_curse_root",
            TownIds.Inferno => "wild_lava_skylight",
            TownIds.Dungeon => "wild_fungi_trumpets",
            TownIds.Stronghold => "dryland_plum",
            TownIds.SwampBestiary => "tidal_arrowhead",
            _ => null,
        };
        if (source is null || models.BattleProp(source) is not { } model) return;
        var places = new List<Transform3D>();
        ReadOnlySpan<(float X, float Z, float Size)> clusters =
        [
            (-18, 11, 1.7f), (-16.8f, 11.6f, .92f), (-13.6f, 6, 2.2f), (-13.1f, 5, 1.2f),
            (-8.1f, 9.2f, 1.6f), (-7.5f, 10.1f, .98f), (4.4f, 11.3f, 1.4f),
            (10.3f, -4.8f, 2.5f), (11.8f, -3.2f, 2), (12, -1.6f, 1.4f),
            (16, -1.5f, 1.7f), (17.5f, -2.7f, 2.3f), (16.2f, 12.6f, 1.5f),
            (23.9f, 13, 1.4f), (25, 12.2f, 2.1f), (26.4f, 12.2f, 1.2f), (32.7f, 9, 2.3f), (34, 9, 1.17f),
        ];
        var ratio = Mathf.Min(.76f, model.Bounds.Size.Y / Mathf.Max(model.Bounds.Size.X, model.Bounds.Size.Z));
        foreach (var (x, z, size) in clusters)
        {
            places.Add(Fit(model, new Vector3(x, 0, z), 0, size * ratio, size));
        }

        Plant(land, model, places);
    }

    private static void CollectTrees(MeshInstance3D[] parts, SceneryModel model, string[] retained, bool bare, List<Transform3D> places)
    {
        // Stacked cones and the three broken limbs of a snag share the trunk's X/Z.
        // Restrict recognition to the original Land geometry, away from all plots.
        var columns = parts.Where(p => p.Mesh is CylinderMesh && p.Name.ToString().StartsWith("Cyl", StringComparison.Ordinal));
        foreach (var group in columns.GroupBy(p => new Vector2(p.Position.X, p.Position.Z)))
        {
            if (group.Count() != (bare ? 4 : 3)) continue;
            if (!bare && group.Count(p => p.Mesh is CylinderMesh { TopRadius: 0 }) != 2) continue;
            foreach (var part in group) part.Visible = false;
            var trunk = group.MinBy(p => p.Position.Y)!;
            if (!bare && !retained.Contains(trunk.Name.ToString())) continue;
            var stem = (CylinderMesh)trunk.Mesh;
            var height = group.Max(p => p.Position.Y + ((CylinderMesh)p.Mesh).Height * .5f);
            places.Add(Fit(model, trunk.Position, stem.Height, height, height * (bare ? .82f : .45f)));
        }
    }

    private static void Giants(Node3D land, MeshInstance3D[] parts, SceneryModel model)
    {
        var places = new List<Transform3D>();
        for (var i = 0; i + 2 < parts.Length; i++)
        {
            var giant = parts[i];
            // Each giant has two crown lobes, one offset from the trunk.
            if (!giant.Name.ToString().StartsWith("Giant", StringComparison.Ordinal) || giant.Mesh is not CylinderMesh trunk ||
                parts[i + 1].Mesh is not SphereMesh crown || parts[i + 2].Mesh is not SphereMesh) continue;
            giant.Visible = parts[i + 1].Visible = parts[i + 2].Visible = false;
            places.Add(Fit(model, giant.Position, trunk.Height, trunk.Height, crown.Radius * 2));
        }

        Plant(land, model, places);
    }

    private static Transform3D Fit(SceneryModel model, Vector3 centre, float stemHeight, float height, float width)
    {
        var bounds = model.Bounds;
        var widthScale = width / Mathf.Max(bounds.Size.X, bounds.Size.Z);
        var scale = new Vector3(widthScale, height / bounds.Size.Y, widthScale);
        var turn = new Basis(Vector3.Up, centre.X * .47f + centre.Z * .29f);
        var basis = turn * Basis.FromScale(scale);
        var foot = centre - Vector3.Up * (stemHeight * .5f + .06f);
        return new Transform3D(basis, foot - basis * new Vector3(0, bounds.Position.Y, 0));
    }

    /// <summary>Seat the centre of the model's footprint, including meshes with an offset origin.</summary>
    internal static Transform3D Place(SceneryModel model, Vector3 foot, float width, float height, float yaw = 0)
    {
        var bounds = model.Bounds;
        var horizontal = width / Mathf.Max(bounds.Size.X, bounds.Size.Z);
        var basis = new Basis(Vector3.Up, yaw) * Basis.FromScale(new Vector3(horizontal, height / bounds.Size.Y, horizontal));
        var centre = bounds.GetCenter();
        return new Transform3D(basis, foot - basis * new Vector3(centre.X, bounds.Position.Y, centre.Z));
    }

    internal static void Plant(Node3D land, SceneryModel model, List<Transform3D> places)
    {
        if (places.Count == 0) return;
        foreach (var (mesh, local) in model.Parts)
        {
            var grove = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mesh,
                InstanceCount = places.Count,
            };
            for (var i = 0; i < places.Count; i++) grove.SetInstanceTransform(i, places[i] * local);
            var trees = new MultiMeshInstance3D
            {
                Multimesh = grove, MaterialOverride = model.Material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            if (model.WinterBatch) trees.SetInstanceShaderParameter("winter_batch", true);
            land.AddChild(trees);
        }
    }
}
