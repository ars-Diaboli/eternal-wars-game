using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Data;

/// <summary>
/// The template file (<c>*.ewtemplate.json</c>): a sample of each format version from v10 reads, validates and saves as pinned. Format v11
/// (ADR-418, RMG-21) gives a treasure band a density beside the count; older files have counts and load unchanged. Format v12 (ADR-550) gives
/// the template a rule per fairness measure; older files enforce every measure. Format v13 (ADR-557, RMG-23) gives the template a switch for
/// the piles beside the mines; older files have them.
/// </summary>
public class TemplateFormatTests
{
    private static readonly string Samples = Path.Combine(Pinned.Folder(), "TemplateSamples");

    /// <summary>The oldest format with a sample: older ones are covered by the tests of their own features.</summary>
    private const int FirstSample = 10;

    private static string SamplePath(int version) => Path.Combine(Samples, $"v{version:00}{TemplateSerializer.FileExtension}");

    [Fact]
    public void TheFormat_WritesTheSampleTemplateAsPinned()
    {
        Pinned.Check(
            SamplePath(MapTemplate.CurrentFormatVersion), TemplateSerializer.Serialize(Sample()),
            "The template format writes the sample differently than before: bump MapTemplate.CurrentFormatVersion, keep the old sample and add a new one.");
    }

    /// <summary>Every sample, the older versions' too, reads, passes the validator and writes as the current format writes it.</summary>
    [Fact]
    public void EverySample_Reads_Validates_AndSavesAsItsUpgradedForm()
    {
        var files = Directory.GetFiles(Samples, "*" + TemplateSerializer.FileExtension).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(Enumerable.Range(FirstSample, MapTemplate.CurrentFormatVersion - FirstSample + 1).Select(SamplePath), files);
        foreach (var file in files)
        {
            var template = TemplateSerializer.Load(file);
            Assert.DoesNotContain(TemplateValidator.Validate(template), i => i.Severity == IssueSeverity.Error);
            var saved = TemplateSerializer.Serialize(template);

            var pinned = template.FormatVersion == MapTemplate.CurrentFormatVersion ? file : file[..^TemplateSerializer.FileExtension.Length] + ".upgraded.json";
            Pinned.Check(pinned, saved, $"Reading {Path.GetFileName(file)} and saving it gives another file than before: an older template would now load differently.");
        }
    }

    [Fact]
    public void AV10File_KeepsItsCounts_AndGetsNoDensity()
    {
        var template = TemplateSerializer.Load(SamplePath(10));

        Assert.Equal(10, template.FormatVersion);
        Assert.All(template.Zones.SelectMany(z => z.Treasure), b => Assert.Null(b.Density));
        Assert.Contains(template.Zones.SelectMany(z => z.Treasure), b => b.Count > 0);
        Assert.DoesNotContain("density", TemplateSerializer.Serialize(template), StringComparison.Ordinal);
    }

    [Fact]
    public void AV11File_EnforcesEveryFairnessMeasure()
    {
        var template = TemplateSerializer.Load(SamplePath(11));

        Assert.Equal(11, template.FormatVersion);
        Assert.Equal(new TemplateFairness(), template.Fairness);
        Assert.Contains("\"fairness\"", TemplateSerializer.Serialize(template), StringComparison.Ordinal);
    }

    [Fact]
    public void TheSample_KeepsItsFairnessRules_AndItsMinePiles()
    {
        var template = TemplateSerializer.Load(SamplePath(MapTemplate.CurrentFormatVersion));

        Assert.Equal(new TemplateFairness { Treasure = FairnessRule.Advisory, GuardWay = FairnessRule.Off }, template.Fairness);
        Assert.False(template.MinePiles);
    }

    [Fact]
    public void AV12File_LaysPilesBesideItsMines()
    {
        var template = TemplateSerializer.Load(SamplePath(12));

        Assert.Equal(12, template.FormatVersion);
        Assert.True(template.MinePiles);
        Assert.Contains("\"minePiles\": true", TemplateSerializer.Serialize(template), StringComparison.Ordinal);
    }

    [Fact]
    public void ABand_HasExactlyOneOfACountAndADensity()
    {
        string[] Errors(TreasureBand band) => [.. TemplateValidator.Validate(Sample() with { Zones = [.. Sample().Zones.Select(z => z.Id == "middle" ? z with { Treasure = [band] } : z)] })
            .Where(i => i.Severity == IssueSeverity.Error).Select(i => i.Message)];

        Assert.Empty(Errors(new TreasureBand(500, 1500, 3)));
        Assert.Empty(Errors(new TreasureBand(500, 1500, Density: 4)));
        Assert.Contains(Errors(new TreasureBand(500, 1500, 3, 4)), e => e.Contains("both a count and a density", StringComparison.Ordinal));
        Assert.Contains(Errors(new TreasureBand(500, 1500)), e => e.Contains("neither a count nor a density", StringComparison.Ordinal));
        Assert.Contains(Errors(new TreasureBand(500, 1500, Density: 0)), e => e.Contains("below 1", StringComparison.Ordinal));
        Assert.Contains(Errors(new TreasureBand(500, 100, 3)), e => e.Contains("treasure band", StringComparison.Ordinal));
    }

    /// <summary>Two starts and a middle zone whose treasure is a band by count and two by density.</summary>
    private static MapTemplate Sample() => new()
    {
        Name = "Format sample",
        Description = "Two starts and a middle zone.",
        Sizes = [72, 96],
        Fairness = new TemplateFairness { Treasure = FairnessRule.Advisory, GuardWay = FairnessRule.Off },
        MinePiles = false,
        Zones =
        [
            new TemplateZone
            {
                Id = "start-1", Type = ZoneType.PlayerStart, Owner = 0, Size = 2, PlayerTowns = CountRange.Exactly(1),
                Treasure = [new TreasureBand(500, 1500, 4)], Monsters = MonsterStrength.Weak,
            },
            new TemplateZone
            {
                Id = "start-2", Type = ZoneType.PlayerStart, Owner = 1, Size = 2, PlayerTowns = CountRange.Exactly(1),
                Treasure = [new TreasureBand(500, 1500, 4)], Monsters = MonsterStrength.Weak,
            },
            new TemplateZone
            {
                Id = "middle", Size = 3, Obstacles = ObstacleDensity.Normal,
                Treasure = [new TreasureBand(500, 3000, Density: 9), new TreasureBand(3000, 6000, Density: 4), new TreasureBand(10000, 15000, 1)],
            },
        ],
        Connections =
        [
            new TemplateConnection { From = "start-1", To = "middle", GuardValue = 2000 },
            new TemplateConnection { From = "start-2", To = "middle", GuardValue = 2000 },
        ],
    };
}
