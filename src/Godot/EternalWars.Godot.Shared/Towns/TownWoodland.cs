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
        if (root.HasMeta("verges"))
        {
            Verges(land, townType, models, root.GetMeta("verges").AsVector3Array());
        }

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
                    var height = pine.Height * pine.Scale.Y;
                    places.Add(Fit(trees, pine.Position, height, height, pine.Radius * 2 * pine.Scale.X));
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
    // reuses one existing shrub or outcrop, with no shadow pass.
    private static void Verges(Node3D land, string town, SceneryModels models, Vector3[] beds)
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
        var ratio = Mathf.Min(.76f, model.Bounds.Size.Y / Mathf.Max(model.Bounds.Size.X, model.Bounds.Size.Z));
        // The middle component holds the spread of a bed at ground level.
        foreach (var bed in beds)
        {
            places.Add(Fit(model, new Vector3(bed.X, 0, bed.Z), 0, bed.Y * ratio, bed.Y));
        }

        // Continue the beds below the front plots, leaving a gap where each road enters.
        ReadOnlySpan<Vector2> corners = town switch
        {
            TownIds.Haven => [new(-23, 42), new(16, 44), new(32, 40)],
            TownIds.Academy => [new(-25, 41), new(-13, 46), new(42, 40)],
            TownIds.Sylvan => [new(-21, 41), new(18, 45), new(36, 39)],
            TownIds.Necropolis => [new(-40, 42), new(-21, 46), new(34, 41)],
            TownIds.Inferno => [new(-29, 42), new(-16, 45), new(40, 44)],
            TownIds.Dungeon => [new(-36, 40), new(18, 43), new(33, 46)],
            TownIds.Stronghold => [new(-20, 44), new(13, 46), new(29, 41)],
            TownIds.SwampBestiary => [new(-17, 43), new(8, 39), new(36, 42)],
            _ => [],
        };
        foreach (var corner in corners)
        {
            var centre = new Vector3(corner.X, 0, corner.Y);
            places.Add(Fit(model, centre, 0, 3.8f * ratio, 5));
            places.Add(Fit(model, centre + new Vector3(3, 0, -1), 0, 2.4f * ratio, 3.2f));
            places.Add(Fit(model, centre + new Vector3(-2, 0, 1.8f), 0, 1.6f * ratio, 2.5f));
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
            var stemHeight = stem.Height * trunk.Scale.Y;
            var top = group.Max(p => p.Position.Y + ((CylinderMesh)p.Mesh).Height * p.Scale.Y * .5f);
            var height = top - trunk.Position.Y + stemHeight * .5f;
            places.Add(Fit(model, trunk.Position, stemHeight, height, height * (bare ? .82f : .45f)));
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
            var height = trunk.Height * giant.Scale.Y;
            places.Add(Fit(model, giant.Position, height, height, crown.Radius * 2 * parts[i + 1].Scale.X));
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

    /// <summary>Fit a clump in metres at its world-space foot, even for models with offset origins.</summary>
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
