using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Game;

/// <summary>What one seat may read, including on a LAN client with no map scripts or buried Grail (ADR-687).</summary>
public sealed record AdventureReport(PlayerId Viewer, IReadOnlyList<QuestObjective> Quests, PuzzleReport? Puzzle, IReadOnlyList<string> Answers)
{
    internal static AdventureReport Of(GameState state, PlayerId viewer) =>
        new(viewer, QuestObjective.For(state, viewer), PuzzleReport.For(state, viewer), AnswerEffects(state, viewer));

    /// <summary>Only the current question's public effects, in answer order. Never run or draw an answer to preview it.</summary>
    public static IReadOnlyList<string> AnswerEffects(GameState state, PlayerId viewer)
    {
        if (state.HostAdventure is { } host)
        {
            return viewer == host.Viewer ? host.Answers : [];
        }

        var slot = state.TurnSlots.For(viewer).FirstOrDefault(s => s.DecisionFor(viewer) is MapEventDecision { IsQuestion: true });
        if (slot?.Events.Current is not { Answers: { } answers } run)
        {
            return [];
        }

        var hasHero = run.Hero is { } hero && state.MapHero(hero) is not null;
        var hasTown = run.Town is { } town && state.FindObject(town) is Towns.Town;
        return answers.Select(a => EventPreview.Answer(state, a, hasHero, hasTown)).ToArray();
    }

    /// <summary>Both reports use the same test, again at activation. A spell can report a position without exploring it.</summary>
    public static bool CanShow(GameState state, PlayerId viewer, MapPosition position) =>
        state.Fog.IsExplored(viewer, position) && TournamentRules.Reaches(state, viewer, position);
}

public enum QuestStatus
{
    Active,
    Completed,
    Failed,
}

/// <summary>One stage the player was actually offered. No live site, later proposal, script id or hidden target.</summary>
public sealed record QuestObjective(
    MapObjectId Site, string Name, QuestStatus Status, int Stage, int Stages, string Proposal, string Requirement, string Cost, string Reward)
{
    public static IReadOnlyList<QuestObjective> For(GameState state, PlayerId viewer)
    {
        if (state.HostAdventure is { } host)
        {
            return viewer == host.Viewer ? host.Quests : [];
        }

        var events = state.MapEvents;
        var entries = events.QuestLog(viewer);
        var failed = events.FailedStages(viewer);
        if (entries.Count + failed.Count == 0)
        {
            return [];
        }

        var result = new List<QuestObjective>();
        foreach (var (entry, status) in entries.Select(e => (e, e.Done ? QuestStatus.Completed : QuestStatus.Active))
                     .Concat(failed.Select(e => (e, QuestStatus.Failed))))
        {
            if (events.Set.Find(entry.Quest)?.Stages is not { } stages || entry.Stage >= stages.Count)
            {
                continue;
            }

            var stage = stages[entry.Stage];
            var (cost, reward, stopped) = EventPreview.Effects(state, stage.Actions, hasHero: true, hasTown: false);
            var site = events.OfferedAt(entry.Site);
            if (!stopped && site.IsBarrier && entry.Stage + 1 == stages.Count)
            {
                reward = string.Join("\n", new[] { reward, Texts.Line("quests.passage") }.Where(s => s.Length > 0));
            }

            result.Add(new(entry.Site, site.Name, status, entry.Stage, stages.Count, stage.Proposal, MapEventText.Requirement(state, stage), cost, reward));
        }

        return result;
    }

    public MapPosition? Destination(GameState state, PlayerId viewer) =>
        state.Memory.Get(viewer, Site)?.VisitPosition is { } position && AdventureReport.CanShow(state, viewer, position) ? position : null;
}

/// <summary>A puzzle-relative cell. No coordinates on the adventure map. A null terrain means outside the board.</summary>
public readonly record struct PuzzleCell(int Index, TerrainType? Terrain, bool Occupied);

/// <summary>Only opened cells and counts. Even the level and the relative mark wait for the final obelisk.</summary>
public sealed record PuzzleReport(int Visited, int Obelisks, int Revealed, bool Found, IReadOnlyList<PuzzleCell> Cells, int? Mark, int? Level)
{
    public static PuzzleReport? For(GameState state, PlayerId viewer)
    {
        if (state.HostAdventure is { } host)
        {
            return viewer == host.Viewer ? host.Puzzle : null;
        }

        if (GrailRules.Puzzle(state, viewer) is not { } puzzle)
        {
            return null;
        }

        var found = GrailRules.SiteOf(state, viewer)?.IsFound == true;
        var cells = new List<PuzzleCell>();
        for (var index = 0; index < puzzle.Size * puzzle.Size; index++)
        {
            var cell = puzzle.Origin.Offset(index % puzzle.Size, index / puzzle.Size);
            if (puzzle.Shows(cell))
            {
                cells.Add(new PuzzleCell(index, state.Map.Contains(cell) ? state.Map.GetTerrain(cell) : null,
                    state.ObjectCellAt(cell) is { } standing && GrailRules.ShowsOnPuzzle(standing.Object)));
            }
        }

        int? mark = !found && puzzle.IsComplete && puzzle.Grail is { } grail && puzzle.Shows(grail)
            ? (grail.Y - puzzle.Origin.Y) * puzzle.Size + grail.X - puzzle.Origin.X : null;
        return new(puzzle.Visited, puzzle.Obelisks, puzzle.Revealed, found, cells, mark, mark.HasValue ? puzzle.Origin.Level : null);
    }
}
