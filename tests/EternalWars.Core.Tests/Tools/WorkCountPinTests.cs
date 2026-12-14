using System.Text;
using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Generation;
using EternalWars.Tools.Sim;

namespace EternalWars.Core.Tests.Tools;

/// <summary>
/// The work the adventure AI does in a fixed game is pinned (ADR-521): its path searches and cost maps, the tiles they expanded, its battle
/// estimates and the other counted work (<see cref="WorkCounters"/>), as <c>sim game --profile</c> counts them. The counts depend only on the
/// map, the seed and the days, not on the machine, so a search added or a cache lost fails here exactly, where a time limit would need a wide
/// margin. The game's digest is pinned beside them, to tell work that changed from a game that changed.
/// </summary>
public class WorkCountPinTests
{
    /// <summary>The duel long enough for the two to meet, so the threat map's reaches are counted too; four players for two weeks.</summary>
    public static TheoryData<string, int, ulong, int> Games => new()
    {
        { "duel", 0, 1, 28 },
        { "ffa-4", 0, 1, 14 },
    };

    [Theory]
    [MemberData(nameof(Games))]
    public void TheWorkOfAComputerGame_IsPinned(string templateKey, int sizeIndex, ulong seed, int days)
    {
        var sim = new SimContext(ContentCatalogs.Default, AiWeights.Default, []);
        var template = SimContext.LoadTemplate(templateKey);
        var size = template.Sizes.Order().ElementAt(sizeIndex);
        var game = SimGames.GeneratedGame(sim, template, size, template.MaxPlayers, seed);
        var turns = new TurnProfile();

        var (session, _) = SimGames.PlayAiGame(sim, game, days, turns: turns);

        var text = new StringBuilder().Append(System.Globalization.CultureInfo.InvariantCulture, $"{templateKey} at {size}, seed {seed}, {days} days, generator v{MapGenerator.Version}\n")
            .Append(System.Globalization.CultureInfo.InvariantCulture, $"commands {session.CommandLog.Count}, digest {GameStateDigest.Compute(session.State)}\n");
        turns.Counts().ForEach(line => text.Append(line).Append('\n'));
        Pinned.Check(
            Path.Combine(Pinned.Folder(), $"WorkCounts.{templateKey}.txt"),
            text.ToString(),
            "The same game now costs other work. If the digest line changed too, the computer plays differently (a rule, an AI weight, the generator): " +
            "check that is meant. If only the counts changed, the game is the same and its work is not: look for a search added or a cache lost before pinning it.");
    }
}
