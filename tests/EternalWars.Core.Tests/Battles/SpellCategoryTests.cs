using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Magic;

namespace EternalWars.Core.Tests.Battles;

/// <summary>The spell book's categories (ADR-493): every shipped spell has one, read from its battle effect.</summary>
public class SpellCategoryTests
{
    [Theory]
    [InlineData("light.distant-vision", SpellCategory.WorldMap)]
    [InlineData("shadow.eavesdrop", SpellCategory.WorldMap)]
    [InlineData("light.smite", SpellCategory.Offensive)]
    [InlineData("death.final-reckoning", SpellCategory.Offensive)]
    [InlineData("chaos.fire-wall", SpellCategory.Offensive)]
    [InlineData("light.consecrate", SpellCategory.Offensive)]
    [InlineData("light.bless", SpellCategory.Buff)]
    [InlineData("light.heal", SpellCategory.Buff)]
    [InlineData("light.resurrection", SpellCategory.Buff)]
    [InlineData("light.purge", SpellCategory.Buff)]
    [InlineData("arcana.teleport", SpellCategory.Buff)]
    [InlineData("chaos.blood-price", SpellCategory.Buff)]
    [InlineData("shadow.blind", SpellCategory.Debuff)]
    [InlineData("arcana.unravel", SpellCategory.Debuff)]
    [InlineData("death.bone-wall", SpellCategory.Debuff)]
    [InlineData("shadow.darkness", SpellCategory.Debuff)]
    [InlineData("nature.summon-pack", SpellCategory.Summoning)]
    [InlineData("arcana.mirror-image", SpellCategory.Summoning)]
    [InlineData("death.raise-dead", SpellCategory.Summoning)]
    public void ASpellsCategory_ComesFromWhatItDoes(string id, SpellCategory expected) =>
        Assert.Equal(expected, SpellCategories.Of(SpellCatalog.Default.Get(id)));

    [Fact]
    public void EveryCategory_HoldsShippedSpells_AndHasATitle()
    {
        var used = SpellCatalog.Default.All.Select(SpellCategories.Of).ToHashSet();
        Assert.All(SpellCategories.All, c =>
        {
            Assert.Contains(c.Category, used);
            Assert.False(string.IsNullOrWhiteSpace(c.Title));
        });
        Assert.Equal(Enum.GetValues<SpellCategory>().Length, SpellCategories.All.Count);
    }

    [Fact]
    public void Rally_Lifts_AndTheOtherWarcries_Hamper()
    {
        Assert.Equal(SpellCategory.Buff, SpellCategories.Of(Warcry.Rally));
        Assert.Equal(SpellCategory.Debuff, SpellCategories.Of(Warcry.Intimidate));
        Assert.Equal(SpellCategory.Debuff, SpellCategories.Of(Warcry.Terror));
    }
}
