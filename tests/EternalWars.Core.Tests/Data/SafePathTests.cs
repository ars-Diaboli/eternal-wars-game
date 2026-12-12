using EternalWars.Core.Data;
using EternalWars.Core.Data.Campaigns;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Campaigns;
using EternalWars.Core.Domain.Scenarios;

namespace EternalWars.Core.Tests.Data;

/// <summary>
/// Paths from text a player did not write (ADR-526): a name read from a file or a peer names a file only directly inside the folder the game
/// chose, never a share (whose server would get the user's credential hash), a device or a file elsewhere.
/// </summary>
public sealed class SafePathTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("ew-safe-path").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData(@"\\evil.example\share\map.ewmap.json")]
    [InlineData("//evil.example/share/map.ewmap.json")]
    [InlineData(@"\\?\C:\map.ewmap.json")]
    [InlineData(@"C:\Windows\win.ini")]
    [InlineData("C:map.ewmap.json")]
    [InlineData("/etc/passwd")]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData(@"..\map.ewmap.json")]
    [InlineData("../map.ewmap.json")]
    [InlineData("maps/map.ewmap.json")]
    [InlineData(@"maps\map.ewmap.json")]
    [InlineData("CON")]
    [InlineData("nul")]
    [InlineData("NUL.ewmap.json")]
    [InlineData("com1.txt")]
    [InlineData("LPT9")]
    [InlineData("CONOUT$")]
    [InlineData("map.ewmap.json.")]
    [InlineData("map.ewmap.json ")]
    [InlineData(" map.ewmap.json")]
    [InlineData("map.ewmap.json:hidden")]
    [InlineData("map.ewmap.json::$DATA")]
    [InlineData("ma*p.ewmap.json")]
    [InlineData("map\0.ewmap.json")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ANameThatIsNoPlainFileName_NamesNothing(string? name)
    {
        Assert.False(SafePath.IsFileName(name));
        Assert.Null(SafePath.Child(_folder, name));
    }

    [Theory]
    [InlineData("map.ewmap.json")]
    [InlineData("MAP.EWMAP.JSON")]
    [InlineData("Border Watch - 1.ewmap.json")]
    [InlineData("Été.v2.ewmap.json")]
    [InlineData("console.ewmap.json")]
    public void APlainFileName_IsTheFileInTheFolder(string name)
    {
        var path = SafePath.Child(_folder, name);

        Assert.Equal(Path.Combine(Path.GetFullPath(_folder), name), path);
        Assert.Equal(Path.GetFullPath(_folder), Path.GetDirectoryName(path));
    }

    [Fact]
    public void ANameTooLongForAFileSystem_NamesNothing()
    {
        Assert.NotNull(SafePath.Child(_folder, new string('a', SafePath.MaxNameLength)));
        Assert.Null(SafePath.Child(_folder, new string('a', SafePath.MaxNameLength + 1)));
    }

    [Fact]
    public void APath_IsKeptOnlyWhenItLiesDirectlyInOneOfTheFolders()
    {
        var other = Path.Combine(_folder, "other");
        var inside = Path.Combine(_folder, "a.ewcampaign.json");

        Assert.Equal(inside, SafePath.In(inside, [other, _folder]));
        Assert.Equal(inside, SafePath.In(Path.Combine(_folder, "other", "..", "a.ewcampaign.json"), [_folder]));
        Assert.Equal(inside, SafePath.In(inside.Replace('\\', '/'), [_folder + Path.DirectorySeparatorChar]));
        Assert.Null(SafePath.In(Path.Combine(other, "a.ewcampaign.json"), [_folder]));
        Assert.Null(SafePath.In(Path.Combine(_folder, "..", "a.ewcampaign.json"), [_folder]));
        Assert.Null(SafePath.In(@"\\evil.example\share\a.ewcampaign.json", [_folder]));
        Assert.Null(SafePath.In("a.ewcampaign.json", [_folder]));
        Assert.Null(SafePath.In(Path.Combine(_folder, "NUL"), [_folder]));
        Assert.Null(SafePath.In("", [_folder]));
        Assert.Null(SafePath.In(null, [_folder]));
    }

    [Fact]
    public void ACampaignFile_IsReadFromASaveOnlyWhenItLiesInTheCampaignFolders()
    {
        var path = Path.Combine(_folder, "border" + CampaignSerializer.FileExtension);
        CampaignSerializer.Save(BorderWatchCampaign.Campaign, path);
        var elsewhere = Directory.CreateTempSubdirectory("ew-elsewhere").FullName;
        try
        {
            Assert.Equal(BorderWatchCampaign.Name, CampaignSerializer.LoadFrom(path, [elsewhere, _folder]).Name);
            Assert.Throws<FormatException>(() => CampaignSerializer.LoadFrom(path, [elsewhere]));
            Assert.Throws<FormatException>(() => CampaignSerializer.LoadFrom(@"\\evil.example\share\border.ewcampaign.json", [_folder]));
        }
        finally
        {
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    [Theory]
    [InlineData(@"\\evil.example\share\map.ewmap.json")]
    [InlineData(@"..\map.ewmap.json")]
    [InlineData("../map.ewmap.json")]
    [InlineData(@"C:\map.ewmap.json")]
    [InlineData("NUL")]
    [InlineData("map.ewmap.json:x")]
    public void ACampaignsMap_ThatIsNoFileNameBesideIt_IsRefused(string map)
    {
        var campaign = Path.Combine(_folder, "c" + CampaignSerializer.FileExtension);

        Assert.Throws<FormatException>(() => CampaignSerializer.MapPath(campaign, new CampaignMap(map, "A")));
    }

    [Fact]
    public void ACampaignsMap_IsTheFileOfThatNameBesideTheCampaign()
    {
        var campaign = Path.Combine(_folder, "c" + CampaignSerializer.FileExtension);

        Assert.Equal(Path.Combine(_folder, "one" + MapSerializer.FileExtension), CampaignSerializer.MapPath(campaign, new CampaignMap("one" + MapSerializer.FileExtension, "A")));
    }
}
