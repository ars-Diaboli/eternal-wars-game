using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class ShrinePresentationTests
{
    [Theory]
    [InlineData(1, .95f, 1.91f)]
    [InlineData(2, 2.91f, 1.91f)]
    [InlineData(3, 2.91f, 1.91f)]
    public void TheWalkInApproachIsPartOfTheModel(int level, float width, float depth)
    {
        var catalog = MapObjectCatalog.Default;
        var schools = BuiltInSkills.Schools.Keys.Select(s => BuiltInMapObjects.ShrineId(level, s)).ToList();
        foreach (var id in schools.Append(BuiltInMapObjects.ShrineId(level)).Append(BuiltInMapObjects.WarcrySiteId(level)))
        {
            var site = catalog.Get(id);
            Assert.Equal(new BuildingLayout(0, 1, 0), BuildingLayout.Fit(site, width, depth, 15));
        }

        var lights = schools.Select(id => Assert.Single(SiteLighting.For(id).ToArray())).ToList();
        Assert.Equal(6, lights.Select(light => light.Rgb).Distinct().Count());
        Assert.All(lights, light => Assert.True(light.X == 0 && light.Z < 0 && light.Motion == SiteMotion.Votive));
        var fires = SiteLighting.For(BuiltInMapObjects.WarcrySiteId(level)).ToArray();
        Assert.Equal(level == 3 ? 2 : 0, fires.Length);
        Assert.All(fires, fire => Assert.True(Math.Abs(fire.X) > .5f && fire.Z > 0 && fire.Motion == SiteMotion.Furnace));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ARememberedRandomShrineShowsItsSchoolWithoutDisclosingItsSpell(int level)
    {
        var state = Create("..........", "..........", "...A......", ".........B");
        var random = BuiltInMapObjects.ShrineId(level);
        var site = Add<Shrine>(state, random, 2, 0);
        Assert.Equal(random, KnownObject.Live(site).Definition.Id);
        Start(state);

        var school = state.Spells.Get(site.Spell!.Value).School;
        var drawn = state.ObjectCatalog.Get(BuiltInMapObjects.ShrineId(level, school));
        var memory = Assert.IsType<KnownObject>(state.Memory.Get(Blue, site.Id));
        Assert.Equal(drawn, memory.Definition);
        Assert.Equal(drawn.Name, MapCaptions.Of(memory, state.Creatures));
        Assert.Equal(site.VisitPosition, memory.VisitPosition);
        Assert.Null(Assert.IsType<Shrine>(memory.CreatePlaceholder()).Spell);
        Assert.Equal(random, site.Definition.Id);
    }
}
