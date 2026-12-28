using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Tests.Domain;

public class ShrineEditorTests
{
    [Fact]
    public void RandomSchoolEntriesStaySeparateFromTheBrushForFixedSchoolsAndWarcries()
    {
        var catalog = new BrowserCatalog(MapObjectCatalog.Default, CreatureCatalog.Default, ArtifactCatalog.Default);
        foreach (var level in Enumerable.Range(1, ShrineRules.Levels))
        {
            var random = Assert.Single(catalog.Search($"random school shrine {level}"));
            Assert.Equal(BuiltInMapObjects.ShrineId(level), random.Id);
            Assert.Same(random, Assert.Single(catalog.VariantsOf(random)));
            var light = Assert.Single(catalog.Search($"light shrine {level}"));
            Assert.Equal(BuiltInMapObjects.ShrineId(level, TownIds.Haven), light.Id);
            Assert.Equal(BuiltInSkills.Schools.Keys.Select(s => BuiltInMapObjects.ShrineId(level, s)).Order(),
                catalog.VariantsOf(light).Select(v => v.Id).Order());
            var warcry = Assert.Single(catalog.Search($"warcry level {level}"));
            Assert.Equal(BuiltInMapObjects.WarcrySiteId(level), warcry.Id);
            Assert.Same(warcry, Assert.Single(catalog.VariantsOf(warcry)));
        }
    }

    [Fact]
    public void FixedSchoolsRejectOtherSchoolsAndRandomShrinesAcceptEitherUndoably()
    {
        var editor = TestEditor.Blank();
        Assert.Equal(EditResult.Ok, editor.Objects.Place(BuiltInMapObjects.ShrineId(2, TownIds.Haven), new(2, 2), out var light));
        Assert.Equal(EditResult.Ok, editor.Objects.Place(BuiltInMapObjects.ShrineId(2), new(6, 2), out var random));
        var spells = ShrineRules.Candidates(editor.Scenario.Spells, 2).ToList();
        var lightSpell = spells.First(s => s.School == TownIds.Haven).Id;
        var otherSpell = spells.First(s => s.School != TownIds.Haven).Id;
        Assert.Equal(EditResult.Ok, editor.Contents.SetShrineSpell(light, lightSpell));
        Assert.Equal(EditResult.InvalidValue, editor.Contents.SetShrineSpell(light, otherSpell));
        Assert.Equal(lightSpell, Assert.IsType<Shrine>(editor.Scenario.FindObject(light)).Spell);

        var shrine = Assert.IsType<Shrine>(editor.Scenario.FindObject(random));
        Assert.Equal(EditResult.Ok, editor.Contents.SetShrineSpell(random, lightSpell));
        Assert.Equal(EditResult.Ok, editor.Contents.SetShrineSpell(random, otherSpell));
        Assert.Equal(EditResult.Ok, editor.Contents.SetShrineSpell(random, null));
        Assert.Null(shrine.Spell);
        editor.Undo();
        Assert.Equal(otherSpell, shrine.Spell);
        editor.Undo();
        Assert.Equal(lightSpell, shrine.Spell);
    }

    [Fact]
    public void WarcrySitesHaveNoEditableSpellAndShowTheWholeLesson()
    {
        var editor = TestEditor.Blank();
        Assert.Equal(EditResult.Ok, editor.Objects.Place(BuiltInMapObjects.WarcrySiteId(2), new(2, 2), out var id));
        var site = Assert.IsType<Shrine>(editor.Scenario.FindObject(id));
        var spell = ShrineRules.Candidates(editor.Scenario.Spells, 2).First();
        Assert.Empty(ShrineRules.Candidates(editor.Scenario.Spells, site.Definition));
        Assert.Equal(EditResult.InvalidTarget, editor.Contents.SetShrineSpell(id, spell.Id));
        Assert.Equal(EditResult.InvalidTarget, editor.Contents.SetShrineSpell(id, null));
        Assert.Null(site.Spell);
        var description = Assert.Single(AdventureIntel.Contents(editor.Scenario, site, bankRewards: false));
        Assert.Contains("Rally", description);
        Assert.Contains("Intimidate", description);
        Assert.DoesNotContain("Terror", description);
    }
}
