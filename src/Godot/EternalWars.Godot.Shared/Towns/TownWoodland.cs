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

    // Break up the open slopes between terraces. Each anchor gives the foot of the
    // largest tree or outcrop (X,Z), its height in metres and the number in the stand.
    internal static void Groves(Node3D layout, string town, SceneryModels models, TownLanes lanes)
    {
        var (source, aspect) = town switch
        {
            TownIds.Haven or TownIds.Academy => ("tree_engelmann_spruce", .44f),
            TownIds.Sylvan => ("tree_eastern_hemlock", .58f),
            TownIds.SwampBestiary => ("tree_subalpine_fir", .61f),
            TownIds.Necropolis => ("deadtree_charred_oak", .68f),
            TownIds.Stronghold => ("dryland_plum", 1.18f),
            TownIds.Inferno => ("obstacle_basalt_fangs", 1.31f),
            TownIds.Dungeon => ("wild_fungi_trumpets", .94f),
            _ => (null, 0f),
        };
        if (source is null || models.BattleProp(source) is not { } model) return;
        if (town == TownIds.Academy) model = models.SnowCovered(model);
        ReadOnlySpan<(int X, int Z, int Height, int Count)> stands = town switch
        {
            TownIds.Haven => [(-164,-280,29,6), (176,-273,34,7), (-57,-243,21,5), (109,-175,14,4),
                (-76,-112,13,3), (82,-89,11,3), (43,-80,7,3), (-26,-57,6,2)],
            TownIds.Sylvan => [(-87,-198,28,5), (138,-240,34,7), (7,-257,23,5), (61,-134,14,4),
                (-64,-66,12,4), (86,-97,16,6), (-26,-125,9,3)],
            TownIds.Academy => [(-161,-305,24,5), (161,-256,22,4), (-69,-209,15,3), (87,-98,11,3)],
            TownIds.Necropolis => [(-145,-284,23,4), (164,-302,19,3), (65,-154,12,3), (-89,-116,13,3),
                (94,-80,10,3), (24,-92,8,2), (-41,-72,9,2)],
            TownIds.Stronghold => [(-163,-295,12,5), (162,-281,10,5), (-40,-164,8,4), (64,-239,9,6),
                (-85,-98,6,4), (64,-76,5,4), (-27,-66,4,3), (38,-88,5,4)],
            TownIds.Inferno => [(163,-261,22,2), (-56,-154,9,2), (89,-110,10,2), (39,-91,5,1)],
            TownIds.Dungeon => [(-152,-258,14,5), (150,-224,17,5), (-76,-193,13,5), (82,-198,9,3),
                (49,-113,8,3), (-53,-78,5,4), (69,-50,5,4), (-9,-42,3,3)],
            _ => [(-154,-318,29,6), (178,-315,27,6), (3,-232,21,6), (-86,-181,18,5),
                (124,-152,15,5), (-74,-104,14,5), (46,-96,11,3), (-21,-71,9,4)],
        };
        var places = new List<Transform3D>();
        var shadows = new Shadows(42);
        foreach (var (x, z, height, count) in stands)
        {
            for (int i = 0; i < count; i++)
            {
                var angle = x * .37f + i * 2.4f;
                var p = new Vector2(x, z) + Vector2.FromAngle(angle) * (.5f * height * aspect * Mathf.Sqrt(i));
                float h = height * (i == 0 ? 1 : .65f + .2f * Mathf.Sin(angle * 2));
                float r = .5f * aspect * h;
                if (!lanes.Clear(p, r)) continue;
                var foot = new Vector3(p.X, lanes.Height(p.X, p.Y) - .18f, p.Y);
                places.Add(Place(model, foot, 2 * r, h, angle));
                lanes.Shade(p, 2.6f * r);
                // A skeletal oak casts mostly trunk shadow. Avoid solid crowns over bare branches.
                if (town == TownIds.Necropolis) r *= .28f;
                shadows.Crown(foot, foot + Vector3.Up * h, r, town is not (TownIds.Haven or TownIds.Academy));
            }
        }
        Plant(layout, model, places);
        shadows.Attach(layout, "GroveShadows");
    }

    // At 1440p a tree spans 20–180 px and a nearby outcrop 8–60 px. Use twenty
    // triangles per closed shadow volume. A town has either 540 firs or 580 stacks,
    // plus up to 42 grove trees and 300 large stones (18,440 triangles maximum).
    internal sealed class Shadows(int capacity)
    {
        private const int Sides = 5;
        private readonly List<Vector3> _points = new(capacity * 12);
        private readonly List<int> _indices = new(capacity * 60);

        public void Crown(Vector3 root, Vector3 tip, float radius, bool broad)
        {
            Volume(root, root.Lerp(tip, .96f), radius * .77f, 1, broad ? .32f : .19f,
                broad ? .71f : .54f, broad ? .94f : .54f);
        }

        public void Rock(Vector3 basePoint, Vector3 tip, float radius, float aspect, float taper)
        {
            Volume(basePoint, basePoint.Lerp(tip, .94f), radius * .89f, aspect, 0, .73f, 1 - taper);
        }

        private void Volume(Vector3 foot, Vector3 tip, float radius, float aspect, float lower, float upper, float taper)
        {
            if (_points.Count >= capacity * 12) return;
            int bottom = _points.Count;
            _points.Add(foot - Vector3.Up * (.15f * radius));
            _points.Add(tip);
            float phase = .21f * foot.X + .39f * foot.Z;
            for (int i = 0; i < Sides; i++)
            {
                var v = Vector2.FromAngle(phase + i * Mathf.Tau / Sides);
                var ray = new Vector3(v.X, 0, v.Y * aspect) * radius;
                _points.Add(foot.Lerp(tip, lower) + ray);
                _points.Add(foot.Lerp(tip, upper) + ray * taper);
                int a = bottom + 2 + i * 2, b = bottom + 2 + (i + 1) % Sides * 2;
                Face(bottom, b, a);
                Face(a, b, a + 1);
                Face(a + 1, b, b + 1);
                Face(a + 1, b + 1, bottom + 1);
            }
        }

        private void Face(int a, int b, int c)
        {
            _indices.Add(a);
            _indices.Add(b);
            _indices.Add(c);
        }

        public void Attach(Node3D layout, string name)
        {
            if (_points.Count == 0) return;
            using var mesh = new ArrayMesh();
            using var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _indices.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            layout.AddChild(new MeshInstance3D
            {
                Name = name, Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
            });
        }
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
            // The nearest pair would cross the centre of the market on a full turn.
            // Root them farther up the banks to frame the village through the orbit.
            var centre = giant.Position;
            if (centre.Z > 0) centre = new Vector3(Mathf.Sign(centre.X) * 142, centre.Y, -136);
            places.Add(Fit(model, centre, height, height, crown.Radius * 2 * parts[i + 1].Scale.X));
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

    internal static void Plant(Node3D land, SceneryModel model, List<Transform3D> places, string? name = null)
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
            // One anchor per stand, even if the prop has several mesh surfaces.
            if (name is not null)
            {
                trees.Name = name;
                name = null;
            }
            land.AddChild(trees);
        }
    }
}
