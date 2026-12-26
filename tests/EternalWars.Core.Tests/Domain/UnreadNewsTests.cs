using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Presentation;
using Xunit;

namespace EternalWars.Core.Tests.Domain;

public class UnreadNewsTests
{
    private static readonly PlayerId Blue = new(0);
    private static readonly PlayerId Red = new(1);
    private static readonly PlayerId Green = new(2);

    [Fact]
    public void NewsForThePlayerAtTheScreen_ShowsAtOnce_AndNotAgain()
    {
        var news = new UnreadNews();

        Assert.True(news.Tell("Blue: Orrin was defeated.", [Blue], Blue));
        Assert.Null(news.Take(Red));
        Assert.Null(news.Take(Blue));
    }

    [Fact]
    public void AnotherPlayersNews_IsNotShown_AndWaitsPastTheNextPlayer()
    {
        var news = new UnreadNews();

        Assert.False(news.Tell("Blue lost Castlebridge to Teal.", [Blue], Red));
        Assert.Null(news.Take(Green));
        Assert.Equal("Blue lost Castlebridge to Teal.", news.Take(Blue));
        Assert.Null(news.Take(Blue));
    }

    [Fact]
    public void NewsForEveryone_ReachesEachPlayerOnce()
    {
        var news = new UnreadNews();

        Assert.True(news.Tell("Teal is defeated.", [Blue, Red, Green], Red));
        Assert.Equal("Teal is defeated.", news.Take(Green));
        Assert.Equal("Teal is defeated.", news.Take(Blue));
        Assert.Null(news.Take(Red));
    }

    [Fact]
    public void ALaterLine_ReplacesTheOneThatWaited()
    {
        var news = new UnreadNews();
        news.Tell("Blue lost Castlebridge to Red.", [Blue, Red], Red);
        news.Tell("Blue lost its last town.", [Blue, Red], Red);

        Assert.Equal("Blue lost its last town.", news.Take(Blue));
    }

    [Fact]
    public void WhatAVisitBrought_ComesBehindNewsStillOnTheBar()
    {
        var news = new UnreadNews();
        news.Tell("Blue lost Castlebridge to Teal.", [Blue], Blue);

        // A new turn starts: the town's gift comes while the news is still there; later the bar has another message.
        Assert.Equal("Blue lost Castlebridge to Teal. Orrin visits the Stables.",
            news.TellVisit("Orrin visits the Stables.", Blue, Blue, "Blue lost Castlebridge to Teal."));
        Assert.Equal("Orrin collects 5 ore.", news.TellVisit("Orrin collects 5 ore.", Blue, Blue, "Arrived (4 steps)."));
    }

    [Fact]
    public void WhatAVisitBrought_WaitsForItsPlayer_BehindTheirNews()
    {
        var news = new UnreadNews();
        news.Tell("Red lost Castlebridge to Teal.", [Red], Blue);

        Assert.Null(news.TellVisit("Mara visits the Stables.", Red, Blue, ""));
        Assert.Null(news.TellVisit("Kit visits the Stables.", Green, Blue, ""));

        Assert.Equal("Red lost Castlebridge to Teal. Mara visits the Stables.", news.Take(Red));
        Assert.Equal("Kit visits the Stables.", news.Take(Green));
        Assert.Null(news.Take(Red));
    }

    [Fact]
    public void LaterNews_ReplacesTheNewsThatWaits_NotWhatAVisitBrought()
    {
        var news = new UnreadNews();
        news.TellVisit("Observatory reveals the surrounding area.", Blue, Red, "");
        news.TellVisit("Orrin visits the Stables.", Blue, Red, "");
        news.TellVisit("Orrin visits the Stables.", Blue, Red, "");
        news.Tell("Blue lost Castlebridge to Red.", [Blue, Red], Red);
        news.Tell("Blue lost its last town.", [Blue, Red], Red);

        Assert.Equal("Blue lost its last town. Observatory reveals the surrounding area. Orrin visits the Stables.", news.Take(Blue));
        Assert.Null(news.Take(Blue));
    }

    [Fact]
    public void WhatAVisitBrought_ComesBehindNewsThatWaitedForThePlayer()
    {
        var news = new UnreadNews();
        news.Tell("Blue lost Castlebridge to Teal.", [Blue], Red);

        // Blue takes the screen and reads it, then the gift of the turn's start comes.
        var taken = news.Take(Blue)!;
        Assert.Equal("Blue lost Castlebridge to Teal. Orrin visits the Stables.", news.TellVisit("Orrin visits the Stables.", Blue, Blue, taken));
    }

    [Fact]
    public void AScreenThatShowsEveryonesView_ShowsAllNews()
    {
        var news = new UnreadNews();

        Assert.True(news.Tell("Blue: Orrin was defeated.", [Blue], null));
        Assert.Null(news.Take(null));
    }
}
