using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class LeafMipCoverageTests
{
    [Theory]
    [InlineData("tree_norway_maple_canopy_leaves_albedo.png")]
    [InlineData("tree_engelmann_spruce_canopy_needles_albedo.png")]
    [InlineData("shrub_common_box_leaves_albedo.png")]
    public void FullAndLightTexturesHaveTheirOwnBoundedMipCorrections(string file)
    {
        var full = LeafMipCoverage.Scales("textures/" + file, 0.39f);
        var light = LeafMipCoverage.Scales("256/textures/" + file, 0.39f);
        Assert.Equal(8, full.Length);
        Assert.Equal(8, light.Length);
        Assert.False(full.SequenceEqual(light));
        foreach (var scale in full) Assert.InRange((int)scale, 800, 1250);
        foreach (var scale in light) Assert.InRange((int)scale, 800, 1250);
    }

    [Theory]
    [InlineData("textures/tree_norway_maple_canopy_leaves_albedo.png", 0.5f)]
    [InlineData("textures/tree_norway_maple_canopy_leaves_albedo.png", 0f)]
    [InlineData("textures/tree_norway_maple_bark_relief_albedo.png", 0.39f)]
    [InlineData("textures/unmeasured_leaves_albedo.png", 0.39f)]
    public void UnknownCutoutsAndOpaqueSurfacesStayUnmodified(string path, float cutoff)
    {
        Assert.True(LeafMipCoverage.Scales(path, cutoff).IsEmpty);
    }
}
