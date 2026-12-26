using System.Globalization;

namespace EternalWars.Core.Domain.Localisation;

/// <summary>
/// The English names and texts of the content that the game makes by filling something in: a written scroll's name, a random map's name and what its
/// Seer's Huts say (ADR-419). Saves and maps hold them filled in and in English, whatever the language chosen; a screen shows them in its own
/// by the same patterns (<see cref="ContentTexts"/>, ADR-773).
/// </summary>
public static class FilledTexts
{
    public const string Scroll = "Scroll of {spell}";
    public const string RandomMap = "{template} {size}×{size} #{seed}";
    public const string ArtifactForGold = "Bring me the {artifact}, and {amount} gold is yours.";
    public const string ArtifactForExperience = "Bring me the {artifact}, and {amount} experience is yours.";
    public const string LevelForGold = "Come back when you have reached level {level}, and {amount} gold is yours.";
    public const string LevelForExperience = "Come back when you have reached level {level}, and {amount} experience is yours.";

    /// <summary>Every one of them, for the translators.</summary>
    public static IReadOnlyList<string> All { get; } = [Scroll, RandomMap, ArtifactForGold, ArtifactForExperience, LevelForGold, LevelForExperience];

    /// <summary>The English text of <paramref name="pattern"/> with its arguments.</summary>
    public static string Fill(string pattern, params (string Name, object? Value)[] arguments) =>
        TextTable.Fill(pattern, arguments, CultureInfo.InvariantCulture);
}
