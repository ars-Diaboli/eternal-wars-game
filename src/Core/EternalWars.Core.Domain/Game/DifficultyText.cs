using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Game;

/// <summary>The difficulty levels in words (ADR-225): what the status bar says over a level's button and over a finished game's level.</summary>
public static class DifficultyText
{
    /// <summary>The chess piece each level shows (ADR-225; icon-prompts.md, "Difficulty"), from the humblest up.</summary>
    public static string Piece(Difficulty level) => level switch
    {
        Difficulty.Easy => "pawn",
        Difficulty.Normal => "knight",
        Difficulty.Hard => "bishop",
        Difficulty.Expert => "rook",
        _ => "queen",
    };

    /// <summary>"Hard: every player starts with 5000 gold, 15 lumber, 15 ore, 3 crystal, 3 mercury, 3 sulfur; the score counts 130 %."</summary>
    public static string Describe(Difficulty level) => Texts.Line("setup.difficulty.level", ("level", level),
        ("resources", Amounts(StartingResources.For(level))), ("percent", ScoreRules.DifficultyPercent(level)));

    /// <summary>The level of a finished game, whose starting resources no longer matter (ADR-757): "Hard: the score counts 130 %".</summary>
    public static string Score(Difficulty level) =>
        Texts.Line("setup.difficulty.score", ("level", level), ("percent", ScoreRules.DifficultyPercent(level)));

    private static string Amounts(ResourceSet resources) => string.Join(
        ", ",
        Enum.GetValues<ResourceType>().Where(r => resources[r] != 0)
            .Select(r => Texts.Line("amount.resource", ("amount", resources[r]), ("resource", r.NameInSentence()))));
}
