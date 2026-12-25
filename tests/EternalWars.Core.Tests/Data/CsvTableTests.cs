using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Tests.Data;

/// <summary>The CSV reader the content tables and the text tables share (ADR-044).</summary>
public class CsvTableTests
{
    /// <summary>Git may check a table out with either line end: what a cell of two lines says, and the line an error names, are the same.</summary>
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void ALineBreakInsideACell_IsTheSame_HoweverTheFileEndsItsLines(string end)
    {
        var table = CsvTable.Parse(string.Join(end, "key,other", "first,\"one", "two\"", "second,three", ""), "Test", ["key", "other"]);

        Assert.Equal(["one\ntwo", "three"], table.Rows.Select(r => r.Text("other")));
        Assert.Equal([2, 4], table.Rows.Select(r => r.Line));
    }
}
