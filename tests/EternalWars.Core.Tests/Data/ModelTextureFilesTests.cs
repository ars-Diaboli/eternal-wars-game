using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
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
