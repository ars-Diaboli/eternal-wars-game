using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The models' two texture sets (ADR-552): which file a model is read from at each set, and who asks for which set.</summary>
public class ModelTextureSetsTests
{
    private const string Folder = "res://shared/models/scenery/";

    [Fact]
    public void TheFullSet_ReadsTheModelWhereItIs()
    {
        Assert.Equal([$"{Folder}scenery_rock_huge_deep.glb"], ModelTextureSets.Candidates(Folder, "scenery_rock_huge_deep", ModelTextureSets.Full));
    }

    [Fact]
    public void TheLightSet_ReadsTheCopyInTheFolderNamedByItsSize_ThenTheFullFile()
    {
        Assert.Equal(
            [$"{Folder}256/scenery_rock_huge_deep.glb", $"{Folder}scenery_rock_huge_deep.glb"],
            ModelTextureSets.Candidates(Folder, "scenery_rock_huge_deep", ModelTextureSets.Light));
    }

    [Theory]
    [InlineData(1024, 1024)]
    [InlineData(256, 256)]
    [InlineData(4096, 1024)]
    [InlineData(512, 256)]
    [InlineData(640, 1024)] // as near to both: the full set
    [InlineData(0, 256)]
    [InlineData(-5, 256)]
    [InlineData(int.MaxValue, 1024)]
    public void ASizeThatIsNoSet_ReadsAsTheNearestSet(int size, int expected) => Assert.Equal(expected, ModelTextureSets.Normalized(size));

    [Fact]
    public void TheGraphicsLevels_DrawTheFullSetAtHigh_AndTheLightSetBelow()
    {
        Assert.Equal(ModelTextureSets.Full, GraphicsLevel.Of(GraphicsQuality.High).ModelTextures);
        Assert.Equal(ModelTextureSets.Light, GraphicsLevel.Of(GraphicsQuality.Medium).ModelTextures);
        Assert.Equal(ModelTextureSets.Light, GraphicsLevel.Of(GraphicsQuality.Low).ModelTextures);
    }

    [Fact]
    public void TheEditor_DrawsTheFullSetByDefault_AndKeepsASetItIsGiven()
    {
        Assert.Equal(ModelTextureSets.Full, new EditorPreferences().ModelTextures);
        Assert.Equal(ModelTextureSets.Light, new EditorPreferences { ModelTextures = ModelTextureSets.Light }.Normalized().ModelTextures);
        Assert.Equal(ModelTextureSets.Light, new EditorPreferences { ModelTextures = 300 }.Normalized().ModelTextures); // from a file
    }
}
