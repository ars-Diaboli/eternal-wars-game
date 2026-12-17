using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Data;

/// <summary>
/// The models' texture sets on disk (ADR-552) against what <c>tools/model-textures.py</c> makes: every picture of the full set at most 1024 px,
/// and every model with a picture over 256 px copied byte for byte into its folder's <c>256/</c> with its pictures there at most 256 px. A model
/// added or changed without running the tool fails here. Pictures beside the models are checked (as the scenery's and the objects' are).
/// </summary>
[Trait("Category", "Guard")]
public class ModelTextureFilesTests
{
    private const string Models = "src/Godot/EternalWars.Godot.Assets/models";

    [Fact]
    public void EveryArtifactHasItsOwnMapMeshAndMatchingPaint()
    {
        var root = Path.Combine(Root(), Models);
        foreach (var artifact in ArtifactCatalog.Default.All)
        {
            var id = artifact.Id.Value;
            var path = Path.Combine(root, "objects", $"object_artifact_{id}.glb");
            var paint = Path.Combine(root, "../textures/ui/icons/game/colour/artifacts", $"icon_artifact_{id}.png");
            Assert.True(File.Exists(paint), paint);
            Assert.True(File.Exists(path), path);
            using var model = Json(path);
            if (model is null) continue; // Git LFS pointer
            var glb = model.RootElement;
            var mesh = Assert.Single(glb.GetProperty("meshes").EnumerateArray());
            var surface = Assert.Single(mesh.GetProperty("primitives").EnumerateArray());
            Assert.True(surface.GetProperty("attributes").TryGetProperty("TEXCOORD_0", out _), id);
            var material = glb.GetProperty("materials")[surface.GetProperty("material").GetInt32()];
            Assert.Equal("Artifact_" + id, material.GetProperty("name").GetString());
        }
    }

    [Fact]
    public void DeclaredVariantsHaveOneMeshAndBothFinishTiers()
    {
        var root = Path.Combine(Root(), Models);
        var catalog = MaterialCatalog.Default;
        foreach (var (variant, binding) in catalog.Bindings)
        {
            Assert.Contains(SceneryArt.Default.Models, m => m.Model == variant);
            Assert.Equal(ScreeArt.For(variant)?.Mesh ?? variant, binding.Mesh);
            var file = binding.Mesh + ".glb";
            using var model = Json(Path.Combine(root, "nature", file));
            Assert.NotNull(model);
            var glb = model.RootElement;
            Assert.False(glb.TryGetProperty("images", out _));
            Assert.False(glb.TryGetProperty("textures", out _));
            var extras = glb.GetProperty("asset").GetProperty("extras");
            Assert.Matches("^[a-f0-9]{40}$", extras.GetProperty("normalizedFrom").GetString());
            Assert.Matches("^[a-f0-9]{64}$", extras.GetProperty("convertedFrom").GetString());
            var mesh = Assert.Single(glb.GetProperty("meshes").EnumerateArray());
            var surfaces = mesh.GetProperty("primitives").EnumerateArray().ToArray();
            binding.ValidateSlots(surfaces.Select(p => glb.GetProperty("materials")[p.GetProperty("material").GetInt32()]
                .GetProperty("name").GetString()!));
            foreach (var (surface, slot) in surfaces.Zip(binding.Slots))
            {
                Assert.True(surface.GetProperty("attributes").TryGetProperty("TEXCOORD_0", out _));
                Assert.Equal(slot.Finish.VertexTint, surface.GetProperty("attributes").TryGetProperty("COLOR_0", out _));
            }

            Assert.False(File.Exists(Path.Combine(root, "nature", "256", file)));
        }

        foreach (var tier in ModelTextureSets.Sizes)
        {
            foreach (var material in catalog.Finishes.Values)
            {
                var finish = File.ReadAllText(Path.Combine(root, material.PathFor(tier)));
                Assert.Equal(material.Detailed ? 3 : 1, finish.Split("[ext_resource", StringSplitOptions.None).Length - 1);
                Assert.Equal(material.Detailed, finish.Contains("metallic_texture_channel = 2", StringComparison.Ordinal));
                Assert.Equal(material.Detailed, finish.Contains("roughness_texture_channel = 1", StringComparison.Ordinal));
                Assert.Equal(material.Cutout, finish.Contains("alpha_scissor_threshold = 0.39", StringComparison.Ordinal));
                Assert.Equal(material.DoubleSided, finish.Contains("cull_mode = 2", StringComparison.Ordinal));
                foreach (var (stem, id) in new[] { (material.Albedo, "1_color"), (material.Normal, "3_normal"), (material.Orm, "2_data") })
                {
                    if (stem == "-")
                    {
                        continue;
                    }

                    var path = MaterialFinish.MapPath(stem, tier);
                    Assert.Contains($"res://shared/models/{path}\" id=\"{id}\"", finish, StringComparison.Ordinal);
                    Assert.InRange(Longest(Path.Combine(root, path)), 1, tier);
                }
            }
        }
    }

    [Fact]
    public void EveryFullModel_HasPicturesOfAtMost1024Px()
    {
        var over = FullModels().SelectMany(m => m.Pictures.Where(p => Longest(p) > ModelTextureSets.Full).Select(p => $"{m.Path} → {p}")).ToList();

        Assert.True(over.Count == 0, $"Pictures over {ModelTextureSets.Full} px (run tools/model-textures.py): {string.Join(", ", over)}");
    }

    [Fact]
    public void EveryModelWithAPictureOver256Px_HasItsLightCopy_AndOnlySuchAModelHasOne()
    {
        var wrong = new List<string>();
        foreach (var (path, pictures) in FullModels())
        {
            var light = Path.Combine(Path.GetDirectoryName(path)!, $"{ModelTextureSets.Light}", Path.GetFileName(path));
            var wanted = pictures.Any(p => Longest(p) > ModelTextureSets.Light);
            if (wanted != File.Exists(light))
            {
                wrong.Add(wanted ? $"{Relative(path)} has no light copy" : $"{Relative(light)} copies a model whose pictures are small already");
                continue;
            }

            if (!wanted)
            {
                continue;
            }

            if (!File.ReadAllBytes(light).AsSpan().SequenceEqual(File.ReadAllBytes(path)))
            {
                wrong.Add($"{Relative(light)} is not its full file's copy");
            }

            foreach (var picture in pictures)
            {
                var small = Path.Combine(Path.GetDirectoryName(light)!, Path.GetRelativePath(Path.GetDirectoryName(path)!, picture));
                if (!File.Exists(small) || Longest(small) > ModelTextureSets.Light)
                {
                    wrong.Add($"{Relative(small)} is missing or over {ModelTextureSets.Light} px");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"The light texture set is out of date (run tools/model-textures.py): {string.Join("; ", wrong)}");
    }

    /// <summary>The full set's models (outside the light folders) that are files, not Git LFS pointers, with the pictures beside them.</summary>
    private static IEnumerable<(string Path, List<string> Pictures)> FullModels()
    {
        var root = Path.Combine(Root(), Models);
        foreach (var path in Directory.GetFiles(root, "*.glb", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            if (Path.GetFileName(Path.GetDirectoryName(path)) == $"{ModelTextureSets.Light}" || Json(path) is not { } json)
            {
                continue;
            }

            var pictures = json.RootElement.TryGetProperty("images", out var images)
                ? images.EnumerateArray().Where(i => i.TryGetProperty("uri", out _))
                    .Select(i => Path.Combine(Path.GetDirectoryName(path)!, i.GetProperty("uri").GetString()!.Replace("%20", " ", StringComparison.Ordinal)))
                    .ToList()
                : [];
            yield return (path, pictures);
        }
    }

    /// <summary>A glTF binary's JSON chunk, or null for a Git LFS pointer not fetched.</summary>
    private static JsonDocument? Json(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 20 || Encoding.ASCII.GetString(bytes, 0, 4) != "glTF")
        {
            return null;
        }

        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(12));
        return JsonDocument.Parse(bytes.AsMemory(20, length));
    }

    /// <summary>A PNG's longer side in pixels (0 for another format or a pointer: not checked).</summary>
    private static int Longest(string picture)
    {
        var head = new byte[24];
        using (var file = File.OpenRead(picture))
        {
            if (file.Read(head) < 24 || head[1] != 'P' || head[2] != 'N' || head[3] != 'G')
            {
                return 0;
            }
        }

        return Math.Max(BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(20)));
    }

    private static string Relative(string path) => Path.GetRelativePath(Root(), path).Replace('\\', '/');

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EternalWars.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("EternalWars.sln not found above the test output.");
    }
}
