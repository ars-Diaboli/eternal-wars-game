using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The tavern (ADR-060, ADR-070): who it offers, upgrading it, hiring, and the AI hiring.</summary>
public class TavernTests
{
    private static GameState World(string townType, int tavernLevel = 1, int gold = 10_000)
    {
        var state = Create("..........", "..........", "..........", "..........", "..........", "..........", "..........", "..........", "B........A");
        var town = AddTown(state, townType, 0, 0, Blue);
        town.SetLevel(BuiltInBuildings.Tavern, tavernLevel);
        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: gold);
        return state;
    }

    private static Town TownOf(GameState state) => state.ObjectsOf<Town>().Single();

    private static IReadOnlyList<HeroDefinition> Offers(GameState state) => TavernRules.Offers(state, Blue, TownOf(state));

    private static string[] Towns(IEnumerable<HeroDefinition> heroes) => heroes.Select(h => h.Town.Value).ToArray();

    [Fact]
    public void TheRing_AdjacentAreTheNeighbours_AndOpposingTheTownAcross()
    {
        Assert.Equal(
            [TownIds.Sylvan, TownIds.Haven, TownIds.Academy, TownIds.Dungeon, TownIds.Necropolis, TownIds.Inferno],
            TavernRules.Ring);
        void Neighbours(string town, params string[] expected) => Assert.Equal(expected.Order(StringComparer.Ordinal), TavernRules.Adjacent(town).Select(t => t.Value).Order(StringComparer.Ordinal));
        Neighbours(TownIds.Sylvan, TownIds.Inferno, TownIds.Haven);
        Neighbours(TownIds.Haven, TownIds.Sylvan, TownIds.Academy);
        Neighbours(TownIds.Academy, TownIds.Haven, TownIds.Dungeon);
        Neighbours(TownIds.Dungeon, TownIds.Academy, TownIds.Necropolis);
        Neighbours(TownIds.Necropolis, TownIds.Dungeon, TownIds.Inferno);
        Neighbours(TownIds.Inferno, TownIds.Necropolis, TownIds.Sylvan);
        Assert.Equal(TownIds.Necropolis, TavernRules.Opposing(TownIds.Haven));
        Assert.Equal(TownIds.Dungeon, TavernRules.Opposing(TownIds.Sylvan));
        Assert.Equal(TownIds.Inferno, TavernRules.Opposing(TownIds.Academy));
        Assert.Empty(TavernRules.Adjacent(TownIds.Stronghold));
        Assert.Null(TavernRules.Opposing(TownIds.SwampBestiary));
        foreach (var town in TavernRules.Ring)
        {
            Assert.Equal(town, TavernRules.Opposing(TavernRules.Opposing(town)!.Value)); // across the ring both ways
            Assert.Contains(TavernRules.Opposing(town)!.Value, BuiltInSkills.Rivals[town]); // the arch-rival is a sworn enemy of the lore
        }
    }

    [Fact]
    public void ABasicTavern_OffersOneNativeAndOneAdjacentHero()
    {
        var offers = Offers(World(TownIds.Haven));

        Assert.Equal(2, offers.Count);
        Assert.Equal(TownIds.Haven, offers[0].Town);
        Assert.Contains(offers[1].Town.Value, new[] { TownIds.Sylvan, TownIds.Academy });
    }

    [Fact]
    public void TheBrotherhood_OffersTwoNativesAndTwoAdjacentHeroes()
    {
        var offers = Offers(World(TownIds.Haven, tavernLevel: 2));

        Assert.Equal(4, offers.Count);
        Assert.Equal([TownIds.Haven, TownIds.Haven], Towns(offers.Take(2)));
        Assert.All(offers.Skip(2), h => Assert.Contains(h.Town.Value, new[] { TownIds.Sylvan, TownIds.Academy })); // ADR-070
        Assert.Equal(4, offers.Select(o => o.Id).Distinct().Count());
    }

    [Theory]
    [InlineData(TownIds.Stronghold)]
    [InlineData(TownIds.SwampBestiary)]
    public void TheWildTowns_OfferNativesAndWarriorsOfOtherTowns(string town)
    {
        var basic = Offers(World(town));
        Assert.Equal(2, basic.Count);
        Assert.Equal(town, basic[0].Town);
        Assert.NotEqual(town, basic[1].Town);
        Assert.Equal(HeroClass.Warrior, basic[1].Class);

        var upgraded = Offers(World(town, tavernLevel: 2));
        Assert.Equal(4, upgraded.Count);
        Assert.All(upgraded.Take(2), h => Assert.Equal(town, h.Town));
        Assert.All(upgraded.Skip(2), h => Assert.True(h.Town != town && h.Class == HeroClass.Warrior));
    }

    [Fact]
    public void WhenARankRunsOut_TheSlotFallsThroughTheOrder()
    {
        var state = World(TownIds.Haven, tavernLevel: 2);
        var id = 100;
        foreach (var native in state.HeroRoster.All.Where(h => h.Town == TownIds.Haven))
        {
            state.AddHero(Hero.Create(new HeroId(id++), Red, new MapPosition(id % 10, 7), null, native));
        }

        var offers = Offers(state);

        Assert.Equal(4, offers.Count);
        Assert.DoesNotContain(offers, h => h.Town == TownIds.Haven); // all natives are on the map
        Assert.Contains(offers.Take(2), h => TavernRules.RankOf(TownIds.Haven, h) == 1); // the native slots took adjacent heroes
    }

    [Fact]
    public void Offers_AreTheSameWithinAWeek_AndChangeWithTheWeekAndThePlayer()
    {
        var state = World(TownIds.Haven, tavernLevel: 2);
        var first = Offers(state).Select(h => h.Id).ToList();
        Assert.Equal(first, Offers(state).Select(h => h.Id));

        var weeks = new HashSet<string> { string.Join(",", first) };
        for (var week = 1; week < 6; week++)
        {
            state.Date = new GameDate((week * 7) + 1);
            weeks.Add(string.Join(",", Offers(state).Select(h => h.Id)));
        }

        Assert.True(weeks.Count > 1);
        Assert.NotEqual(
            string.Join(",", TavernRules.PoolOrder(state, Blue, TownIds.Haven).Select(h => h.Id)),
            string.Join(",", TavernRules.PoolOrder(state, Red, TownIds.Haven).Select(h => h.Id)));
    }

    [Fact]
    public void ThePlayersTownsOfOneFaction_ShareAPool_AndOtherFactionsHaveTheirOwn()
    {
        var state = Create(Enumerable.Repeat(new string('.', 20), 9).ToArray());
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        var second = AddTown(state, TownIds.Haven, 10, 0, Blue);
        town.SetLevel(BuiltInBuildings.Tavern, 2);
        second.SetLevel(BuiltInBuildings.Tavern, 2);

        Assert.Equal(TavernRules.Offers(state, Blue, town).Select(h => h.Id), TavernRules.Offers(state, Blue, second).Select(h => h.Id));
        Assert.NotEqual(
            string.Join(",", TavernRules.PoolOrder(state, Blue, TownIds.Haven).Select(h => h.Id)),
            string.Join(",", TavernRules.PoolOrder(state, Blue, TownIds.Sylvan).Select(h => h.Id)));
    }

    [Fact]
    public void NoTavern_NoOffers()
    {
        var state = World(TownIds.Haven, tavernLevel: 0);

        Assert.Empty(Offers(state));
        Assert.Contains("no tavern", TavernRules.CheckHire(state, TownOf(state), "haven.aldric")!.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void HiringAHero_PutsItAtTheEntranceWithItsRosterStats_AndTakesTheGold()
    {
        var state = World(TownIds.Haven);
        var session = Start(state);
        var hired = new List<HeroHired>();
        session.Events.Subscribe<HeroHired>(hired.Add);
        var town = TownOf(state);
        var offer = Offers(state)[0];
        var gold = state.GetPlayer(Blue).Resources.Gold;

        var result = session.Execute(new HireHeroCommand(Blue, town.Id, offer.Id));

        Assert.True(result.IsAccepted, result.Error);
        var hero = state.Heroes.Single(h => h.Definition == offer.Id);
        Assert.Equal(town.VisitPosition, hero.Position);
        Assert.Equal(Blue, hero.Owner);
        Assert.Equal(offer.Name, hero.Name);
        Assert.Equal(offer.Attack, hero.Attack);
        Assert.Equal(TavernRules.StarterArmy(state, offer), hero.Army.Stacks.Select(s => s.Stack)); // the starter army (ADR-499)
        Assert.True(hero.MovementPoints > 0);
        Assert.Equal(gold - 2500, state.GetPlayer(Blue).Resources.Gold);
        Assert.Equal([new HeroHired(town.Id, hero.Id, offer.Id)], hired);
        Assert.DoesNotContain(Offers(state), o => o.Id == offer.Id); // it is on the map now
    }

    [Fact]
    public void TheSheetsProspect_IsTheHeroHiringBrings_AndChangesNothing()
    {
        var state = World(TownIds.Academy);
        var session = Start(state);
        var town = TownOf(state);
        var offer = Offers(state)[0];

        var prospect = TavernRules.Prospect(state, Blue, town, offer);

        Assert.DoesNotContain(state.Heroes, h => h.Definition == offer.Id); // a look only (ADR-500)
        Assert.True(session.Execute(new HireHeroCommand(Blue, town.Id, offer.Id)).IsAccepted);
        var hero = state.Heroes.Single(h => h.Definition == offer.Id);
        Assert.Equal((hero.Level, hero.Attack, hero.Defense, hero.SpellPower, hero.Knowledge), (prospect.Level, prospect.Attack, prospect.Defense, prospect.SpellPower, prospect.Knowledge));
        Assert.Equal(hero.Skills.Levels, prospect.Skills.Levels);
        Assert.Equal(hero.HasSpellBook, prospect.HasSpellBook);
        Assert.Equal(hero.Spells, prospect.Spells);
        Assert.Equal(hero.WarMachines, prospect.WarMachines);
        Assert.Equal(hero.Army.Stacks.Select(s => s.Stack), prospect.Army.Stacks.Select(s => s.Stack));
        Assert.Equal(hero.MaxMovementPoints, prospect.MaxMovementPoints);
    }

    [Fact]
    public void AReturningHerosProspect_IsTheHeroAsItWaits_TheMapsOwnArtifactsCounted()
    {
        // A map of its own artifacts: the Crown of the March is not in the built-in table.
        var crown = ArtifactTable.ParseArtifacts("id,name,slot,tier,set,effects\ncrown-of-the-march,Crown of the March,Head,Minor,,attack 7\n");
        var artifacts = new ArtifactCatalog(ArtifactCatalog.Default.All.Concat(crown), ArtifactCatalog.Default.Sets);
        var basic = World(TownIds.Haven);
        var state = new GameState(basic.Map, basic.Players, basic.Heroes, [TownOf(basic)], content: new ContentCatalogs(artifacts: artifacts));
        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 10_000);
        var session = Start(state);
        var hero = state.GetHero(A);
        hero.Definition = "haven.aldric";
        hero.Artifacts.ReplaceWith(["crown-of-the-march"], [], state.Artifacts);
        (hero.Level, hero.Experience, hero.Mana, hero.WarcriesLearned, hero.WitchHutLevel) = (3, 2000, 2, 1, 3);
        (hero.Formation, hero.MovementBonusFlat, hero.Biography) = (ArmyFormation.Tight, 100, "Came back once already.");
        hero.AddStatus(new HeroStatus("fountain", HeroStatusKind.Luck, 1, StatusExpiry.NextBattle));
        state.RemoveHero(hero);
        state.Retire(hero);

        var prospect = TavernRules.Prospect(state, Blue, TownOf(state), state.HeroRoster.Get("haven.aldric"));

        Assert.Equal(hero.TotalAttack, prospect.TotalAttack);
        Assert.Equal(hero.Attack + 7, prospect.TotalAttack);
        // Every public property but where it stands and its movement, which hiring gives it anew.
        string[] anew = [nameof(Hero.Id), nameof(Hero.Position), nameof(Hero.MovementPoints), nameof(Hero.MaxMovementPoints)];
        foreach (var property in typeof(Hero).GetProperties().Where(p => p.GetIndexParameters().Length == 0 && !anew.Contains(p.Name)))
        {
            Assert.True(Describe(property.GetValue(hero)) == Describe(property.GetValue(prospect)), $"{property.Name} differs on the tavern's card.");
        }

        Assert.True(session.Execute(new HireHeroCommand(Blue, TownOf(state).Id, "haven.aldric")).IsAccepted);
        Assert.Equal(prospect.MaxMovementPoints, state.GetHero(A).MaxMovementPoints);

        static string Describe(object? value) => value switch
        {
            null => "null",
            string text => text,
            Army army => string.Join(',', army.Slots),
            System.Collections.IEnumerable items => string.Join(',', items.Cast<object>().Select(i => i.ToString()).Order(StringComparer.Ordinal)),
            ArtifactBonuses bonus => bonus.Describe(),
            _ => value.ToString() ?? "",
        };
    }

    [Fact]
    public void AMagesProspect_HasItsSpellBookAndSpecialtySpell()
    {
        var state = World(TownIds.Academy);
        var mage = state.HeroRoster.Standard.First(h => h.Class == HeroClass.Mage && h.Specialty is { Kind: SpecialtyKind.Spell }
            && !BuiltInSkills.IsPrimalFuryTown(h.Town));

        var prospect = TavernRules.Prospect(state, Blue, TownOf(state), mage);

        Assert.True(prospect.HasSpellBook);
        Assert.Contains(mage.Specialty!.Target, prospect.Spells.Keys.Select(s => s.Value));
    }

    [Fact]
    public void EverySpellBookMage_StartsWithOneSpellOfItsOwnSchool_AndOthersWithNone()
    {
        // ADR-511: a mage of a casting town starts with its specialty spell, else the roster's level-1 spell of its school; warriors and Primal Fury mages
        // have no spell book and no spell cell.
        var state = World(TownIds.Academy);
        foreach (var definition in state.HeroRoster.All)
        {
            var hero = TavernRules.Prospect(state, Blue, TownOf(state), definition);
            if (!hero.HasSpellBook)
            {
                Assert.Null(definition.StartingSpell);
                Assert.Empty(hero.Spells);
                continue;
            }

            var spell = Assert.Single(hero.Spells).Key;
            Assert.Equal(definition.FirstSpell, spell);
            if (!definition.Campaign)
            {
                Assert.Equal(definition.Town, state.Spells.Get(spell).School); // campaign heroes copy a standard one's, whatever their town
            }

            if (definition.Specialty.Kind == SpecialtyKind.Spell)
            {
                Assert.Null(definition.StartingSpell);
            }
            else
            {
                Assert.Equal(1, state.Spells.Get(spell).Level);
            }
        }
    }

    [Fact]
    public void HiringIsRefused_WhenItCannotWork()
    {
        var state = World(TownIds.Haven, gold: 1000); // the first day's income comes on top
        var session = Start(state);
        var town = TownOf(state);
        var offer = Offers(state)[0];

        Assert.Contains("gold", session.Execute(new HireHeroCommand(Blue, town.Id, offer.Id)).Error!, StringComparison.Ordinal);

        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 10_000);
        Assert.Contains("not offered", session.Execute(new HireHeroCommand(Blue, town.Id, "sylvan.thalion")).Error!, StringComparison.Ordinal);

        var standing = Hero.Create(new HeroId(50), Blue, town.VisitPosition, null, null, new HeroSetup { Name = "Guard" });
        state.AddHero(standing);
        Assert.Contains("entrance", session.Execute(new HireHeroCommand(Blue, town.Id, offer.Id)).Error!, StringComparison.Ordinal);
        state.RemoveHero(standing);

        Assert.False(session.Execute(new HireHeroCommand(Red, town.Id, offer.Id)).IsAccepted); // not Red's town or turn
    }

    [Fact]
    public void APlayerHasAtMostEightHeroes()
    {
        var state = World(TownIds.Haven);
        for (var i = 0; i < 7; i++)
        {
            state.AddHero(Hero.Create(new HeroId(60 + i), Blue, new MapPosition(i, 7), null, null, new HeroSetup { Name = $"Extra {i}" }));
        }

        var session = Start(state); // A plus seven others = 8
        var offer = Offers(state)[0];

        Assert.Contains("at most 8", session.Execute(new HireHeroCommand(Blue, TownOf(state).Id, offer.Id)).Error!, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTavern_IsUpgradedLikeAnyBuilding_WhenTheFortStands()
    {
        var state = World(TownIds.Haven, gold: 20_000);
        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 20_000, Lumber: 10, Ore: 10);
        var session = Start(state);
        var town = TownOf(state);
        var gold = state.GetPlayer(Blue).Resources.Gold;

        Assert.True(session.Execute(new BuildCommand(Blue, town.Id, BuiltInBuildings.Tavern)).IsAccepted);

        Assert.Equal(2, town.Level(BuiltInBuildings.Tavern));
        Assert.Equal(4, Offers(state).Count);
        Assert.Equal(gold - 1000, state.GetPlayer(Blue).Resources.Gold); // the Brotherhood: 1000 gold + 5 ore (ADR-070)
        Assert.Equal(5, state.GetPlayer(Blue).Resources.Ore);
        Assert.Equal(10, state.GetPlayer(Blue).Resources.Lumber);

        var blocked = World(TownIds.Haven, tavernLevel: 1);
        TownOf(blocked).SetLevel(BuiltInBuildings.Fort, 0);
        Assert.Contains("Fort", TownRules.CheckBuild(blocked, TownOf(blocked), BuiltInBuildings.Tavern)!.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void AHeroInAGarrison_IsNotOfferedAgain()
    {
        var state = World(TownIds.Haven);
        var session = Start(state);
        var town = TownOf(state);
        var offer = Offers(state)[0];
        session.Execute(new HireHeroCommand(Blue, town.Id, offer.Id)).ThrowIfRejected();
        session.Execute(new EnterGarrisonCommand(Blue, town.Id)).ThrowIfRejected();

        Assert.Equal(offer.Id, town.GarrisonHero?.Definition);
        Assert.Contains(offer.Id, TavernRules.Taken(state, Blue));
        Assert.DoesNotContain(Offers(state), o => o.Id == offer.Id);
    }

    [Fact]
    public void AHiredHero_GetsAnIdNoOneUsedBefore()
    {
        var state = World(TownIds.Haven);
        var session = Start(state);
        var town = TownOf(state);
        var first = Offers(state)[0];
        session.Execute(new HireHeroCommand(Blue, town.Id, first.Id)).ThrowIfRejected();
        var hired = state.Heroes.Single(h => h.Definition == first.Id);
        state.RemoveHero(hired);
        state.AddHero(Hero.Create(new HeroId(hired.Id.Value + 1), Blue, new MapPosition(5, 5), null, null, new HeroSetup { Name = "Later" }));
        state.RemoveHero(state.GetHero(new HeroId(hired.Id.Value + 1)));

        Assert.Equal(hired.Id.Value + 2, state.NextHeroId().Value);
    }

    [Fact]
    public void AHiredHero_ReplaysFromTheCommandLog()
    {
        var state = World(TownIds.Haven);
        var document = MapConverter.ToDocument(state);
        var session = Start(state, revealAll: false);
        var command = new HireHeroCommand(Blue, TownOf(state).Id, Offers(state)[0].Id);
        session.Execute(command).ThrowIfRejected();

        var json = GameRecordSerializer.Serialize(GameReplay.Record(document, session));

        Assert.Equal(command, Assert.IsType<HireHeroCommand>(Assert.Single(GameRecordSerializer.Deserialize(json).Commands)));
    }

    [Fact]
    public void TheAi_HiresAHero_WhenItHasNone()
    {
        var state = Create("..........", "..........", "..........", "..........", "..........", "..........", "..........", "B.........");
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        town.SetLevel(BuiltInBuildings.Tavern, 1);
        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 5000);
        var session = Start(state);
        var ai = new AdventureAi(session, controlHumanSlots: true);

        Assert.True(ai.PlayTurn());

        Assert.Contains(session.CommandLog, c => c is HireHeroCommand);
        Assert.Single(state.HeroesOf(Blue));
        Assert.Equal(0, ai.Refused);
    }
}
