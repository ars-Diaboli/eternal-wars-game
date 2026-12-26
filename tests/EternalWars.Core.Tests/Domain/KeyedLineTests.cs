using System.Text;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Network;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// A line of the text table that is not written out yet (ADR-756): how a rule says why it refuses, and how a LAN host sends it. What it says in
/// another language is in <see cref="ShownLanguageTests"/>.
/// </summary>
public sealed class KeyedLineTests
{
    [Fact]
    public void ALine_WritesItsArguments_InTheTablesWords()
    {
        Assert.Equal("Not enough gold.", KeyedLine.Of("refusal.not-enough", ("resource", KeyedLine.NameInSentence(ResourceType.Gold))).Text);
        Assert.Equal("The game was saved moments ago: wait 12 seconds between saves.", KeyedLine.Of("refusal.lan.saved-just-now", ("seconds", 12)).Text);
        Assert.Equal("Bob left: Cable pulled.", KeyedLine.Of("lan.chat.left-lobby", ("name", "Bob"), ("why", KeyedLine.Written("Cable pulled."))).Text);
        Assert.Equal("A map author's {own} words", KeyedLine.Written("A map author's {own} words").Text); // no argument of a line, and no table's
    }

    [Fact]
    public void ACountedLine_TakesItsCountsForm()
    {
        Assert.Equal("The stack has 1 creature.", KeyedLine.Plural("refusal.stack-count", 1).Text);
        Assert.Equal("The stack has 3 creatures.", KeyedLine.Plural("refusal.stack-count", 3).Text);
        Assert.Equal("Dimension Door works once a day.", KeyedLine.Plural("refusal.dimension-door.daily", 1).Text);
    }

    [Fact]
    public void AnArgument_KeepsWhatItIs_ForTheLanguageOfItsReader()
    {
        Assert.Equal(new LineArgument("n", Number: 7), LineArgument.Of(("n", (short)7)));
        Assert.Equal(new LineArgument("n", "Orrin"), LineArgument.Of(("n", "Orrin")));
        Assert.Equal(new LineArgument("n", "0.5"), LineArgument.Of(("n", 0.5)));
        Assert.Equal(new LineArgument("n", ""), LineArgument.Of(("n", null)));
        Assert.NotNull(LineArgument.Of(("n", ResourceType.Gold)).Line); // a name a table holds goes by its key
        Assert.NotNull(LineArgument.Of(("n", GameDate.First)).Line);
        Assert.Equal(new LineArgument("n", "First of all"), LineArgument.Of(("n", NoTablesNames.FirstOfAll))); // one it does not hold, in words
    }

    /// <summary>A tile is written by a line of the table, whoever gives it, as the state digest and the logs write it too.</summary>
    [Fact]
    public void ATile_IsWrittenByItsPlace()
    {
        var tile = new MapPosition(13, 17, 1);

        Assert.Equal("(13,17,L1)", Texts.Position(tile));
        Assert.Equal(tile.ToString(), Texts.Position(tile));
        Assert.Equal("(13,17,L1)", KeyedLine.Of("common.as-written", ("text", tile)).Text);
        Assert.Equal("(13,17,L1)", Texts.Line("common.as-written", ("text", (MapPosition?)tile)));
    }

    [Fact]
    public void AFaction_IsWrittenByItsName()
    {
        Assert.Equal("Bless is not a spell of the Haven school.",
            KeyedLine.Of("refusal.guild.wrong-school", ("spell", "Bless"), ("town", new TownTypeId(TownIds.Haven))).Text);
        Assert.Equal("Spell, Haven", Texts.Line("info.spell", ("school", (TownTypeId?)new TownTypeId(TownIds.Haven))));
    }

    /// <summary>An id is no word of the code's in a sentence: it is written by its number, a player's from 1 as the screens count them.</summary>
    [Fact]
    public void AnId_IsWrittenByItsNumber()
    {
        Assert.Equal("Hero 7 does not belong to Player 1.",
            KeyedLine.Of("refusal.hero-not-owned", ("hero", new HeroId(7)), ("player", new PlayerId(0))).Text);
        Assert.Equal("Object 12 is not a town.", Texts.Line("refusal.not-a-town", ("town", (MapObjectId?)new MapObjectId(12))));
    }

    [Fact]
    public void TwoLines_AreTheSame_WithTheSameKeyCountAndArguments()
    {
        static KeyedLine Refusal(string hero, long? count = null) => KeyedLine.Of("refusal.example", ("hero", hero), ("cost", 3)) with { Count = count };

        Assert.Equal(Refusal("Orrin"), Refusal("Orrin"));
        Assert.Equal(Refusal("Orrin").GetHashCode(), Refusal("Orrin").GetHashCode());
        Assert.NotEqual(Refusal("Orrin"), Refusal("Sandro"));
        Assert.NotEqual(Refusal("Orrin"), Refusal("Orrin", 2));
        Assert.NotEqual(Refusal("Orrin"), Refusal("Orrin") with { Key = "refusal.other" });
    }

    [Fact]
    public void ALine_CrossesTheWireAsItsKeyAndArguments_NotAsText()
    {
        var line = KeyedLine.Of(
            "lan.chat.left-game", ("name", "Bob"), ("player", KeyedLine.NameInSentence(ResourceType.Gold)), ("why", KeyedLine.Plural("refusal.stack-count", 4)));

        var json = NetSerializer.Serialize(new CommandRefused(3, line));
        var back = Assert.IsType<CommandRefused>(NetSerializer.Deserialize(json, fromClient: false));

        Assert.Equal(line, back.Reason);
        Assert.Equal(line.Text, back.Reason.Text);
        Assert.DoesNotContain(line.Text, Encoding.UTF8.GetString(json), StringComparison.Ordinal);
        Assert.DoesNotContain("left the game", Encoding.UTF8.GetString(json), StringComparison.Ordinal);
    }

    /// <summary>A host reads a client strictly and a client its host leniently (B4): a line that lacks parts, or that no table here has, is not shown.</summary>
    [Fact]
    public void AHostsLine_IsReadOnlyWhenItIsWholeAndKnownHere()
    {
        var known = KeyedLine.Of("lan.chat.joined", ("name", "Bob"));

        Assert.Same(known, Kept(known));
        Assert.Null(Kept(null));
        Assert.Null(Kept(new KeyedLine("lan.chat.of-another-build", [])));
        Assert.Null(Kept(new KeyedLine(null!, [])));
        Assert.Null(Kept(new KeyedLine("lan.chat.joined", null!)));
        Assert.Null(Kept(new KeyedLine("lan.chat.joined", [null!])));
        Assert.Null(Kept(KeyedLine.Of("lan.chat.joined", ("name", new KeyedLine("name.of-another-build", [])))));
    }

    /// <summary>
    /// A line holds other lines, so a hostile host could send one no memory can hold written out, or one that takes minutes to look through; what
    /// the game writes is far from it.
    /// </summary>
    [Fact]
    public void AHostsLineWithoutEnd_IsNotRead()
    {
        List<LineArgument> itself = [];
        var endless = new KeyedLine("common.as-written", itself);
        itself.Add(new LineArgument("text", Line: endless));
        Assert.Null(Kept(endless));

        Assert.Null(Kept(Repeated(20, l => KeyedLine.Of("common.position", ("x", l), ("y", l), ("level", 0))))); // each line writes the one in it twice
        Assert.Null(Kept(Repeated(20, l => KeyedLine.Of("info.size", ("size", "M"), ("cells", l))))); // the row does, with one argument
        Assert.Null(Kept(Repeated(40, l => KeyedLine.Of("common.as-written", ("text", l)))));
        Assert.Null(Kept(KeyedLine.Written(new string('x', 1 << 20))));
        Assert.Null(Kept(new KeyedLine("common.as-written", [.. Enumerable.Repeat(new LineArgument(""), 1 << 20)]))); // nothing in them, but each takes time

        // The longest line of a real game: a pause with a reason for each of its eight colours.
        var pause = Repeated(8, l => KeyedLine.Of("common.two-sentences", ("first", l), ("second", KeyedLine.Of("lan.pause.nobody", ("player", "Red")))));
        var players = Repeated(8, l => KeyedLine.Of("common.listed", ("first", l), ("second", KeyedLine.Written("Red"))));
        Assert.NotNull(Kept(KeyedLine.Of("lan.pause.reason", ("reasons", pause), ("players", players))));

        // Words that a language could take apart again and again are written as they are (ContentTexts).
        var scrolls = string.Concat(Enumerable.Repeat("Scroll of ", 20_000));
        Assert.Equal(scrolls, TextCatalog.BuiltIn.Line("de", Kept(KeyedLine.Written(scrolls))!));

        static KeyedLine Repeated(int times, Func<KeyedLine, KeyedLine> around) =>
            Enumerable.Range(0, times).Aggregate(KeyedLine.Written("laughter"), (line, _) => around(line));
    }

    /// <summary>What a client keeps of the line in a message that says nothing else.</summary>
    private static KeyedLine? Kept(KeyedLine? line) => new HostLines().Known(line);

    /// <summary>A count off the wire may be any number, and the smallest has no positive twin.</summary>
    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void ACount_MayBeAnyNumber(long count) =>
        Assert.StartsWith("The stack has ", KeyedLine.Plural("refusal.stack-count", count).Text, StringComparison.Ordinal);

    private enum NoTablesNames
    {
        FirstOfAll,
    }
}
