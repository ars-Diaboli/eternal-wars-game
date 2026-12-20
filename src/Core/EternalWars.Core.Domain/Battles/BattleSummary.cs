using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Battles;

/// <summary>A side's losses on the result window (ADR-314): its name and each creature it lost with how many, in the order the battle lists them.</summary>
public sealed record SideLosses(BattleSide Side, string Name, IReadOnlyList<BattleCasualty> Lost)
{
    public long TotalLost => Lost.Sum(c => (long)c.Lost);
}

/// <summary>
/// The battle result's summary (ADR-314): the title for the screen's viewer, "Victory" or "Defeat" when exactly one side plays at this screen,
/// "&lt;Name&gt; wins" when both or neither do (a hot-seat battle between two people, a battle between computers, the replay viewer); the reason
/// under it; each side's losses, the attacker's first; the experience the winning hero gained (0 for none).
/// </summary>
public sealed record BattleSummary(string Title, string Reason, IReadOnlyList<SideLosses> Losses, int Experience,
    string Winner, IReadOnlyList<RaisedUndead> Raised, IReadOnlyList<ArtifactId> Artifacts)
{
    public static BattleSummary Of(BattleEnded ended, IReadOnlySet<BattleSide> playedHere, Func<BattleSide, string> sideName,
        BattleRewards? rewards = null)
    {
        var winner = sideName(ended.Winner);
        var loser = sideName(ended.Winner.Opponent());
        var title = playedHere.Count == 1
            ? playedHere.Contains(ended.Winner) ? Texts.Line("battle.report.victory") : Texts.Line("battle.report.defeat")
            : Texts.Line("battle.report.title", ("winner", winner));
        var reason = ended.Reason switch
        {
            BattleEndReason.Retreated => Texts.Line("battle.report.retreated", ("loser", loser)),
            BattleEndReason.Surrendered => Texts.Line("battle.report.surrendered", ("loser", loser)),
            _ => Texts.Line("battle.report.won", ("winner", winner)),
        };
        return new BattleSummary(title, reason, Rows(ended.Casualties, sideName), ended.Experience,
            winner, rewards?.Raised ?? [], rewards?.Artifacts.ToArray() ?? []);
    }

    public static BattleSummary Preview(AutoCombatPreview preview, Func<BattleSide, string> sideName)
    {
        var winner = sideName(preview.Winner);
        var loser = sideName(preview.Winner.Opponent());
        var reason = preview.Reason switch
        {
            BattleEndReason.Retreated => Texts.Line("battle.preview.retreat", ("loser", loser), ("winner", winner)),
            BattleEndReason.Surrendered => Texts.Line("battle.preview.surrender", ("loser", loser), ("winner", winner)),
            _ => Texts.Line("battle.preview.win", ("winner", winner)),
        };
        return new BattleSummary(Texts.Line("battle.preview.title"), reason, Rows(preview.Casualties, sideName),
            preview.Experience, winner, preview.Raised, preview.Artifacts);
    }

    /// <summary>
    /// The sides played at this screen: those whose owner is a person (quick combat or not) for whom <paramref name="playsHere"/> holds (every
    /// person on one computer when null). A neutral side and a computer player's never are.
    /// </summary>
    public static IReadOnlySet<BattleSide> SidesPlayedHere(GameState state, BattleState battle, Func<PlayerId, bool>? playsHere) =>
        new[] { BattleSide.Attacker, BattleSide.Defender }
            .Where(side => battle.Participant(side).Owner is { } owner
                           && state.Players.FirstOrDefault(p => p.Id == owner) is { IsHuman: true }
                           && (playsHere?.Invoke(owner) ?? true))
            .ToHashSet();

    /// <summary>Always two rows, even for an untouched army. Combine split stacks within each side.</summary>
    private static SideLosses[] Rows(IReadOnlyList<BattleCasualty> casualties, Func<BattleSide, string> name)
    {
        SideLosses Row(BattleSide side) => new(side, name(side), casualties.Where(c => c.Side == side && c.Lost > 0)
            .GroupBy(c => c.Creature).Select(g => new BattleCasualty(side, g.Key, g.Sum(c => c.Lost))).ToArray());
        return [Row(BattleSide.Attacker), Row(BattleSide.Defender)];
    }
}

/// <summary>Rewards announced after BattleEnded, limited to the victor and the events this viewer receives (ADR-684).</summary>
public sealed class BattleRewards(HeroId? attacker, HeroId? defender)
{
    private HeroId? _winner;
    private readonly List<ArtifactId> _artifacts = [];
    public IReadOnlyList<ArtifactId> Artifacts => _artifacts;
    public IReadOnlyList<RaisedUndead> Raised { get; private set; } = [];

    public void Record(BattleEnded ended) => _winner = ended.Winner == BattleSide.Attacker ? attacker : defender;

    public void Record(UndeadRaised raised)
    {
        if (raised.Hero == _winner)
        {
            Raised = raised.Raised;
        }
    }

    public void Record(ArtifactGained gained)
    {
        if (gained.Hero == _winner && gained.Source == ArtifactSource.Loot)
        {
            _artifacts.Add(gained.Artifact);
        }
    }
}
