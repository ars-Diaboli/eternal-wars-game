using System.Text.RegularExpressions;

namespace EternalWars.Core.Tests;

/// <summary>
/// The size ratchet (ADR-521): no source file under <c>src/</c> above <see cref="FileLimit"/> lines and no partial class above
/// <see cref="FamilyLimit"/> lines over its files, but the ones listed here, each with the size it may not pass. The complexity ratchet
/// (CA1502, ADR-469) limits a method; this limits a class. A listed file or class that is split leaves its list, one that shrinks has
/// its allowance lowered (the test says so both times), and nothing joins a list without an ADR. The exceptions to the complexity
/// ratchet and to the banned APIs are counted here too, and only get fewer.
/// </summary>
[Trait("Category", "Guard")]
public class SizeRatchetTests
{
    private const int FileLimit = 800;
    private const int FamilyLimit = 1500;

    /// <summary>The files above <see cref="FileLimit"/> on 2026-12-11, with the lines each may have at most.</summary>
    private static readonly Dictionary<string, int> LargeFiles = new(StringComparer.Ordinal)
    {
        ["Godot/EternalWars.Godot.Shared/Map/PlaceholderLooks.cs"] = 1610,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TownScreenPanel.cs"] = 1380,
        ["Core/EternalWars.Core.Domain/Battles/BattleGrid.cs"] = 1080,
        ["Core/EternalWars.Core.Generation/TreasurePlacer.cs"] = 1050,
        ["Core/EternalWars.Core.Network/StateCodec.cs"] = 1010,
        ["Core/EternalWars.Core.Domain/Battles/BattleAi.cs"] = 970,
        ["Core/EternalWars.Core.Generation/ZoneLayouter.cs"] = 950,
        ["Godot/EternalWars.Godot.UI/Battle/BattleHud.cs"] = 850,
        ["Core/EternalWars.Core.Generation/TemplateEditorSession.cs"] = 850,
    };

    /// <summary>The partial classes above <see cref="FamilyLimit"/> lines over their files on 2026-12-11 (project folder and class), with their limit.</summary>
    private static readonly Dictionary<string, int> LargeFamilies = new(StringComparer.Ordinal)
    {
        ["Godot/EternalWars.Godot.UI: TownScreenPanel"] = 3040,
    };

    /// <summary>A listed file or class this far under its allowance has the allowance lowered, so what was won is kept.</summary>
    private const int Slack = 25;

    /// <summary>The methods suppressed in the <c>ComplexitySuppressions.cs</c> files (ADR-472); it only goes down.</summary>
    private const int ComplexitySuppressions = 14;

    /// <summary>The complexity a method may have (<c>CodeMetricsConfig.txt</c>, ADR-472): it only goes down.</summary>
    private const int ComplexityThreshold = 30;

    /// <summary>The files that may switch a banned API's error off, each for the reason beside its pragma (ADR-521).</summary>
    private static readonly string[] BannedApiExceptions =
    [
        "Core/EternalWars.Core.Domain/Common/WorkClock.cs", // the one clock, for profiles
        "Core/EternalWars.Core.Domain/Scenarios/DemoScenario.cs", // the demo map, rebuilt from its seed by saves and replays
    ];

    private static readonly Regex PartialType = new(@"\bpartial\s+(?:class|record\s+struct|record|struct)\s+(\w+)", RegexOptions.Compiled);

    [Fact]
    public void NoSourceFile_IsOverTheLimit_ButTheListedOnes()
    {
        var sizes = Sources().ToDictionary(Relative, f => File.ReadLines(f).Count(), StringComparer.Ordinal);

        Assert.Empty(Problems(sizes, LargeFiles, FileLimit, "file", "Split it (a class of its own for each part)"));
    }

    [Fact]
    public void NoPartialClass_IsOverTheLimit_ButTheListedOnes()
    {
        var families = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var file in Sources())
        {
            var relative = Relative(file);
            var project = string.Join('/', relative.Split('/')[..2]);
            var lines = File.ReadLines(file).Count();
            foreach (var type in PartialType.Matches(File.ReadAllText(file)).Select(m => m.Groups[1].Value).Distinct(StringComparer.Ordinal))
            {
                var key = $"{project}: {type}";
                families[key] = families.GetValueOrDefault(key) + lines;
            }
        }

        Assert.Empty(Problems(families, LargeFamilies, FamilyLimit, "partial class", "Move a part into a class of its own (a section, a window, a helper)"));
    }

    /// <summary>A method above the complexity threshold is split, not suppressed: the list of suppressions only gets shorter.</summary>
    [Fact]
    public void TheComplexitySuppressions_OnlyGetFewer()
    {
        var count = Sources().Where(f => Path.GetFileName(f) == "ComplexitySuppressions.cs").Sum(f => Regex.Matches(File.ReadAllText(f), "\"CA1502:").Count);

        Assert.True(
            count == ComplexitySuppressions,
            count > ComplexitySuppressions
                ? $"{count} CA1502 suppressions, {ComplexitySuppressions} allowed: split the method instead of suppressing it (ADR-469, ADR-521)."
                : $"{count} CA1502 suppressions left: lower {nameof(ComplexitySuppressions)} in this test to {count}.");
    }

    /// <summary>The complexity ratchet has one way round it, the suppression files: no attribute or pragma elsewhere, and its threshold stays.</summary>
    [Fact]
    public void TheComplexityRatchet_IsSwitchedOffNowhereElse_AndItsThresholdStays()
    {
        var elsewhere = Sources()
            .Where(f => Path.GetFileName(f) != "ComplexitySuppressions.cs" && File.ReadAllText(f).Contains("CA1502", StringComparison.Ordinal))
            .Select(Relative).ToList();
        var threshold = Regex.Match(File.ReadAllText(Path.Combine(Root(), "CodeMetricsConfig.txt")), @"^CA1502:\s*(\d+)", RegexOptions.Multiline);

        Assert.True(elsewhere.Count == 0, $"CA1502 is named outside the ComplexitySuppressions.cs files: {string.Join(", ", elsewhere)}. Split the method (ADR-469).");
        Assert.True(threshold.Success, "CodeMetricsConfig.txt no longer sets CA1502's threshold.");
        Assert.True(
            threshold.Groups[1].Value == ComplexityThreshold.ToString(System.Globalization.CultureInfo.InvariantCulture),
            $"CA1502's threshold is {threshold.Groups[1].Value}, {ComplexityThreshold} in this test: it only goes down, and this test with it (ADR-469).");
    }

    /// <summary>A banned API's error is switched off only in the listed files, and in no project file.</summary>
    [Fact]
    public void TheBannedApis_AreSwitchedOffOnlyInTheListedFiles()
    {
        var files = Sources().Where(f => File.ReadAllText(f).Contains("RS0030", StringComparison.Ordinal)).Select(Relative).Order(StringComparer.Ordinal).ToList();
        var projects = Directory.GetFiles(Root(), "*.*", SearchOption.AllDirectories)
            .Where(f => Path.GetExtension(f) is ".csproj" or ".props" or ".targets" or ".editorconfig" or ".globalconfig")
            .Where(f => !Regex.IsMatch(f.Replace('\\', '/'), @"/(obj|bin|\.godot|\.git|\.claude)/"))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"NoWarn[^\n]*RS0030|RS0030\.severity\s*=\s*(none|silent|suggestion|warning)"))
            .Select(f => Path.GetRelativePath(Root(), f)).ToList();

        Assert.True(
            files.SequenceEqual(BannedApiExceptions.Order(StringComparer.Ordinal), StringComparer.Ordinal),
            $"RS0030 is named in {string.Join(", ", files)}; the listed exceptions are {string.Join(", ", BannedApiExceptions)}. Use what the ban's message names (ADR-521).");
        Assert.True(projects.Count == 0, $"RS0030 is switched off in {string.Join(", ", projects)}.");
    }

    /// <summary>
    /// What breaks the ratchet: an unlisted item over the limit, a listed one over its own limit, a listed one no longer over the limit, and a
    /// listed one well under its allowance.
    /// </summary>
    private static List<string> Problems(Dictionary<string, int> sizes, Dictionary<string, int> listed, int limit, string what, string advice)
    {
        var problems = new List<string>();
        foreach (var (name, lines) in sizes.OrderBy(s => s.Key, StringComparer.Ordinal))
        {
            if (listed.TryGetValue(name, out var allowed))
            {
                if (lines > allowed)
                {
                    problems.Add($"{name}: {lines} lines, {allowed} allowed for this listed {what}. {advice}; it may not grow (ADR-521).");
                }
                else if (lines <= limit)
                {
                    problems.Add($"{name}: {lines} lines, no longer over {limit}. Take it off the list in SizeRatchetTests.");
                }
                else if (lines < allowed - Slack)
                {
                    problems.Add($"{name}: {lines} lines, {allowed} allowed. Lower its allowance in SizeRatchetTests to {(lines + 9) / 10 * 10}.");
                }
            }
            else if (lines > limit)
            {
                problems.Add($"{name}: {lines} lines, the limit for a {what} is {limit}. {advice} (ADR-521).");
            }
        }

        problems.AddRange(listed.Keys.Where(k => !sizes.ContainsKey(k)).Select(k => $"{k}: listed in SizeRatchetTests but gone. Take it off the list."));
        return problems;
    }

    /// <summary>The C# sources under <c>src/</c>, without build output and Godot's generated files.</summary>
    private static IEnumerable<string> Sources() =>
        Directory.GetFiles(Path.Combine(Root(), "src"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f.Replace('\\', '/'), "/(obj|bin|\\.godot)/"));

    private static string Relative(string file) => Path.GetRelativePath(Path.Combine(Root(), "src"), file).Replace('\\', '/');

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
