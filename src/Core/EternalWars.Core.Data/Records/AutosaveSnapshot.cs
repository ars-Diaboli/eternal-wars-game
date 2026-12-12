using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Game;

namespace EternalWars.Core.Data.Records;

/// <summary>
/// A game's autosave at one moment (ADR-058, ADR-532): its record (the start map, the options, a copy of the commands so far, the digest of the
/// state and the label) taken on the game's thread, which is the only part of an autosave that reads the game. Nothing it holds changes after,
/// so any thread may serialize and write it (<see cref="WriteTo"/>, by <see cref="AutosaveWriter"/>) while the game goes on.
/// </summary>
public sealed class AutosaveSnapshot
{
    /// <summary>The name in an autosave's label.</summary>
    public const string Name = "Autosave";

    private AutosaveSnapshot(GameRecordDocument record) => Record = record;

    /// <summary>The record the autosave file holds.</summary>
    public GameRecordDocument Record { get; }

    /// <summary>
    /// The session's autosave as it is now. <paramref name="initialMap"/> is the map the game started from, <paramref name="generated"/> how it
    /// was generated (null for a hand-made map), <paramref name="campaign"/> the campaign it is a map of (ADR-241; null for a single game).
    /// </summary>
    public static AutosaveSnapshot Take(MapDocument initialMap, GameSession session, GenerationInfo? generated = null, CampaignRecord? campaign = null) =>
        new(GameReplay.Record(initialMap, session, Name, generated, campaign));

    /// <summary>
    /// Writes the autosave into <paramref name="folder"/>'s slots (<see cref="GameSaves.WriteAutosave"/>): it becomes the current one and the one
    /// that was current the previous one. Reads nothing of the game.
    /// </summary>
    public void WriteTo(string folder) => GameSaves.WriteAutosave(folder, stream => GameRecordSerializer.Write(Record, stream));
}
