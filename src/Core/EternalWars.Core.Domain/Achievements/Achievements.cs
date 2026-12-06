using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Achievements;

/// <summary>
/// A game finished by a person at this computer (ADR-491): what the achievements and the lifetime statistics are counted from. Built by the
/// front-end when the game ends (<see cref="Of"/>); replays and LAN clients' views of others count nothing.
/// </summary>
/// <param name="Won">Whether the person (or their team) won.</param>
/// <param name="Difficulty">The difficulty the game was played at.</param>
/// <param name="Days">The day the game ended on.</param>
/// <param name="Chronicle">What the person did over the game.</param>
public sealed record FinishedGame(bool Won, Difficulty Difficulty, int Days, PlayerChronicle Chronicle)
{
    /// <summary>The finished game of <paramref name="player"/> in <paramref name="state"/>, whose <see cref="GameState.Outcome"/> is set.</summary>
    public static FinishedGame Of(GameState state, PlayerId player) =>
        new(state.Outcome?.Won(player) == true, ScoreRules.DifficultyOf(state), state.Outcome?.Date.AbsoluteDay ?? state.Date.AbsoluteDay, state.Chronicle.Of(player));

    /// <summary>The most towns the person held at once (at the start of a week or the end).</summary>
    public int MostTowns => Chronicle.Weeks.Select(w => w.Towns).DefaultIfEmpty(0).Max();

    /// <summary>The most flagged objects the person held at once.</summary>
    public int MostTerritory => Chronicle.Weeks.Select(w => w.Territory).DefaultIfEmpty(0).Max();

    /// <summary>The most gold the person had at once.</summary>
    public int MostGold => Chronicle.Weeks.Select(w => w.Gold).DefaultIfEmpty(0).Max();
}

/// <summary>What a person did over every game finished at this computer (ADR-491).</summary>
public sealed record LifetimeStatistics(
    int GamesPlayed = 0,
    int GamesWon = 0,
    long DaysPlayed = 0,
    long BattlesWon = 0,
    long BattlesLost = 0,
    long CreaturesKilled = 0,
    long CreaturesLost = 0,
    long TownsCaptured = 0,
    long ArtifactsFound = 0,
    long SpellsCast = 0,
    long BuildingsBuilt = 0,
    int HighestHeroLevel = 0,
    long StrongestArmy = 0,
    int? FastestWin = null,
    int GrailsFound = 0)
{
    public static LifetimeStatistics None { get; } = new();

    public int GamesLost => GamesPlayed - GamesWon;

    /// <summary>These statistics with <paramref name="game"/> added.</summary>
    public LifetimeStatistics With(FinishedGame game)
    {
        var c = game.Chronicle;
        return new(
            GamesPlayed + 1,
            GamesWon + (game.Won ? 1 : 0),
            DaysPlayed + game.Days,
            BattlesWon + c.BattlesWon,
            BattlesLost + c.BattlesLost,
            CreaturesKilled + c.CreaturesKilled,
            CreaturesLost + c.CreaturesLost,
            TownsCaptured + c.TownsCaptured,
            ArtifactsFound + c.ArtifactsFound,
            SpellsCast + c.SpellsCast,
            BuildingsBuilt + c.BuildingsBuilt,
            Math.Max(HighestHeroLevel, c.HighestHeroLevel),
            Math.Max(StrongestArmy, c.StrongestArmy),
            game.Won ? Math.Min(FastestWin ?? int.MaxValue, game.Days) : FastestWin,
            GrailsFound + (c.FoundGrail ? 1 : 0));
    }
}

/// <summary>One achievement (ADR-491): earned by a finished game, or by the lifetime statistics it brings.</summary>
/// <param name="Id">Its stable id (kept in the records file).</param>
/// <param name="Earned">Whether a finished game, with the statistics after it, earns it.</param>
public sealed record Achievement(string Id, Func<FinishedGame, LifetimeStatistics, bool> Earned)
{
    /// <summary>Its title on the screens, in the language chosen (<c>achievement.&lt;id&gt;.name</c>, ADR-496).</summary>
    public string Name => Texts.Line(NameKey);

    /// <summary>What earns it (<c>achievement.&lt;id&gt;.description</c>).</summary>
    public string Description => Texts.Line(DescriptionKey);

    public string NameKey => $"achievement.{Id}.name";

    public string DescriptionKey => $"achievement.{Id}.description";
}

/// <summary>The achievements (ADR-491), in the order the achievements screen lists them.</summary>
public static class AchievementCatalog
{
    public static IReadOnlyList<Achievement> All { get; } =
    [
        new("victor", (g, _) => g.Won),
        new("conqueror", (g, _) => g.Won && g.Difficulty >= Difficulty.Hard),
        new("master-strategist", (g, _) => g.Won && g.Difficulty == Difficulty.Master),
        new("lightning-war", (g, _) => g.Won && g.Days <= GameDate.DaysPerWeek * GameDate.WeeksPerMonth),
        new("flawless", (g, _) => g.Chronicle.FlawlessVictories > 0),
        new("untouchable", (g, _) => g.Chronicle.FlawlessVictories >= 10),
        new("hero-slayer", (g, _) => g.Chronicle.HeroesBeaten >= 5),
        new("town-taker", (g, _) => g.Chronicle.TownsCaptured >= 5),
        new("empire", (g, _) => g.MostTowns >= 8),
        new("land-baron", (g, _) => g.MostTerritory >= 30),
        new("tycoon", (g, _) => g.MostGold >= 100_000),
        new("warlord", (g, _) => g.Chronicle.StrongestArmy >= 500_000),
        new("treasure-hunter", (g, _) => g.Chronicle.ArtifactsFound >= 10),
        new("grail-seeker", (g, _) => g.Chronicle.FoundGrail),
        new("archmage", (g, _) => g.Chronicle.SpellsCast >= 50),
        new("master-builder", (g, _) => g.Chronicle.BuildingsBuilt >= 30),
        new("legend", (g, _) => g.Chronicle.HighestHeroLevel >= 20),
        new("veteran", (_, s) => s.GamesPlayed >= 10),
        new("champion", (_, s) => s.GamesWon >= 10),
        new("reaper", (_, s) => s.CreaturesKilled >= 10_000),
    ];

    /// <summary>The achievement with <paramref name="id"/>, or null (an id an older or newer game kept).</summary>
    public static Achievement? Find(string id) => All.FirstOrDefault(a => a.Id == id);
}

/// <summary>
/// A person's records at this computer (ADR-491): the lifetime statistics, the achievements unlocked (id → the day, yyyy-MM-dd UTC), and the games
/// already counted (so a finished game loaded again counts once).
/// </summary>
public sealed record ProfileRecords(LifetimeStatistics Statistics, IReadOnlyDictionary<string, string> Unlocked, IReadOnlyList<string> Counted)
{
    /// <summary>How many counted games are remembered (the oldest are forgotten).</summary>
    public const int RememberedGames = 200;

    public static ProfileRecords Empty { get; } = new(LifetimeStatistics.None, new Dictionary<string, string>(), []);

    /// <summary>Whether the game known by <paramref name="key"/> has been counted.</summary>
    public bool HasCounted(string key) => Counted.Contains(key);

    /// <summary>
    /// The records with <paramref name="game"/> counted (under <paramref name="key"/>, at <paramref name="when"/>), and the achievements it
    /// unlocked for the first time; a game counted before changes nothing.
    /// </summary>
    public (ProfileRecords Records, IReadOnlyList<Achievement> Unlocked) With(FinishedGame game, string key, string when)
    {
        if (HasCounted(key))
        {
            return (this, []);
        }

        var statistics = Statistics.With(game);
        var unlocked = new Dictionary<string, string>(Unlocked);
        var newly = AchievementCatalog.All.Where(a => !unlocked.ContainsKey(a.Id) && a.Earned(game, statistics)).ToList();
        foreach (var achievement in newly)
        {
            unlocked[achievement.Id] = when;
        }

        var counted = Counted.Append(key).TakeLast(RememberedGames).ToList();
        return (new(statistics, unlocked, counted), newly);
    }
}
