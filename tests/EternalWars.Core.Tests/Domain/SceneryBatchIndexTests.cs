using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class SceneryBatchIndexTests
{
    [Fact]
    public void HiddenBatchesKeepTheViewAliveUntilRemoved()
    {
        var index = new SceneryBatchIndex<string>();
        Assert.True(index.Empty);
        var slot = index.Add("tree", false);
        Assert.False(index.Empty);
        Assert.Empty(Shown(index));
        index.SetShown(slot, true);
        index.SetShown(slot, true);
        Assert.Equal(["tree"], Shown(index));
        index.Remove(slot);
        Assert.True(index.Empty);
        Assert.Empty(Shown(index));
    }

    [Fact]
    public void VisibilityAndReusedSlotsMatchTheOriginalWalkAcrossWordBoundaries()
    {
        var index = new SceneryBatchIndex<string>();
        var original = new HashSet<string>();
        var hidden = new HashSet<string>();
        for (var i = 0; i < 194; i++)
        {
            var name = $"batch{i}";
            original.Add(name);
            index.Add(name, true);
        }

        for (var i = 0; i < 192; i++)
        {
            hidden.Add($"batch{i}");
            index.SetShown(i, false);
        }

        Assert.Equal(original.Where(name => !hidden.Contains(name)), Shown(index));
        foreach (var slot in new[] { 191, 64, 63, 0 })
        {
            hidden.Remove($"batch{slot}");
            index.SetShown(slot, true);
        }

        Assert.Equal(original.Where(name => !hidden.Contains(name)), Shown(index));
        foreach (var slot in new[] { 64, 127, 192, 63 })
        {
            original.Remove($"batch{slot}");
            index.Remove(slot);
        }

        foreach (var name in new[] { "new tree", "new rock", "new ruin" })
        {
            original.Add(name);
            index.Add(name, true);
        }

        Assert.Equal(original.Where(name => !hidden.Contains(name)), Shown(index));
    }

    private static List<string> Shown(SceneryBatchIndex<string> index)
    {
        List<string> shown = [];
        foreach (var batch in index) shown.Add(batch);
        return shown;
    }
}
