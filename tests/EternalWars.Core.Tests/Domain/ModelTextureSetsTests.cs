using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The models' two texture sets (ADR-552): which file a model is read from at each set, and who asks for which set.</summary>
public class ModelTextureSetsTests
{
    [Fact]
    public void ConvertedTreesHaveOneCandidateAndTierSpecificMaterials()
    {
        const string folder = "res://shared/models/nature/";
        foreach (var name in new[] { "deadtree_split_ash", "deadtree_gnarled_oak", "deadtree_shattered_chestnut" })
        {
            var binding = Assert.IsType<MaterialBinding>(MaterialCatalog.Default.For(name));
            var finish = Assert.Single(binding.Slots).Finish;
            Assert.Equal("materials/256/finishes/bark_dead.tres", finish.PathFor(256));
            Assert.Equal("materials/finishes/bark_dead.tres", finish.PathFor(1024));
            foreach (var tier in ModelTextureSets.Sizes)
            {
                Assert.Equal([folder + name + ".glb"], ModelTextureSets.Candidates(folder, name, tier));
            }
        }
    }

    [Fact]
    public void OverridesPreserveSlotOrderAndReferenceRegisteredFinishes()
    {
        const string finishes = "id,albedo,normal,orm,recipe\na,a_albedo,a_normal,a_orm,wood\nb,b_albedo,b_normal,b_orm,wood\n";
        const string slots = "variant,mesh,source,slot,finish\nt,t,wood,trunk,a\nt,t,end,rings,b\n";
        const string alternate = "v,t,wood,trunk,b\nv,t,end,rings,a\n";
        var catalog = new MaterialCatalog(finishes, slots + alternate);
        var original = catalog.For("t")!;
        var variant = catalog.For("v")!;
        Assert.Equal("a|b", original.FinishKey);
        Assert.Equal("b|a", variant.FinishKey);
        Assert.Same(original.Slots[0].Finish, variant.Slots[1].Finish);
        variant.ValidateSlots(["ew_trunk", "ew_rings"]);
        Assert.Throws<InvalidDataException>(() => variant.ValidateSlots(["ew_rings", "ew_trunk"]));
        Assert.Throws<InvalidDataException>(() => variant.ValidateSlots(["ew_trunk"]));
        Assert.Throws<FormatException>(() => new MaterialCatalog(finishes, slots + "v,t,wood,trunk,b\n"));
        Assert.Throws<FormatException>(() => new MaterialCatalog(finishes, slots + "v,t,wood,trunk,unknown\n"));
        Assert.Throws<FormatException>(() => new MaterialCatalog(finishes.Replace("a_orm", "a_normal", StringComparison.Ordinal), slots));
    }

    [Fact]
    public void TheFirstDeadwoodBackupStillLoads()
    {
        const string finishes = "id,albedo,normal,orm\nbark_dead,d_albedo,d_normal,d_orm\n";
        const string slots = "variant,mesh,source,slot,finish\nt,t,wood,trunk,bark_dead\n";
        var catalog = new MaterialCatalog(finishes, slots);
        Assert.Equal("wood", Assert.Single(catalog.For("t")!.Slots).Finish.Recipe);
    }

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
    public void OnlyLowUsesTheLightTextureSet()
    {
        Assert.Equal(ModelTextureSets.Full, GraphicsLevel.Of(GraphicsQuality.High).ModelTextures);
        Assert.Equal(ModelTextureSets.Full, GraphicsLevel.Of(GraphicsQuality.Medium).ModelTextures);
        Assert.Equal(ModelTextureSets.Light, GraphicsLevel.Of(GraphicsQuality.Low).ModelTextures);
    }

    [Fact]
    public void BothEditorBudgetsUseFullTexturesAndPreserveLegacyPreferences()
    {
        Assert.Equal(ModelTextureSets.Full, new EditorPreferences().ModelTextures);
        Assert.Equal(ModelTextureSets.Full, new EditorPreferences { Graphics = GraphicsQuality.Medium }.Normalized().ModelTextures);
        Assert.Equal(GraphicsQuality.Medium, EditorPreferences.FromLegacyTextureSize(256));
        Assert.Equal(GraphicsQuality.Medium, EditorPreferences.FromLegacyTextureSize(300));
        Assert.Equal(GraphicsQuality.High, EditorPreferences.FromLegacyTextureSize(1024));
        Assert.Equal(GraphicsQuality.High, new EditorPreferences { Graphics = GraphicsQuality.Low }.Normalized().Graphics);
    }
}
