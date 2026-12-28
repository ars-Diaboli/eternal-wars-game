using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class ShrineSchoolTests
{
    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 5)]
    [InlineData(3, 4)]
    public void EachSchoolDrawsOnlyFromItsLevelAndHonoursMapBans(int level, int expected)
    {
        var spells = SpellCatalog.Default;
        var catalog = MapObjectCatalog.Default;
        var any = catalog.Get(BuiltInMapObjects.ShrineId(level));
        Assert.Null(ShrineRules.School(any));
        var random = new GameRandom(23);
        foreach (var school in BuiltInSkills.Schools.Keys)
        {
            var site = catalog.Get(BuiltInMapObjects.ShrineId(level, school));
            Assert.Equal(any.Footprint, site.Footprint);
            Assert.Equal(school, ShrineRules.School(site));
            var options = ShrineRules.Candidates(spells, site).ToList();
            Assert.Equal(expected, options.Count);
            Assert.All(options, spell => Assert.Equal((school, level), (spell.School, spell.Level)));
            var bans = new MapBans { Spells = [.. options.Skip(1).Select(s => s.Id.Value)] };
            Assert.Equal(options[0].Id, ShrineRules.Roll(random, spells, site, bans));
            var all = new MapBans { Spells = [.. options.Select(s => s.Id.Value)] };
            Assert.Contains(ShrineRules.Roll(random, spells, site, all)!.Value, options.Select(s => s.Id));
        }
    }

    [Fact]
    public void RandomSchoolPreservesTheOriginalDrawAndWarcrySitesTakeNoDraw()
    {
        var spells = SpellCatalog.Default;
        var expected = new GameRandom(37);
        var actual = new GameRandom(37);
        for (var level = 1; level <= ShrineRules.Levels; level++)
        {
            var any = MapObjectCatalog.Default.Get(BuiltInMapObjects.ShrineId(level));
            var calls = MapObjectCatalog.Default.Get(BuiltInMapObjects.WarcrySiteId(level));
            Assert.Equal(any.Footprint, calls.Footprint);
            Assert.Empty(ShrineRules.Candidates(spells, calls));
            Assert.Null(ShrineRules.Roll(actual, spells, calls));
            Assert.Equal(ShrineRules.Roll(expected, spells, level), ShrineRules.Roll(actual, spells, any));
            Assert.Equal(expected.State, actual.State);
        }
    }

    [Fact]
    public void MapRoundTripKeepsTheSchoolAndFixedSpellAndResolvesOpenSitesAtStart()
    {
        var state = Create(".............", ".............", "...A.........", "............B");
        var fixedSite = Add<Shrine>(state, BuiltInMapObjects.ShrineId(2, TownIds.Academy), 2, 0);
        fixedSite.Spell = ShrineRules.Candidates(state.Spells, fixedSite.Definition).First().Id;
        var open = Add<Shrine>(state, BuiltInMapObjects.ShrineId(3, TownIds.Dungeon), 6, 0);
        var calls = Add<Shrine>(state, BuiltInMapObjects.WarcrySiteId(1), 10, 0);

        var restored = TestFormat.Load(MapSerializer.Serialize(MapConverter.ToDocument(state)));
        var loaded = Assert.IsType<Shrine>(restored.FindObject(open.Id));
        Assert.Equal(open.Definition.Id, loaded.Definition.Id);
        Assert.Null(loaded.Spell);
        Start(restored);
        Assert.Equal(fixedSite.Spell, Assert.IsType<Shrine>(restored.FindObject(fixedSite.Id)).Spell);
        var spell = restored.Spells.Get(loaded.Spell!.Value);
        Assert.Equal((TownIds.Dungeon, 3), (spell.School.Value, spell.Level));
        var warcry = Assert.IsType<Shrine>(restored.FindObject(calls.Id));
        Assert.True(ShrineRules.IsWarcry(warcry.Definition));
        Assert.Null(warcry.Spell);
    }

    [Theory]
    [InlineData(true, SkillLevel.Advanced, true)]
    [InlineData(true, SkillLevel.Basic, false)]
    [InlineData(false, SkillLevel.Expert, false)]
    public void SchoolShrinesStillRequireABookAndTheCorrectMagicSkill(bool book, SkillLevel magic, bool learns)
    {
        var state = Create(".............", ".............", "...A.........", "............B");
        var site = AddAtEntrance<Shrine>(state, BuiltInMapObjects.ShrineId(2, TownIds.Haven), 3, 1);
        var hero = state.GetHero(A);
        hero.HasSpellBook = book;
        hero.Skills.Set(MagicRules.MagicSkill(TownIds.Haven), magic);
        hero.Skills.Set(MagicRules.MagicSkill(TownIds.Sylvan), SkillLevel.Expert);
        var session = Start(state);
        var before = state.Random.State;
        var spell = site.Spell!.Value;
        session.Visit(A, site);
        session.Revisit(A);
        Assert.Equal(learns, hero.Spells.ContainsKey(spell));
        Assert.Equal(spell, site.Spell);
        Assert.Equal(before, state.Random.State);
    }

    [Theory]
    [InlineData("shrine.1.necropolis")]
    [InlineData("shrine.1.warcry")]
    public void MapLoaderRejectsWrongSchoolAndSpellsOnWarcrySites(string id)
    {
        var state = Create("...........", "...........", "...A......B");
        Add<Shrine>(state, id, 2, 0).Spell = "light.bless";
        Assert.Throws<FormatException>(() => MapConverter.ToGameState(MapConverter.ToDocument(state)));
    }

    [Theory]
    [InlineData(1, SkillLevel.Expert, 1)]
    [InlineData(2, SkillLevel.None, 0)]
    [InlineData(3, SkillLevel.Advanced, 2)]
    [InlineData(3, SkillLevel.Expert, 3)]
    public void FieldLessonsAreCumulativeWithoutABookAndSkillLimitsBattleUse(int level, SkillLevel skill, int usable)
    {
        var state = Create(".............", ".............", "...A.........", "............B");
        var site = AddAtEntrance<Shrine>(state, BuiltInMapObjects.WarcrySiteId(level), 3, 1);
        var hero = state.GetHero(A);
        hero.HasSpellBook = false;
        hero.Skills.Set(BuiltInSkills.Warcry, skill);
        var session = Start(state);
        var learned = new List<WarcriesLearned>();
        var empty = new List<MapObjectFoundEmpty>();
        session.Events.Subscribe<WarcriesLearned>(e =>
        {
            Assert.Equal(e.Level, hero.WarcriesLearned);
            learned.Add(e);
        });
        session.Events.Subscribe<MapObjectFoundEmpty>(empty.Add);

        session.Visit(A, site);
        Assert.Equal(level, hero.WarcriesLearned);
        Assert.Equal(Enum.GetValues<Warcry>().Take(usable), PrimalFury.KnownBy(hero));
        session.Revisit(A);
        Assert.Equal(new WarcriesLearned(A, site.Id, level), Assert.Single(learned));
        Assert.Single(empty);
    }

    [Theory]
    [InlineData(SkillLevel.None, 0, 0)]
    [InlineData(SkillLevel.Basic, 1, 0)]
    [InlineData(SkillLevel.Advanced, 1, 1)]
    [InlineData(SkillLevel.Expert, 0, 3)]
    public void AiValuesOnlyNewCallsItCanUse(SkillLevel skill, int learned, int gain)
    {
        var state = Create(".............", ".............", "...A.........", "............B");
        var site = AddAtEntrance<Shrine>(state, BuiltInMapObjects.WarcrySiteId(3), 3, 1);
        var hero = state.GetHero(A);
        hero.Skills.Set(BuiltInSkills.Warcry, skill);
        hero.WarcriesLearned = learned;
        var ai = new AiContext(Start(state), AiWeights.Default, controlHumanSlots: true);
        var scan = new TargetScan(new TargetValuer(ai, new ThreatMap(ai)), ai, hero);
        var target = AiTargetValuers.For(site.Kind)!.Value(scan, site, site.VisitPosition);
        Assert.Equal(gain * AiWeights.Default.ShrineLevelValue, target?.Value ?? 0);
    }
}
