using System.Diagnostics.CodeAnalysis;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Network;

/// <summary>
/// The lines of one message from a host (ADR-756), as its client takes them. A client reads its host leniently (<see cref="NetSerializer.Deserialize"/>),
/// so a line may lack parts, and one turning the client away may come from another version, whose tables have other lines. A line also holds other
/// lines: a hostile host could send one that holds itself, or lines that each write the one before twice, which no computer's memory can write out.
/// So a line is measured before anything keeps it. The lines of a message share one allowance and every step of measuring uses some of it, so the
/// time a message takes is bounded too, whatever its lines are like and however many they are.
/// </summary>
internal sealed class HostLines
{
    /// <summary>The characters the lines of one message may take written out: far more than a map's author gives them.</summary>
    private const int MostCharacters = 1 << 18;

    /// <summary>How many lines may lie in each other: twice the most the game writes (a pause that says of every colour why it waits).</summary>
    private const int MostNested = 24;

    private readonly Dictionary<string, Row> _rows = new(StringComparer.Ordinal);
    private int _room = MostCharacters;

    /// <summary>The line when this computer can write it out in its own words; null otherwise, and the caller says something plainer.</summary>
    public KeyedLine? Known(KeyedLine? line) => line is not null && CanBeWritten([line]) && HasKeys(line) ? line : null;

    /// <summary>Whether the lines have all their parts and, after the message's lines before them, still fit in its allowance, in any language.</summary>
    public bool CanBeWritten(IEnumerable<KeyedLine?> lines) => lines.All(l => Fits(l, 0));

    /// <summary>Whether the line, <paramref name="depth"/> lines deep, fits in what is left of the allowance; it uses that up.</summary>
    private bool Fits([NotNullWhen(true)] KeyedLine? line, int depth)
    {
        if (line is not { Key: not null, Arguments: not null } || depth > MostNested)
        {
            return false;
        }

        var row = RowOf(line.Key);
        _room -= 1 + row.Length;
        foreach (var argument in line.Arguments)
        {
            if (argument is not { Name: not null })
            {
                return false;
            }

            // A row that names an argument twice writes all that is in it twice; one it does not name is written out all the same.
            for (var times = row.Uses.GetValueOrDefault(argument.Name, 1); times > 0; times--)
            {
                _room -= 1 + argument.Name.Length + (argument.Text?.Length ?? 0);
                if (_room < 0 || (argument.Line is not null && !Fits(argument.Line, depth + 1)))
                {
                    return false;
                }
            }
        }

        return _room >= 0;
    }

    /// <summary>What the key's line takes at the most, worked out once in a message: of its forms in every language, or of the key itself where no table has it.</summary>
    private Row RowOf(string key)
    {
        if (_rows.TryGetValue(key, out var known))
        {
            return known;
        }

        string[] forms = [.. Texts.Catalog.Languages.SelectMany(l => Texts.Catalog.Table(l).Forms(key)?.Values ?? [])];
        var uses = forms.SelectMany(f => f.Split('{').Skip(1).Select(part => part.Split('}')[0]).CountBy(name => name))
            .GroupBy(use => use.Key, use => use.Value, StringComparer.Ordinal)
            .ToDictionary(times => times.Key, times => times.Max(), StringComparer.Ordinal);
        return _rows[key] = new Row(forms.Select(f => f.Length).DefaultIfEmpty(key.Length).Max(), uses);
    }

    private static bool HasKeys(KeyedLine line) =>
        Texts.Catalog.Table(TextCatalog.English).Has(line.Key) && line.Arguments.All(a => a.Line is null || HasKeys(a.Line));

    /// <param name="Length">The characters of the longest form.</param>
    /// <param name="Uses">How often each <c>{name}</c> stands in the form that has it most.</param>
    private sealed record Row(int Length, Dictionary<string, int> Uses);
}
