using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class ParticleBudgetTests
{
    [Fact]
    public void BudgetFallsInTwoStepsOnlyWhileOverloaded()
    {
        var budget = new ParticleBudget();
        Assert.Equal(ParticleTier.Full, budget.Observe(500, 10, 5, true));
        Assert.Equal(ParticleTier.Full, Run(budget, 10, 8));
        Assert.Equal(ParticleTier.Full, Run(budget, 12, 3));
        Assert.Equal(new ParticleTier(24, 0.8f, 9f), Run(budget, 12, 1));
        Assert.Equal(ParticleTier.Reduced, Run(budget, 12, 60));
        Assert.Equal(new ParticleTier(15, 0.6f, 7f), Run(budget, 15, 4));
        Assert.Equal(ParticleTier.Lean, Run(budget, 40, 100));
    }

    [Fact]
    public void RecoveryWaitsForSustainedHeadroomAtEachTier()
    {
        var budget = new ParticleBudget();
        Assert.Equal(ParticleTier.Lean, Run(budget, 20, 8));
        Assert.Equal(ParticleTier.Lean, Run(budget, 11, 40));
        Assert.Equal(ParticleTier.Lean, Run(budget, 10, 19));
        Assert.Equal(ParticleTier.Reduced, Run(budget, 10, 1));
        Assert.Equal(ParticleTier.Reduced, Run(budget, 9, 40));
        Assert.Equal(ParticleTier.Reduced, Run(budget, 7, 19));
        Assert.Equal(new ParticleTier(30, 1, 11), Run(budget, 7, 1));
    }

    [Fact]
    public void MissingTimingsBreakTheStreakAndDisablingImmediatelyRestoresFullDetail()
    {
        var budget = new ParticleBudget();
        Run(budget, 20, 7);
        Assert.Equal(ParticleTier.Reduced, budget.Observe(double.NaN, 10, 0.1, true));
        Assert.Equal(ParticleTier.Reduced, Run(budget, 20, 3));
        Assert.Equal(ParticleTier.Reduced, budget.Observe(20, 0, 0.1, true));
        Assert.Equal(ParticleTier.Reduced, Run(budget, 20, 3));
        Assert.Equal(ParticleTier.Full, budget.Observe(20, 10, 0.1, false));
        Assert.Equal(ParticleTier.Full, Run(budget, 20, 3));
        budget.Reset();
        Assert.Equal(ParticleTier.Full, Run(budget, 20, 3));
    }

    private static ParticleTier Run(ParticleBudget budget, double gpuMs, int frames)
    {
        var tier = ParticleTier.Full;
        for (var i = 0; i < frames; i++) tier = budget.Observe(gpuMs, 10, 0.1, true);
        return tier;
    }
}
