using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The memory setting (ADR-558): how many of a kind of thing the game keeps loaded, by the mode, the graphics level and the machine's free memory.</summary>
public class MemoryPolicyTests
{
    private const long Gigabyte = 1024L * 1024 * 1024;
    private static readonly MemoryUse Use = new("things", BytesEach: Gigabyte / 4, Most: 8);

    [Fact]
    public void TheDefault_IsAuto() => Assert.Equal(MemoryMode.Auto, InterfaceSettings.Default.Memory);

    [Theory]
    [InlineData(GraphicsQuality.High)]
    [InlineData(GraphicsQuality.Low)]
    public void KeepMore_KeepsTheMost_WhateverTheMachineReports(GraphicsQuality graphics)
    {
        Assert.Equal(8, new MemoryPolicy(MemoryMode.KeepMore, graphics, MachineMemory.Unknown).Keeps(Use));
        Assert.Equal(8, new MemoryPolicy(MemoryMode.KeepMore, graphics, new MachineMemory(0, 4 * Gigabyte)).Keeps(Use));
    }

    [Fact]
    public void KeepLess_KeepsOne_OnAnyMachine() =>
        Assert.Equal(1, new MemoryPolicy(MemoryMode.KeepLess, GraphicsQuality.High, new MachineMemory(64 * Gigabyte, 64 * Gigabyte)).Keeps(Use));

    [Fact]
    public void Auto_KeepsTheMost_WithMemoryToSpare() =>
        Assert.Equal(8, new MemoryPolicy(MemoryMode.Auto, GraphicsQuality.High, new MachineMemory(32 * Gigabyte, 64 * Gigabyte)).Keeps(Use));

    [Fact]
    public void Auto_KeepsOne_OnTheLowGraphicsLevel_OrAMachineThatReportsNothing()
    {
        Assert.Equal(1, new MemoryPolicy(MemoryMode.Auto, GraphicsQuality.Low, new MachineMemory(32 * Gigabyte, 64 * Gigabyte)).Keeps(Use));
        Assert.Equal(1, new MemoryPolicy(MemoryMode.Auto, GraphicsQuality.High, MachineMemory.Unknown).Keeps(Use));
    }

    [Theory]
    [InlineData(0, 1)] // nothing free: one, the least
    [InlineData(2048, 1)] // the reserve and nothing more: one
    [InlineData(2304, 2)] // a quarter of a gigabyte over it: one more
    [InlineData(2816, 4)] // three more
    [InlineData(4096, 8)] // eight more fit, the most is eight
    public void Auto_KeepsAsManyAsLeaveTheReserveFree_OneAtTheLeast(long freeMegabytes, int kept)
    {
        var machine = new MachineMemory(freeMegabytes * 1024 * 1024, 8 * Gigabyte);

        Assert.Equal(kept, new MemoryPolicy(MemoryMode.Auto, GraphicsQuality.Medium, machine).Keeps(Use));
    }

    [Fact]
    public void TheTownLayouts_AreKeptOneAFactionThePlayersCanHold_AtMostEight()
    {
        var lots = new MemoryPolicy(MemoryMode.Auto, GraphicsQuality.High, new MachineMemory(32 * Gigabyte, 64 * Gigabyte));

        Assert.Equal(8, lots.Keeps(MemoryUses.TownLayouts));
        Assert.Equal(1, (lots with { Mode = MemoryMode.KeepLess }).Keeps(MemoryUses.TownLayouts));
        Assert.Equal(1, (lots with { Graphics = GraphicsQuality.Low }).Keeps(MemoryUses.TownLayouts));
    }

    [Fact]
    public void ThePolicyOfTheSettings_ReadsThemNormalized()
    {
        var machine = new MachineMemory(32 * Gigabyte, 64 * Gigabyte);
        var policy = MemoryPolicy.Of(new InterfaceSettings(Graphics: (GraphicsQuality)9, Memory: (MemoryMode)9), machine);

        Assert.Equal(new MemoryPolicy(MemoryMode.Auto, GraphicsQuality.High, machine), policy);
        Assert.Contains("keeps 8 town layouts", policy.Describe(MemoryUses.TownLayouts), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(GraphicsQuality.Low, 1900)]
    [InlineData(GraphicsQuality.Medium, 3800)]
    [InlineData(GraphicsQuality.High, 5700)]
    public void AutoReservesRoomForTheNextLayoutWithinThePreset(GraphicsQuality graphics, int mb)
    {
        var use = MemoryUses.TownLayouts;
        var auto = new MemoryPolicy(MemoryMode.Auto, graphics, new MachineMemory(32 * Gigabyte, 64 * Gigabyte));

        Assert.Equal((long)mb << 20, auto.VideoBudgetBytes);
        Assert.True(auto.HasVideoRoom(use, auto.VideoBudgetBytes - (2 * use.VideoBytesEach)));
        Assert.False(auto.HasVideoRoom(use, auto.VideoBudgetBytes - (2 * use.VideoBytesEach) + 1));
        Assert.True(auto.HasVideoRoom(use, -1)); // unknown
        Assert.True((auto with { Mode = MemoryMode.KeepMore }).HasVideoRoom(use, 8 * Gigabyte));
        Assert.False((auto with { Mode = MemoryMode.KeepLess }).HasVideoRoom(use, 0));
    }

    [Fact]
    public void Auto_LetsAKeptThingGo_OnlyOnceNoRoomIsLeftForOneMore_SoWhatIsKeptBetweenTheTwoStays()
    {
        var auto = new MemoryPolicy(MemoryMode.Auto, GraphicsQuality.High, new MachineMemory(32 * Gigabyte, 64 * Gigabyte));
        var use = new MemoryUse("things", BytesEach: 1, Most: 8, VideoBytesEach: 100L * 1024 * 1024);
        var between = auto.VideoBudgetBytes - (150L * 1024 * 1024);

        Assert.False(auto.HasVideoRoom(use, between)); // no room to load one more to keep ...
        Assert.False(auto.IsOverVideoBudget(use, between)); // ... and none goes
        Assert.False(auto.IsOverVideoBudget(use, auto.VideoBudgetBytes - use.VideoBytesEach));
        Assert.True(auto.IsOverVideoBudget(use, auto.VideoBudgetBytes - use.VideoBytesEach + 1)); // no room left to load one
        Assert.True(auto.IsOverVideoBudget(use, auto.VideoBudgetBytes + 1));
        Assert.False(auto.IsOverVideoBudget(use, -1)); // unknown
        Assert.False((auto with { Mode = MemoryMode.KeepMore }).IsOverVideoBudget(use, 8 * Gigabyte));
        Assert.False((auto with { Mode = MemoryMode.KeepLess }).IsOverVideoBudget(use, 8 * Gigabyte));
    }
}
