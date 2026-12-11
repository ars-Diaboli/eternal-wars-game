using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

/// <summary>
/// The generator's stage timings (ADR-521): every stage of every attempt made while a profile collects, nothing otherwise, and the map the
/// same either way.
/// </summary>
public class GenerationProfileTests
{
    private static readonly string[] Stages =
    [
        "layout", "terrain", "connections", "settlements", "roads", "rivers", "free paths", "treasure", "obelisks", "signs", "path joins",
        "obstacles", "water", "relief", "fairness",
    ];

    private static MapTemplate Duel() => BuiltInTemplates.All[BuiltInTemplates.Keys.ToList().IndexOf("duel")];

    [Fact]
    public void Collect_TimesEveryStageOfAnAttempt_InTheirOrder()
    {
        var template = Duel();

        var profile = GenerationProfile.Collect(() => MapGenerator.Generate(template, template.Sizes.Min(), 5));

        Assert.Equal(Stages, profile.Stages.Select(s => s.Stage));
        Assert.All(profile.Stages, s => Assert.Equal(5UL, s.AttemptSeed));
        Assert.All(profile.Stages, s => Assert.True(s.Time >= TimeSpan.Zero));
    }

    [Fact]
    public void Collect_KeepsEachAttemptOfTheBestOfSeveral_UnderItsOwnSeed()
    {
        var template = Duel();
        GenerationResult? best = null;

        var profile = GenerationProfile.Collect(() => best = MapGenerator.GenerateBest(template, template.Sizes.Min(), 5));

        // The attempts before the one picked ran too (and those beside it, when several ran at once): each has its stages under its seed.
        var attempts = profile.Stages.GroupBy(s => s.AttemptSeed).ToDictionary(a => a.Key, a => a.Select(s => s.Stage).ToList());
        Assert.True(attempts.Count > best!.Attempt, $"{attempts.Count} attempts timed, attempt {best.Attempt} picked");
        Assert.Equal(Stages, attempts[best.AttemptSeed]);
        Assert.Equal(Stages, attempts[MapGenerator.AttemptSeed(5, 0)]);
    }

    [Fact]
    public void OutsideCollect_NothingIsTimed_AndTheMapIsTheSame()
    {
        var template = Duel();
        var size = template.Sizes.Min();
        string? timed = null;

        var profile = GenerationProfile.Collect(() => timed = GameStateDigest.Describe(EditorMapGenerator.Generate(template, size, 5).Scenario));
        var stages = profile.Stages.Count;
        var plain = GameStateDigest.Describe(EditorMapGenerator.Generate(template, size, 5).Scenario);

        Assert.NotEqual(0, stages);
        Assert.Equal(stages, profile.Stages.Count);
        Assert.Equal(plain, timed);
    }
}
