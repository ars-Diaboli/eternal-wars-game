using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

/// <summary>The generator's new object families (ADR-419, RMG-19): map dwellings, spell boxes, Seer's Huts and signs.</summary>
public class ObjectFamilyTests
{
    /// <summary>Enough maps that every family turns up: three templates, several seeds each.</summary>
    private static readonly Lazy<List<(MapTemplate Template, GeneratedMap Map)>> Maps = new(() =>
    [
        .. new[] { ("duel", 96), ("ffa-4", 96), ("mirror-duel", 96) }
            .SelectMany(t => Enumerable.Range(1, 6).Select(seed => (BuiltInTemplates.Find(t.Item1)!, t.Item2, (ulong)seed)))
            .Select(t => (t.Item1, MapGenerator.Generate(t.Item1, t.Item2, t.Item3))),
    ]);

    private static GeneratedPile PileOf(GeneratedMap map, MapObject item) => map.Piles.Single(p => p.Objects.Contains(item.Id));

    private static MapObject Get(GeneratedMap map, MapObjectId id) => map.Objects.Single(o => o.Id == id);

    [Fact]
    public void MapDwellings_AreWorthTheirWeekOfCreatures_TwoOfATierAZoneAtMost_AndGuardedByTheirOwnCreature()
    {
        var creatures = CreatureCatalog.Default;
        var dwellings = Maps.Value.SelectMany(m => m.Map.Objects.OfType<CreatureDwelling>().Select(d => (m.Map, Dwelling: d))).ToList();
        Assert.NotEmpty(dwellings);
        foreach (var (map, dwelling) in dwellings)
        {
            var creature = creatures.Get(dwelling.Creature);
            var pile = PileOf(map, dwelling);
            var worth = TreasurePlacer.DwellingValue(creature);
            Assert.Equal([dwelling.Id], pile.Objects);
            Assert.InRange(worth, (pile.Value + 1) / 2, pile.Value);
            Assert.Equal(worth, map.TreasureValues[dwelling.Id]);
            Assert.False(creatures.IsUpgrade(creature.Id));
            Assert.Equal(FootprintCell.Adjacent, map.CellAt(dwelling.VisitPosition));
            Assert.All(dwelling.OccupiedCells(), cell => Assert.Equal(cell.Cell, map.CellAt(cell.Position)));
            if (DwellingGuards.Count(creature.Tier) is not null)
            {
                Assert.Null(pile.Guard); // tiers 3-5 fight for themselves (ADR-068)
            }
            else if (pile.Guard is { } guard)
            {
                Assert.Equal(creature.Id, ((MonsterGuard)Get(map, guard)).Creature);
            }
        }

        Assert.All(dwellings.GroupBy(d => (d.Map, map: d.Map.Layout.ZoneAt(d.Dwelling.VisitPosition.X, d.Dwelling.VisitPosition.Y, d.Dwelling.VisitPosition.Level),
            creatures.Get(d.Dwelling.Creature).Tier)), g => Assert.True(g.Count() <= TreasurePlacer.DwellingsPerTier));
    }

    [Fact]
    public void SpellBoxes_TeachSpellsOfOneLevel_AsManyAsTheValueBuys()
    {
        var artifacts = ArtifactCatalog.Default;
        var boxes = Maps.Value.SelectMany(m => m.Map.Objects.OfType<PandorasBox>().Where(b => b.Event is not null).Select(b => (m.Map, Box: b))).ToList();
        Assert.NotEmpty(boxes);
        foreach (var (map, box) in boxes)
        {
            Assert.True(box.Contents.IsEmpty);
            var definition = Assert.Single(map.Events, e => e.Name == box.Event);
            Assert.Equal(TreasurePlacer.BoxEventName(box.Id), definition.Name);
            Assert.Equal(MapEventKind.Hero, definition.Kind);
            var spells = definition.Actions.Cast<SpellAction>().Select(a => a.Spell).ToList();
            Assert.InRange(spells.Count, 1, TreasurePlacer.MaxBoxSpells);
            Assert.Equal(spells.Count, spells.Distinct().Count());
            var level = Assert.Single(spells.Select(s => artifacts.Spells.Get(s).Level).Distinct());
            var value = PileOf(map, box).Value;
            Assert.True(spells.Count * TreasurePlacer.BoxSpellValue(level) <= value, $"{spells.Count} spells of level {level} in a box of {value}");
        }
    }

    [Fact]
    public void ASeersHut_AsksForAnArtifactPlacedGuardedInAnotherZone_OneHutAZoneAtMost()
    {
        var artifacts = ArtifactCatalog.Default;
        // Huts are rare in the shipped bands: a band of rich piles in every zone makes enough of them.
        var rich = new[] { "duel", "ffa-4", "mirror-duel" }.Select(k => BuiltInTemplates.Find(k)!)
            .Select(t => t with { Zones = [.. t.Zones.Select(z => z with { Treasure = [.. z.Treasure, new TreasureBand(3000, 9000, Density: 4)] })] });
        var maps = rich.SelectMany(t => Enumerable.Range(1, 3).Select(seed => (Template: t, Map: MapGenerator.Generate(t, 96, (ulong)seed)))).ToList();
        var huts = maps.SelectMany(m => m.Map.Objects.OfType<QuestSite>().Select(h => (m.Template, m.Map, Hut: h))).ToList();
        Assert.True(huts.Count >= 3, $"{huts.Count} huts");
        var elsewhere = 0;
        foreach (var (template, map, hut) in huts)
        {
            var pile = PileOf(map, hut);
            Assert.Null(pile.Guard);
            Assert.True(pile.Value >= TreasurePlacer.SeerHutThreshold);
            var quest = Assert.Single(map.Events, e => e.Name == hut.Quest);
            Assert.Equal(TreasurePlacer.QuestName(hut.Id), quest.Name);
            Assert.Equal(MapEventKind.Quest, quest.Kind);
            var stage = Assert.Single(quest.Stages);
            var reward = stage.Actions[^1];
            var amount = reward switch
            {
                ResourceAction { Resource: EternalWars.Core.Domain.Economy.ResourceType.Gold, Amount: NumberExpr gold } => gold.Value,
                ExperienceAction { Amount: NumberExpr experience } => experience.Value * 5 / 4,
                _ => throw new InvalidOperationException($"{reward} is no reward."),
            };
            Assert.InRange(amount, pile.Value - 500, pile.Value + 500);

            if (stage.Actions.OfType<ArtifactAction>().SingleOrDefault() is { Take: true } asked)
            {
                Assert.Equal(ArtifactTier.Minor, artifacts.Get(asked.Artifact).Tier);
                // A pile of the artifact alone, worth the artifact's value, guarded by it (mirrored huts ask for the same artifact, each placed once).
                var items = map.Piles.Where(q => q.Objects.Count == 1 && Get(map, q.Objects[0]) is ArtifactPickup p && p.Artifact == asked.Artifact
                                                 && q.Value == TreasurePlacer.ArtifactValue(ArtifactTier.Minor)).ToList();
                Assert.NotEmpty(items);
                Assert.All(items, q => Assert.Equal(TreasurePlacer.GuardValue(q.Value, template.Zones[q.Zone].Monsters, false, TreasurePlacer.GuardShareMin) > 0, q.Guard is not null));
                elsewhere += items.Any(q => q.Zone != pile.Zone) ? 1 : 0; // the hut's own zone only when the other had no room
            }
        }

        Assert.True(elsewhere > 0);

        Assert.All(huts.GroupBy(h => (h.Map, h.Map.Layout.ZoneAt(h.Hut.VisitPosition.X, h.Hut.VisitPosition.Y, h.Hut.VisitPosition.Level))), g => Assert.Single(g));
    }

    [Fact]
    public void Signs_StandOneAZone_BesideAPath_WithALineOfTheTable()
    {
        var signs = Maps.Value.SelectMany(m => m.Map.Objects.OfType<SignPost>().Select(s => (m.Map, Sign: s))).ToList();
        Assert.NotEmpty(signs);
        Assert.All(signs, s =>
        {
            Assert.Contains(s.Sign.Message, SignPlacer.Lines);
            Assert.Contains(DirectionExtensions.All.Select(s.Sign.VisitPosition.Step), s.Map.Paths.Contains);
            Assert.DoesNotContain(s.Sign.Id, s.Map.TreasureValues.Keys);
        });
        Assert.All(signs.GroupBy(s => (s.Map, s.Map.Layout.ZoneAt(s.Sign.VisitPosition.X, s.Sign.VisitPosition.Y, s.Sign.VisitPosition.Level))), g => Assert.Single(g));
    }

    [Fact]
    public void AGeneratedGame_GetsTheMapsEvents_AndTheEditorFindsNoErrors()
    {
        var template = BuiltInTemplates.Find("duel")!;
        var seed = Enumerable.Range(1, 20).Select(s => (ulong)s)
            .First(s => MapGenerator.Generate(template, 96, s) is { Problems.Count: 0 } map && map.Objects.OfType<QuestSite>().Any());

        var editor = EditorMapGenerator.Generate(template, 96, seed);

        Assert.Equal(0, editor.Generation.Attempt);
        Assert.Contains(editor.Scenario.Objects, o => o is QuestSite);
        Assert.Equal(editor.Generation.Map.Events.Select(e => e.Name), editor.Scenario.MapEvents.Set.Events.Select(e => e.Name));
        Assert.DoesNotContain(editor.Issues, i => i.Severity == IssueSeverity.Error);
    }
}
