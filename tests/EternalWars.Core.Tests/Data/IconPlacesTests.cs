using System.Text.RegularExpressions;
using EternalWars.Core.Domain.Battles;

namespace EternalWars.Core.Tests.Data;

/// <summary>
/// The UI icons' table (<c>EternalWars.Godot.Shared.Art.IconPlaces</c>, ADR-421) against the icon folders: the game finds an icon only by its
/// line there, so a picture added without one never shows (66 spell icons did so, their names drawn instead). Read from the files, as the
/// table lives in a Godot project the core tests cannot reference.
/// </summary>
[Trait("Category", "Guard")]
public class IconPlacesTests
{
    private const string Icons = "src/Godot/EternalWars.Godot.Assets/textures/ui/icons";
    private const string Table = "src/Godot/EternalWars.Godot.Shared/Art/IconPlaces.cs";

    [Fact]
    public void EveryIconFile_HasItsLineInTheTable()
    {
        var table = Lines();
        var missing = Files().Where(f => !table.ContainsKey(f.Name)).Select(f => $"{f.Folder}/{f.Name}.png").ToList();

        Assert.True(missing.Count == 0, $"Icons without a line in IconPlaces: {string.Join(", ", missing)}");
    }

    [Fact]
    public void EveryLineOfTheTable_NamesAnIconInItsFolder()
    {
        var files = Files().ToLookup(f => f.Name, f => f.Folder);
        var wrong = Lines()
            .Where(line => !files[line.Key].Any(folder => Regex.IsMatch(folder, $"^{Regex.Escape(line.Value).Replace("\\{0}", "(colour|alu)")}$")))
            .Select(line => $"{line.Key} → {line.Value}")
            .ToList();

        Assert.True(wrong.Count == 0, $"IconPlaces lines without their icon: {string.Join(", ", wrong)}");
    }

    [Fact]
    public void EveryWarMachineHasBothSlotIcons()
    {
        var files = Files().ToHashSet();
        foreach (var kind in Enum.GetValues<WarMachineKind>())
        {
            var name = Regex.Replace(kind.ToString(), "(?<!^)[A-Z]", "_$0").ToLowerInvariant();
            Assert.Contains((name, "game/both/colour/machines"), files);
            Assert.Contains((name, "game/both/alu/machines"), files);
        }
    }

    private static Dictionary<string, string> Lines() =>
        Regex.Matches(File.ReadAllText(Path.Combine(Root(), Table)), "\\[\"([^\"]+)\"\\] = \"([^\"]+)\"")
            .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value, StringComparer.Ordinal);

    private static IEnumerable<(string Name, string Folder)> Files()
    {
        var root = Path.Combine(Root(), Icons);
        return Directory.GetFiles(root, "*.png", SearchOption.AllDirectories)
            .Select(f => (Path.GetFileNameWithoutExtension(f), Path.GetRelativePath(root, Path.GetDirectoryName(f)!).Replace('\\', '/')));
    }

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
