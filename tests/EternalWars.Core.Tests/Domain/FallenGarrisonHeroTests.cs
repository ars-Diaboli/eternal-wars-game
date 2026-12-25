using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class FallenGarrisonHeroTests
{
    private static readonly MapObjectId Castlebridge = new(1);
    private static readonly MapObjectId Dawnford = new(2);

    private static HeroDefeated Beaten(MapObjectId? town) => new(A, Blue, "Alpha", Retreated: false, town);

    private static ObjectOwnerChanged Taken(MapObjectId town, PlayerId from) => new(town, MapObjectKind.Town, from, Red);

    [Fact]
    public void AGarrisonHero_IsNamedOnce_WithTheTownThatFellWithIt()
    {
        var fallen = new FallenGarrisonHero();
        fallen.Note(Beaten(Castlebridge));

        Assert.Null(fallen.FellWith(Taken(Dawnford, Blue)));
        Assert.Equal("Alpha", fallen.FellWith(Taken(Castlebridge, Blue)));
        Assert.Null(fallen.FellWith(Taken(Castlebridge, Blue))); // lost again later, without a hero in it
    }

    [Fact]
    public void AHeroBeatenOnTheMap_AndATownTakenFromAnotherPlayer_AreNewsOfTheirOwn()
    {
        var fallen = new FallenGarrisonHero();
        fallen.Note(Beaten(town: null));
        Assert.Null(fallen.FellWith(Taken(Castlebridge, Blue)));

        fallen.Note(Beaten(Castlebridge));
        Assert.Null(fallen.FellWith(Taken(Castlebridge, new PlayerId(2)))); // it had changed hands unseen
    }

    [Fact]
    public void AHeroWhoseTownWasNeverToldOf_IsForgottenWhenATurnStarts()
    {
        var fallen = new FallenGarrisonHero();
        fallen.Note(Beaten(Castlebridge));

        fallen.Forget();

        Assert.Null(fallen.FellWith(Taken(Castlebridge, Blue)));
    }
}
