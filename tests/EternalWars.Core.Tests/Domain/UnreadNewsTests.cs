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
    public void AScreenThatShowsEveryonesView_ShowsAllNews()
    {
        var news = new UnreadNews();

        Assert.True(news.Tell("Blue: Orrin was defeated.", [Blue], null));
        Assert.Null(news.Take(null));
    }
}
