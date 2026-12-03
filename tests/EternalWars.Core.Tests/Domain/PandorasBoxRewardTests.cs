using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// A Pandora's Box grants mana, morale and luck and skills as the map event actions do (ADR-100): the same rules, the mana cap of twice the
/// pool included, so the same hero ends the same either way.
/// </summary>
public class PandorasBoxRewardTests
{
    [Theory]
    [InlineData(0, 5, 5)] // an empty pool: all of it
    [InlineData(1, 5, 5)] // a full pool: above it
    [InlineData(2, 100, 3)] // near the cap: up to twice the pool
    [InlineData(1, 1000, -1)] // far above: twice the pool
    [InlineData(3, 7, 0)] // at the cap already: nothing, and nothing published
    public void Mana_RisesToTwiceThePoolAtMost_AsAMapEventGivesIt(int start, int given, int gained)
    {
        void Start(Hero hero) => hero.Mana = start switch { 0 => 0, 1 => hero.MaxMana, 2 => (2 * hero.MaxMana) - 3, _ => 2 * hero.MaxMana };
        var (box, boxRestored) = OpenBox(new BoxContents { Mana = given }, Start);
        var (cell, cellRestored) = RunEvent(new ManaAction(new NumberExpr(given)), Start);

        Assert.Equal(cell.Mana, box.Mana);
        Assert.Equal(cellRestored, boxRestored);
        Assert.Equal(gained == 0 ? 0 : 1, boxRestored.Count);
        Assert.Equal(gained == -1 ? 2 * box.MaxMana : start switch { 0 => 0, 1 => box.MaxMana, 2 => (2 * box.MaxMana) - 3, _ => 2 * box.MaxMana } + gained, box.Mana);
    }

    [Fact]
    public void MoraleAndLuck_LastUntilTheNextBattle_AsAMapEventGivesThem()
    {
        var (box, _) = OpenBox(new BoxContents { Morale = 2, Luck = 1 });
        var (cell, _) = RunEvent(new MoraleAction(2, 1));

        Assert.Equal(Kept(cell), Kept(box));
        Assert.Equal([(HeroStatusKind.Morale, 2, StatusExpiry.NextBattle), (HeroStatusKind.Luck, 1, StatusExpiry.NextBattle)], Kept(box));

        static List<(HeroStatusKind, int, StatusExpiry)> Kept(Hero hero) => [.. hero.Statuses.Select(s => (s.Kind, s.Value, s.Expires))];
    }

    [Fact]
    public void ASkill_IsRaisedOnlyUpwards_AndOnlyWhenTheHeroHasRoomForIt_AsAMapEventRaisesIt()
    {
        var (raised, _) = OpenBox(new BoxContents { Skills = new Dictionary<SkillId, SkillLevel> { [BuiltInSkills.Logistics] = SkillLevel.Advanced } });
        var (cellRaised, _) = RunEvent(new SkillAction(BuiltInSkills.Logistics, SkillLevel.Advanced));
        Assert.Equal(SkillLevel.Advanced, raised.Skills.Level(BuiltInSkills.Logistics));
        Assert.Equal(cellRaised.Skills.Level(BuiltInSkills.Logistics), raised.Skills.Level(BuiltInSkills.Logistics));

        void Expert(Hero hero) => hero.Skills.Set(BuiltInSkills.Logistics, SkillLevel.Expert);
        var (kept, _) = OpenBox(new BoxContents { Skills = new Dictionary<SkillId, SkillLevel> { [BuiltInSkills.Logistics] = SkillLevel.Basic } }, Expert);
        var (cellKept, _) = RunEvent(new SkillAction(BuiltInSkills.Logistics, SkillLevel.Basic), Expert);
        Assert.Equal(SkillLevel.Expert, kept.Skills.Level(BuiltInSkills.Logistics));
        Assert.Equal(cellKept.Skills.Level(BuiltInSkills.Logistics), kept.Skills.Level(BuiltInSkills.Logistics));

        void Full(Hero hero)
        {
            foreach (var group in BuiltInSkills.All.Where(s => s.Group != BuiltInSkills.Get(BuiltInSkills.Logistics).Group).GroupBy(s => s.Group).Take(HeroSkills.MaxGroups))
            {
                hero.Skills.Set(group.First().Id, SkillLevel.Basic);
            }
        }

        var (full, _) = OpenBox(new BoxContents { Skills = new Dictionary<SkillId, SkillLevel> { [BuiltInSkills.Logistics] = SkillLevel.Basic } }, Full);
        var (cellFull, _) = RunEvent(new SkillAction(BuiltInSkills.Logistics, SkillLevel.Basic), Full);
        Assert.Equal(SkillLevel.None, full.Skills.Level(BuiltInSkills.Logistics));
        Assert.Equal(cellFull.Skills.Level(BuiltInSkills.Logistics), full.Skills.Level(BuiltInSkills.Logistics));
    }

    /// <summary>Hero A opens a box at (3, 1), right above it; the hero and the mana it was told of.</summary>
    private static (Hero Hero, List<HeroManaRestored> Restored) OpenBox(BoxContents contents, Action<Hero>? setup = null)
    {
        var state = Create(".........", ".........", "...A.....", ".........", "........B");
        var box = Add<PandorasBox>(state, BuiltInMapObjects.PandorasBox, 3, 1);
        box.Contents = contents;
        setup?.Invoke(state.GetHero(A));
        var session = Start(state);
        var restored = new List<HeroManaRestored>();
        session.Events.Subscribe<HeroManaRestored>(restored.Add);

        session.Step(A, Direction.North);
        session.Execute(new AnswerPandorasBoxCommand(Blue, Open: true)).ThrowIfRejected();

        Assert.Null(session.State.FindObject(box.Id));
        return (session.State.GetHero(A), restored);
    }

    /// <summary>Hero A steps on an event cell right above it that runs <paramref name="action"/>; the hero and the mana it was told of.</summary>
    private static (Hero Hero, List<HeroManaRestored> Restored) RunEvent(EventAction action, Action<Hero>? setup = null)
    {
        var state = Create(".........", ".........", "...A.....", ".........", "........B");
        state.Setup.SetMapEvents(new MapEventSet
        {
            Events = [new MapEventDefinition("cell", MapEventKind.Hero, [action])],
            Cells = [new EventCell(3, 1, 0, "cell")],
        });
        setup?.Invoke(state.GetHero(A));
        var session = Start(state);
        var restored = new List<HeroManaRestored>();
        session.Events.Subscribe<HeroManaRestored>(restored.Add);

        session.Step(A, Direction.North);

        Assert.Equal(new MapPosition(3, 1), session.State.GetHero(A).Position);
        return (session.State.GetHero(A), restored);
    }
}
