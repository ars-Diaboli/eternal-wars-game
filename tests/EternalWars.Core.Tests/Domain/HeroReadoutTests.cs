using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The hero screen's read-outs (ADR-407): <see cref="HeroStatSources"/>, <see cref="ArtifactWearPreview"/>, <see cref="ArtifactOrder"/> and
/// <see cref="ArtifactRarities"/>. They read the state and change nothing.
/// </summary>
public class HeroReadoutTests
{
    private static (GameState State, Hero Hero) Dressed(ArtifactId[]? worn = null, ArtifactId[]? backpack = null)
    {
        var state = Create("A...", "...B");
        var hero = state.GetHero(A);
        hero.Artifacts.ReplaceWith(worn ?? [], backpack ?? [], state.Artifacts);
        return (state, hero);
    }

    private static IReadOnlyList<StatSource> Lines(GameState state, Hero hero, HeroStat stat) => HeroStatSources.Of(state, hero, stat);

    // Stat sources --------------------------------------------------------------------------------------------------

    [Fact]
    public void PrimaryStats_SplitIntoTheRostersBase_LevelsAndVisits_AndEachArtifact()
    {
        var (state, hero) = Dressed(worn: ["centaurs-ax", "ring-of-the-magi", "scholars-cap"]);
        var roster = state.HeroRoster.All.First(h => h.Attack > 0);
        hero.Definition = roster.Id;
        hero.Attack = roster.Attack + 3;
        hero.SpellPower = roster.SpellPower;

        Assert.Equal(
            [new StatSource(HeroStatSources.Base, roster.Attack), new StatSource(HeroStatSources.LevelsAndVisits, 3), new StatSource("Centaur's Axe", 2)],
            Lines(state, hero, HeroStat.Attack));
        Assert.Equal(
            [new StatSource(HeroStatSources.Base, roster.SpellPower), new StatSource("Ring of the Magi", 6)], // the relic with its pieces' effects
            Lines(state, hero, HeroStat.SpellPower));
        foreach (var (stat, total) in new[] { (HeroStat.Attack, hero.TotalAttack), (HeroStat.Defense, hero.TotalDefense), (HeroStat.SpellPower, hero.TotalSpellPower), (HeroStat.Knowledge, hero.TotalKnowledge) })
        {
            Assert.Equal(total, HeroStatSources.Total(Lines(state, hero, stat)));
        }
    }

    [Fact]
    public void AMapHeroWithoutARosterEntry_HasOneOwnLine()
    {
        var (state, hero) = Dressed();
        hero.Defense = 4;
        Assert.Equal([new StatSource(HeroStatSources.Own, 4)], Lines(state, hero, HeroStat.Defense));
        Assert.Equal([new StatSource(HeroStatSources.Own, 0)], Lines(state, hero, HeroStat.Morale)); // the first line stays, the empty ones go
    }

    [Fact]
    public void MoraleAndLuck_ListTheHero_Artifacts_Leadership_AndStatuses_AddingUpToTheCard()
    {
        var (state, hero) = Dressed(worn: ["badge-of-courage", "iron-band", "iron-band"]);
        hero.Morale = 1;
        hero.Skills.Set(BuiltInSkills.Leadership, SkillLevel.Advanced);
        hero.AddStatus(new HeroStatus("faerie-ring-test", HeroStatusKind.Luck, 1, StatusExpiry.NextBattle));
        hero.AddStatus(new HeroStatus("temple-test", HeroStatusKind.Morale, -1, StatusExpiry.NextBattle));

        Assert.Equal(
            [new StatSource(HeroStatSources.Own, 1), new StatSource("Badge of Courage", 1), new StatSource(BuiltInSkills.Get(BuiltInSkills.Leadership).Name, 2), new StatSource("temple-test", -1)],
            Lines(state, hero, HeroStat.Morale));
        Assert.Equal(
            [new StatSource(HeroStatSources.Own, 0), new StatSource("Iron Band", 2), new StatSource("faerie-ring-test", 1)], // two of one ring are one line
            Lines(state, hero, HeroStat.Luck));
        Assert.Equal(hero.TotalMorale, HeroStatSources.Total(Lines(state, hero, HeroStat.Morale)));
        Assert.Equal(hero.TotalLuck, HeroStatSources.Total(Lines(state, hero, HeroStat.Luck)));
    }

    [Theory]
    [InlineData(SkillLevel.None, 0)]
    [InlineData(SkillLevel.Basic, 0)]
    [InlineData(SkillLevel.Expert, 120)]
    public void Movement_StartsAtTheSlowestCreature_AndAddsUpToTheDailyAllowance(SkillLevel logistics, int stables)
    {
        var (state, hero) = Dressed(worn: ["pilgrims-boots", "weathered-cloak", "hearth-charm"]);
        hero.Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 10));
        hero.Army.Set(1, new CreatureStack(BuiltInCreatures.Archer, 3));
        hero.Skills.Set(BuiltInSkills.Logistics, logistics);
        if (stables > 0)
        {
            hero.AddStatus(new HeroStatus("stables-test", HeroStatusKind.Movement, stables, StatusExpiry.EndOfWeek));
        }

        var lines = Lines(state, hero, HeroStat.Movement);

        var slowest = MovementAllowance.SlowestMapSpeed(hero, state.Creatures);
        Assert.Equal(new StatSource(HeroStatSources.SlowestCreature, MovementAllowance.BaseForSlowestSpeed(slowest)), lines[0]);
        Assert.Contains(lines, l => l.Source == "Pilgrim's Road"); // the set's bonus
        Assert.Equal(MovementAllowance.Daily(state, hero), HeroStatSources.Total(lines));
    }

    [Fact]
    public void Scouting_IsTheBase_TheSkill_AndTheArtifactsSight()
    {
        var (state, hero) = Dressed(worn: ["spyglass"]);
        hero.Skills.Set(BuiltInSkills.Scouting, SkillLevel.Basic);
        Assert.Equal(
            [new StatSource(HeroStatSources.Base, Hero.DefaultScoutingRadius), new StatSource(BuiltInSkills.Get(BuiltInSkills.Scouting).Name, 2), new StatSource("Spyglass", 1)],
            Lines(state, hero, HeroStat.Scouting));
        Assert.Equal(hero.ScoutingRadius, HeroStatSources.Total(Lines(state, hero, HeroStat.Scouting)));
    }

    // The wear preview ----------------------------------------------------------------------------------------------

    [Fact]
    public void Preview_OfAFreeSlot_ListsWhatChanges()
    {
        var (state, hero) = Dressed(backpack: ["scholars-cap"]);
        var preview = ArtifactWearPreview.Of(state, hero, "scholars-cap");
        Assert.Equal([new StatChange(HeroStat.Knowledge, 1)], preview.Changes);
        Assert.Null(preview.TakesOff);
        Assert.Equal("+1 Knowledge", preview.Describe(state.Artifacts));
        Assert.False(preview.IsMoreThanItsBonus); // the tooltip leaves the line out (ADR-757)
    }

    [Fact]
    public void Preview_OfAFullSlot_TakesTheWornOneOff()
    {
        var (state, hero) = Dressed(worn: ["rusted-blade"], backpack: ["centaurs-ax"]);
        var before = hero.Artifacts.ToString();
        var preview = ArtifactWearPreview.Of(state, hero, "centaurs-ax");
        Assert.Equal([new StatChange(HeroStat.Attack, 1)], preview.Changes);
        Assert.Equal(new ArtifactId("rusted-blade"), preview.TakesOff);
        Assert.Equal("+1 Attack; takes off Rusted Blade", preview.Describe(state.Artifacts));
        Assert.True(preview.IsMoreThanItsBonus);
        Assert.Equal(before, hero.Artifacts.ToString()); // the preview changes nothing
    }

    [Fact]
    public void Preview_FromTheOtherHero_IntoAFullSlot_NeedsRoomInTheBackpack()
    {
        var (state, hero) = Dressed(worn: ["rusted-blade"], backpack: [.. Enumerable.Repeat("iron-band", ArtifactSlots.BackpackSize)]);

        var preview = ArtifactWearPreview.Of(state, hero, "centaurs-ax", fromOtherHero: true); // carried by the other hero of an exchange

        Assert.False(preview.CanWear);
        Assert.Equal($"{hero.Name}'s backpack is full.", preview.Refusal?.Text);
        Assert.True(ArtifactWearPreview.Of(state, hero, "centaurs-ax").CanWear); // from its own backpack it changes places
    }

    [Fact]
    public void Preview_OfASlotARelicBlocks_SaysWhy()
    {
        var (state, hero) = Dressed(worn: ["ring-of-the-magi"]);
        var preview = ArtifactWearPreview.Of(state, hero, "collar-of-conjuring");
        Assert.False(preview.CanWear);
        Assert.Contains("blocked by an assembled relic", preview.Refusal?.Text);
        Assert.Empty(preview.Changes);
    }

    [Fact]
    public void Preview_NamesTheSetItCompletes_AndTheRelicItReadies()
    {
        var (state, hero) = Dressed(worn: ["pilgrims-boots", "weathered-cloak", "ring-of-conjuring", "collar-of-conjuring"]);
        hero.Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 10));

        var set = ArtifactWearPreview.Of(state, hero, "hearth-charm");
        Assert.Equal(["Pilgrim's Road"], set.SetsCompleted);
        Assert.True(set.Changes.Single(c => c.Stat == HeroStat.Movement).Change > 0);
        Assert.Contains("completes Pilgrim's Road", set.Describe(state.Artifacts));

        var relic = ArtifactWearPreview.Of(state, hero, "cape-of-conjuring");
        Assert.Equal([new ArtifactId("ring-of-the-magi")], relic.RelicsReady);
        Assert.Equal([new StatChange(HeroStat.SpellPower, 1)], relic.Changes);
    }

    [Fact]
    public void Preview_OfAPieceThatOnlyReadiesARelic_LeavesOutItsOwnBonus()
    {
        var (state, hero) = Dressed(worn: ["ring-of-conjuring", "collar-of-conjuring"], backpack: ["cape-of-conjuring"]);

        var preview = ArtifactWearPreview.Of(state, hero, "cape-of-conjuring");

        Assert.Equal([new StatChange(HeroStat.SpellPower, 1)], preview.Changes);
        Assert.Equal("Ring of the Magi can be assembled", preview.Describe(state.Artifacts));
    }

    [Fact]
    public void Preview_OfAnotherPiece_NamesTheSetItBreaks_AndTheMovementLost()
    {
        var (state, hero) = Dressed(worn: ["pilgrims-boots", "weathered-cloak", "hearth-charm"]);
        hero.Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 10));
        var basePoints = MovementAllowance.BaseForSlowestSpeed(MovementAllowance.SlowestMapSpeed(hero, state.Creatures));

        var preview = ArtifactWearPreview.Of(state, hero, "boots-of-the-wheel-runner");

        Assert.Equal(new ArtifactId("pilgrims-boots"), preview.TakesOff);
        Assert.Equal(["Pilgrim's Road"], preview.SetsBroken);
        Assert.Equal(
            (basePoints * 120 / 100) - (basePoints * 130 / 100), // +20 % for the runner's boots, −10 % for the pilgrim's and −20 % for the set
            preview.Changes.Single(c => c.Stat == HeroStat.Movement).Change);
    }

    // The backpack's order ------------------------------------------------------------------------------------------

    private static readonly ArtifactId[] Backpack = ["iron-band", "ring-of-the-magi", "pilgrims-boots", "scholars-cap", "helm-of-chaos"];

    [Fact]
    public void TheBackpacksView_SortsBySlotTierValueOrNewest_AndNeverChangesTheBackpack()
    {
        var (state, hero) = Dressed(backpack: Backpack);
        var catalog = state.Artifacts;

        Assert.Equal([4, 3, 1, 0, 2], ArtifactOrder.Of(catalog, hero.Artifacts.Backpack, BackpackSort.Slot)); // head (minor first), ring (relic first), boots
        var tier = ArtifactOrder.Of(catalog, hero.Artifacts.Backpack, BackpackSort.Tier);
        Assert.Equal([1, 2, 4, 0, 3], tier); // relic, set piece, minor, then two treasures by value
        var values = ArtifactOrder.Of(catalog, hero.Artifacts.Backpack, BackpackSort.Value).Select(i => ArtifactValue.Of(catalog, catalog.Get(Backpack[i]))).ToList();
        Assert.Equal(values.OrderDescending(), values);
        Assert.Equal([4, 3, 2, 1, 0], ArtifactOrder.Of(catalog, hero.Artifacts.Backpack, BackpackSort.Newest));
        Assert.Equal([1, 0], ArtifactOrder.Of(catalog, hero.Artifacts.Backpack, BackpackSort.Slot, ArtifactSlot.Ring));
        Assert.Equal(Backpack, hero.Artifacts.Backpack);
    }

    [Fact]
    public void TwoOfAKind_KeepTheirBackpackOrder()
    {
        var catalog = ArtifactCatalog.Default;
        ArtifactId[] backpack = ["iron-band", "scholars-cap", "iron-band"];
        Assert.Equal([1, 0, 2], ArtifactOrder.Of(catalog, backpack, BackpackSort.Slot));
    }

    // Rarity --------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("iron-band", ArtifactRarity.Treasure)]
    [InlineData("helm-of-chaos", ArtifactRarity.Minor)]
    [InlineData("dawn-banner", ArtifactRarity.Major)]
    [InlineData("gilded-hourglass", ArtifactRarity.Relic)]
    [InlineData("ring-of-the-magi", ArtifactRarity.Relic)] // an assembled relic
    [InlineData("grail", ArtifactRarity.Relic)]
    [InlineData("pilgrims-boots", ArtifactRarity.SetPiece)] // a minor piece
    [InlineData("hearth-charm", ArtifactRarity.SetPiece)] // a treasure piece
    [InlineData("spell-scroll-2", ArtifactRarity.Minor)] // a scroll takes its tier's
    public void EachArtifact_HasItsRarity(string artifact, ArtifactRarity rarity) =>
        Assert.Equal(rarity, ArtifactRarities.Of(ArtifactCatalog.Default, artifact));

    [Fact]
    public void TheBuiltInCatalog_HasEveryRarity_AndAnInscribedScrollIsItsBlanks()
    {
        var catalog = ArtifactCatalog.Default;
        Assert.Equal(Enum.GetValues<ArtifactRarity>(), catalog.All.Select(ArtifactRarities.Of).Distinct().Order());
        var spell = catalog.ScrollSpells(1)[0];
        Assert.Equal(ArtifactRarity.Treasure, ArtifactRarities.Of(catalog, ArtifactCatalog.WithSpell("spell-scroll-1", spell)));
    }
}
