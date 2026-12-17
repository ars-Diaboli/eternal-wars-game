// Compile only in an isolated smoke-test copy of Shared/Map.
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public static class MaterialProbe
{
    public static void Run()
    {
        CheckBatch();
        var catalog = MaterialCatalog.Default;
        var loadedFull = false;
        foreach (var size in new[] { 256, 1024, 256 })
        {
            SceneryModels.Probe(size);
            if (size == 256 && !loadedFull)
            {
                foreach (var finish in catalog.Finishes.Values)
                {
                    foreach (var map in new[] { finish.Albedo, finish.Normal, finish.Orm })
                    {
                        if (map != "-" && ResourceLoader.HasCached("res://shared/models/" + MaterialFinish.MapPath(map, 1024)))
                        {
                            throw new InvalidDataException("Full texture loaded by light mode");
                        }
                    }
                }
            }

            loadedFull |= size == 1024;
            SceneryModels.CheckReflections(size);
        }
    }

    private static void CheckBatch()
    {
        static void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidDataException($"Cell batch mismatch: {detail}");
        }

        var source = new BoxMesh { Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true } };
        var array = new ArrayMesh();
        array.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, source.GetMeshArrays());
        array.SurfaceSetMaterial(0, source.Material);
        var mesh = Foliage.Swaying(array, -0.5f, 1, 0.05f);
        var changes = 0;
        var batch = new CellBatch(mesh, null, _ => changes++);
        try
        {
            var multi = batch.Node.Multimesh;
            var near = new Transform3D(Basis.FromScale(new Vector3(-1, 2, 1)), new Vector3(30, 0, 30));
            var far = new Transform3D(new Basis(Vector3.Up, 0.7f), new Vector3(38, 0, 31));
            var a = batch.Add(near, new Color(0.95f, 0.95f, 0.95f));
            var b = batch.Add(far, Colors.White);
            batch.Upload();
            Require(changes == 1 && multi.InstanceCount == 2 && multi.VisibleInstanceCount == 2, "growth or dirty coalescing");
            var box = multi.CustomAabb;
            Require(box.Position.X < 29f && box.End.X > 38.6f && box.Position.Y == -1 && box.End.Y == 1, "wind or rotated bounds");
            batch.Remove(a.Slot);
            batch.Upload();
            Require(multi.CustomAabb.Position.X > 36, "removed slot stretched bounds");
            var light = new Color(1.05f, 1.05f, 1.05f);
            var reused = batch.Add(near, light);
            batch.Upload();
            Require(reused.Slot == a.Slot && multi.CustomAabb == box, "recycled bounds");
            if (RenderingServer.GetRenderingDevice() is not null)
            {
                var buffer = RenderingServer.MultimeshGetBuffer(multi.GetRid());
                Require(buffer.Length == 32 && Mathf.IsEqualApprox(buffer[12], light.R) && buffer[15] == 1
                    && Mathf.IsEqualApprox(buffer[19], far.Origin.X) && buffer[28] == 1, "tint or stride");
            }
            batch.Remove(b.Slot);
            batch.Remove(reused.Slot);
            batch.Upload();
            Require(multi.VisibleInstanceCount == 0, "empty batch");
            batch.Add(far, Colors.White);
            batch.Upload();
            Require(multi.VisibleInstanceCount > 0 && multi.CustomAabb.Position.X > 36, "redisplay");
        }
        finally
        {
            batch.Node.Free();
        }
    }
}

internal sealed partial class SceneryModels
{
    internal static void CheckReflections(int size)
    {
        var models = new SceneryModels(size);
        var names = SceneryVariants.All.Select(v => v.Model).Where(name => TerrainArt.For(name)?.Mirror == true)
            .Concat(["scenery_rock_huge_green", "scenery_rock_huge_fire"]);
        var count = 0;
        foreach (var name in names)
        {
            CheckModel(name, models.LoadVariant(name), Transform3D.Identity);
        }

        foreach (var art in SceneryArt.Default.Models.Where(m => m.Facing == SceneryFacing.Front))
        {
            CheckModel(art.Model, models.FindArt(art), Transform3D.FlipX);
        }

        GD.Print($"Checked {count} reflected variants at {size}");

        void CheckModel(string name, SceneryModel? model, Transform3D orientation)
        {
            if (model is null) throw new InvalidDataException(name);
            foreach (var (mesh, part) in model.Parts)
            {
                var place = orientation * part;
                var reflected = models.ForInstance(mesh, place);
                if (reflected == mesh || reflected != models.ForInstance(mesh, place) ||
                    mesh != models.ForInstance(mesh, Transform3D.FlipX * place))
                {
                    throw new InvalidDataException($"Reflection cache or double reflection: {name}");
                }

                CheckWinding((ArrayMesh)mesh, (ArrayMesh)reflected);
            }
            count++;
        }
    }

    private static void CheckWinding(ArrayMesh source, ArrayMesh reflected)
    {
        if (source.GetSurfaceCount() != reflected.GetSurfaceCount() || source.GetAabb() != reflected.GetAabb())
            throw new InvalidDataException("Reflection changed surface count or bounds");

        for (var i = 0; i < source.GetSurfaceCount(); i++)
        {
            var before = source.SurfaceGetArrays(i);
            var after = reflected.SurfaceGetArrays(i);
            if (source.SurfaceGetMaterial(i) != reflected.SurfaceGetMaterial(i) ||
                !before[(int)Mesh.ArrayType.Vertex].AsVector3Array().SequenceEqual(after[(int)Mesh.ArrayType.Vertex].AsVector3Array()))
                throw new InvalidDataException("Reflection changed material or vertices");

            var expected = before[(int)Mesh.ArrayType.Index].AsInt32Array();
            for (var j = 0; j < expected.Length; j += 3)
                (expected[j], expected[j + 1]) = (expected[j + 1], expected[j]);
            if (!expected.SequenceEqual(after[(int)Mesh.ArrayType.Index].AsInt32Array()))
                throw new InvalidDataException("Incorrect triangle winding");

            var original = source.Get("_surfaces").AsGodotArray()[i].AsGodotDictionary();
            var copy = reflected.Get("_surfaces").AsGodotArray()[i].AsGodotDictionary();
            if (!original.TryGetValue("lods", out var levels)) continue;
            var lods = levels.AsGodotArray();
            var reversed = copy["lods"].AsGodotArray();
            if (lods.Count != reversed.Count) throw new InvalidDataException("Missing LOD");
            for (var j = 0; j < lods.Count; j += 2)
            {
                if (lods[j].AsDouble() != reversed[j].AsDouble() ||
                    lods[j + 1].AsByteArray().SequenceEqual(reversed[j + 1].AsByteArray()))
                    throw new InvalidDataException("LOD distance changed or indices unchanged");
            }
        }

        if (source.ShadowMesh is { } shadow)
            CheckWinding(shadow, reflected.ShadowMesh ?? throw new InvalidDataException("Missing shadow mesh"));
    }

    internal static void Probe(int size)
    {
        static void Check(bool ok)
        {
            if (!ok) throw new InvalidDataException("Material cache or binding mismatch");
        }

        foreach (var reversed in new[] { false, true })
        {
            var models = new SceneryModels(size);
            var catalog = MaterialCatalog.Default;
            foreach (var (name, binding) in catalog.Bindings)
            {
                models.PrefetchFinishes(name);
                models.PrefetchFinishes(name);
                var path = NatureFolder + binding.Mesh + ".glb";
                var raw = models.LoadSource(path, true)!;
                var mesh = raw.Parts.Single().Mesh;
                var original = mesh.SurfaceGetMaterial(0);
                var slot = binding.Slots[0];
                var alt = slot.Finish with { Id = "fixture" };
                var other = new MaterialBinding(binding.Mesh, binding.Slots.Select((s, i) =>
                    i == 0 ? s with { Finish = alt } : s).ToArray());
                models._materials.TryAdd((alt.Id, size), new StandardMaterial3D());
                var first = models.Prepare(path, raw, reversed ? other : binding, 0);
                var second = models.Prepare(path, raw, reversed ? binding : other, 0);
                var normal = models.Load(NatureFolder, binding.Mesh, 0, name)!;
                Check(ReferenceEquals(normal, reversed ? second : first));
                Check(!ReferenceEquals(first.Parts[0].Mesh, second.Parts[0].Mesh));
                Check(ReferenceEquals((reversed ? first : second).Parts[0].Mesh.SurfaceGetMaterial(0), models.MaterialFor(alt)));
                for (var i = 0; i < binding.Slots.Count; i++)
                {
                    Check(ReferenceEquals(normal.Parts[0].Mesh.SurfaceGetMaterial(i), models.MaterialFor(binding.Slots[i].Finish)));
                }
                Check(!ReferenceEquals(normal, models.Prepare(path, raw, binding, 0.1f)));
                if (name.StartsWith("tree_", StringComparison.Ordinal))
                {
                    var windy = models.Prepare(path, raw, reversed ? other : binding, 0.05f);
                    var alternate = models.Prepare(path, raw, reversed ? binding : other, 0.05f);
                    Check(!ReferenceEquals(windy, alternate));
                    Check(Foliage.WindReach(windy.Parts[0].Mesh) > 0 && Foliage.WindReach(alternate.Parts[0].Mesh) > 0);
                    Check(ReferenceEquals(windy, models.Prepare(path, raw, reversed ? other : binding, 0.05f)));
                }
                var art = SceneryArt.Default.Models.Single(m => m.Model == name);
                var preview = models.FindArt(art)!;
                Check(ReferenceEquals(preview, models.FindArt(art)));
                Check(ReferenceEquals(preview, models.Prepare(path, raw, binding, SwayOf(art))));
                Check(ReferenceEquals(original, mesh.SurfaceGetMaterial(0)));
                models.PrefetchFinishes(name);
                Check(models._requested.Count == 0);
            }

            foreach (var finish in catalog.Finishes.Values)
            {
                Check(ReferenceEquals(models.MaterialFor(finish), models.MaterialFor(finish)));
            }

            Check(models._materials.Count == catalog.Finishes.Count + 1);
            GD.Print($"Material probe passed tier={size} reversed={reversed}");
        }
    }
}
