using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
using EternalWars.Tools.Sim;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The digest is written straight into an incremental hash (ADR-536): for every version and states of every kind (a small game, a level-up
/// waiting, a battle being deployed, two battles of a simultaneous day, a generated map after a week of computer play) it is the SHA-256 of
/// the UTF-8 of <see cref="GameStateDigest.Describe"/>'s text, as when the text was built whole first. The writer gives each character on
/// unchanged across its buffer's edges, surrogate pairs included, and formats a line's holes as <see cref="FormattableString.Invariant"/> does.
/// </summary>
public class DigestStreamTests
{
    public static TheoryData<string> States => [.. Games.Keys];

    private static readonly Dictionary<string, Func<GameState>> Games = new()
    {
        ["small game"] = SmallGame,
        ["level-up waiting"] = LevelUpWaiting,
        ["battle deployed"] = BattleDeployed,
        ["simultaneous battles"] = SimultaneousBattles,
        ["generated map after a week"] = GeneratedWeek,
    };

    [Theory]
    [MemberData(nameof(States))]
    public void TheDigest_IsTheHashOfTheText_InEveryVersion(string name)
    {
        var state = Games[name]();

        for (var version = GameStateDigest.FirstVersion; version <= GameStateDigest.CurrentVersion; version++)
        {
            var text = GameStateDigest.Describe(state, version);
            Assert.Equal(Whole(text), GameStateDigest.Compute(state, version));
        }
    }

    [Fact]
    public void TheWriter_GivesEveryCharacterOn_AcrossItsBuffersEdges()
    {
        // Pairs and three-byte characters on every side of the first edges, a lone low surrogate inside and a lone high one at the end.
        var text = new StringBuilder();
        for (var edge = 1; edge <= 3; edge++)
        {
            text.Append('a', (edge * DigestWriter.BufferSize) - text.Length - 3 + edge).Append("\U0001F600€é\U0001F600");
        }

        text.Append('\uDC00').Append("tail").Append('\uD800');
        var whole = text.ToString();

        foreach (var piece in new[] { 1, 7, 100, DigestWriter.BufferSize + 3 })
        {
            using var hash = new DigestHash();
            using var kept = new DigestText();
            for (var at = 0; at < whole.Length; at += piece)
            {
                var part = whole.AsSpan(at, Math.Min(piece, whole.Length - at));
                hash.Append(part);
                kept.Append(part);
            }

            Assert.Equal(Whole(whole), hash.Finish());
            Assert.Equal(whole, kept.ToString());
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("de-DE")]
    [InlineData("sv-SE")] // a minus sign of its own
    [InlineData("fa-IR")]
    public void ALine_IsFormattedAsTheInvariantCultureFormatsIt_AndAPositionAsItsOwnText(string culture)
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            int? none = null;
            int? some = -7;
            var date = new GameDate(40);
            using var text = new DigestText();
            foreach (var position in new[] { new MapPosition(0, 0), new MapPosition(255, 17, 1), new MapPosition(-3, -40, -1) })
            {
                text.Line($"at {position} {-5} {1.5} {2.25m} {none} {some} {SkillLevel.Expert} {true} {date} {new HeroId(3)} {(long)-9} {$"nested {-2}"}");
            }

            var expected = string.Concat(new[] { new MapPosition(0, 0), new MapPosition(255, 17, 1), new MapPosition(-3, -40, -1) }.Select(position =>
                FormattableString.Invariant($"at {position.ToString()} {-5} {1.5} {2.25m} {none} {some} {SkillLevel.Expert} {true} {date} {new HeroId(3)} {(long)-9} {$"nested {-2}"}") + "\n"));
            Assert.Equal(expected, text.ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    /// <summary>The digest as it was computed from the text built whole.</summary>
    private static string Whole(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];

    private static GameState SmallGame()
    {
        var state = Create("A....", ".....", "....B");
        var chest = Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 2, 1);
        chest.FixedValues = new ChestValues(1000, 500);
        var session = Start(state);
        session.MoveTo(A, chest.VisitPosition);
        return state;
    }

    private static GameState LevelUpWaiting()
    {
        var state = Create("A..", "..B");
        var chest = Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 1, 0);
        chest.FixedValues = new ChestValues(0, 2000);
        var session = new GameSession(MapConverter.ToGameState(MapConverter.ToDocument(state)));
        session.Start();
        session.MoveTo(A, chest.VisitPosition);
        session.ResolveChest(TreasureChestReward.Experience);
        Assert.IsType<LevelUpDecision>(session.State.PendingDecision);
        return session.State;
    }

    private static GameState BattleDeployed()
    {
        var state = Create("A.B", "...");
        state.GetHero(A).Tactics = SkillLevel.Advanced;
        state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 30));
        state.GetHero(A).Army.Set(1, new CreatureStack(BuiltInCreatures.Archer, 12));
        state.GetHero(B).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 25));
        var session = Start(state);
        session.MoveTo(A, new MapPosition(2, 0));
        Assert.NotNull(state.Battle);
        return state;
    }

    private static GameState SimultaneousBattles()
    {
        var state = SimultaneousBattleTests.Fights(new GameOptions(FogMode.ShroudWithRefog) { SimultaneousFirstWeek = true });
        var session = SimultaneousDayTests.Started(state);
        session.Execute(new StepHeroCommand(Blue, A, Direction.East)).ThrowIfRejected();
        session.Execute(new StepHeroCommand(Red, B, Direction.West)).ThrowIfRejected();
        Assert.Equal(2, state.OpenBattles.Count);
        return state;
    }

    private static GameState GeneratedWeek()
    {
        var sim = new SimContext(ContentCatalogs.Default, AiWeights.Default, []);
        var template = SimContext.LoadTemplate("duel");
        var game = SimGames.GeneratedGame(sim, template, template.Sizes.Min(), template.MaxPlayers, seed: 3);
        return SimGames.PlayAiGame(sim, game, days: 7).Session.State;
    }
}
