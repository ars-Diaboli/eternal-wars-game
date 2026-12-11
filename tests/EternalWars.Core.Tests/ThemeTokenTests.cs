using System.Text.RegularExpressions;

namespace EternalWars.Core.Tests;

/// <summary>
/// A ratchet on the UI's theme tokens (ADR-459), from the source files like <see cref="ArchitectureTests"/>: font sizes come from
/// <c>UiFonts</c>, dimmed modulates from <c>UiTheme</c>, least sizes through <c>UiSizes</c>. A new literal in a panel fails here; name it in
/// the theme (or, for a size used once, pass the number through <c>UiSizes.Width</c>, <c>Height</c>, <c>Size</c> or <c>Square</c>).
/// </summary>
[Trait("Category", "Guard")]
public class ThemeTokenTests
{
    /// <summary>The files that hold the tokens.</summary>
    private static readonly string[] ThemeFiles = ["UiFonts.cs", "UiTheme.cs", "UiThemeControls.cs", "UiSizes.cs", "UiSpacing.cs"];

    /// <summary>Build output and Godot's own generated sources.</summary>
    private static readonly Regex Generated = new(@"/(obj|bin|\.godot)/");

    [Fact]
    public void NoPanel_SetsALiteralFontSize()
    {
        var found = Find(["Godot", "Apps"], new Regex(@"""font_size"",\s*\d|fontSize:\s*\d"), ThemeFiles);

        Assert.True(found.Count == 0, "Literal font sizes (use a UiFonts size):\n" + string.Join('\n', found));
    }

    /// <summary>A white with an alpha fades what it modulates; the style sample keeps its own palette (ADR-310).</summary>
    [Fact]
    public void NoPanel_DimsWithALiteralColour()
    {
        var white = @"1(\.0*)?f?\s*,\s*";
        var found = Find(["Godot/EternalWars.Godot.UI", "Apps"], new Regex($@"new Color\(\s*{white}{white}{white}0?\.\d+f?\s*\)|Modulate\s*=.*new\(\s*{white}{white}{white}0?\.\d+"),
            [.. ThemeFiles, "UiStyleSample.cs"]);

        Assert.True(found.Count == 0, "Literal dimmed modulates (use a UiTheme.Dimmed… colour):\n" + string.Join('\n', found));
    }

    /// <summary><c>FormBuilder</c> is in Godot.Shared, which does not see the UI's <c>UiSizes</c>.</summary>
    [Fact]
    public void NoPanel_SetsALiteralMinimumSize()
    {
        var number = @"\d+(\.\d+)?f?";
        var found = Find(["Godot", "Apps"], new Regex($@"CustomMinimumSize\s*=\s*new(\s*Vector2)?\(\s*{number}\s*,\s*{number}\s*\)"), [.. ThemeFiles, "FormBuilder.cs"]);

        Assert.True(found.Count == 0, "Literal least sizes (use UiSizes):\n" + string.Join('\n', found));
    }

    private static List<string> Find(string[] folders, Regex pattern, string[] except)
    {
        var src = Path.Combine(Root(), "src");
        return
        [
            .. folders
                .SelectMany(folder => Directory.GetFiles(Path.Combine(src, folder), "*.cs", SearchOption.AllDirectories))
                .Where(path => !except.Contains(Path.GetFileName(path)) && !Generated.IsMatch(path.Replace('\\', '/')))
                .SelectMany(path => File.ReadLines(path).Select((line, i) => (path, line, i)))
                .Where(l => pattern.IsMatch(l.line))
                .Select(l => $"{Path.GetRelativePath(src, l.path)}:{l.i + 1}: {l.line.Trim()}"),
        ];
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
