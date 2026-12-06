using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Achievements;
using EternalWars.Core.Domain.Game;

namespace EternalWars.Core.Tests.Data;

/// <summary>The records file: the lifetime statistics, the achievements unlocked and the games counted (ADR-491).</summary>
public class ProfileRecordsFileTests
{
    [Fact]
    public void TheRecords_RoundTripThroughTheFile_AndABrokenFileIsEmpty()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ew-records-{Guid.NewGuid():N}", ProfileRecordsFile.FileName);
        var (records, _) = ProfileRecords.Empty.With(new FinishedGame(true, Difficulty.Master, 20, new PlayerChronicle()), "game", "2026-12-05T10:00:00Z");
        try
        {
            ProfileRecordsFile.Save(path, records);
            var loaded = ProfileRecordsFile.Load(path);

            Assert.Equal(records.Statistics, loaded.Statistics);
            Assert.Equal(records.Unlocked.OrderBy(u => u.Key), loaded.Unlocked.OrderBy(u => u.Key));
            Assert.Equal(records.Counted, loaded.Counted);
            Assert.Contains("master-strategist", loaded.Unlocked.Keys);
            Assert.Same(ProfileRecords.Empty, ProfileRecordsFile.Read("not json"));
            Assert.Equal(0, ProfileRecordsFile.Read("{}").Statistics.GamesPlayed);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
    }

    [Fact]
    public void ACorruptFile_IsKeptAside_AndANewerGamesFile_IsNotWrittenOver()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"ew-records-{Guid.NewGuid():N}");
        var path = Path.Combine(folder, ProfileRecordsFile.FileName);
        Directory.CreateDirectory(folder);
        try
        {
            Assert.Same(ProfileRecords.Empty, ProfileRecordsFile.LoadToUpdate(path)); // none yet: start one

            File.WriteAllText(path, "{ broken");
            Assert.Same(ProfileRecords.Empty, ProfileRecordsFile.LoadToUpdate(path));
            Assert.Equal("{ broken", File.ReadAllText(path + ".bak"));
            Assert.False(File.Exists(path));

            File.WriteAllText(path, "{\"formatVersion\": 99}");
            Assert.Null(ProfileRecordsFile.LoadToUpdate(path));
            Assert.True(File.Exists(path));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void AnAchievementTheGameDoesNotKnow_IsKept()
    {
        var records = ProfileRecordsFile.Read("{\"unlocked\": {\"from-a-newer-game\": \"2030-01-01\"}}");

        Assert.Equal("2030-01-01", ProfileRecordsFile.Read(ProfileRecordsFile.Write(records)).Unlocked["from-a-newer-game"]);
        Assert.Null(AchievementCatalog.Find("from-a-newer-game"));
    }
}
