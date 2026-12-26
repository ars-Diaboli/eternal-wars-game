using System.Globalization;
using System.Text.RegularExpressions;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Editing;

/// <summary>
/// The editor's Go to (Ctrl+G, ADR-261): what fits a typed text, as links the editor shows and selects (<see cref="MapLink"/>). Two numbers
/// ("12, 7" or "12 7"), and a third for the level, are a tile of the map; the shown level when no third is typed. Any text is also searched
/// among the names of the map's heroes, named objects (a town always has a name) and map events with a cell, ranked as the command palette
/// ranks commands (<see cref="CommandSearch"/>); an empty text lists them all. "#12" is the object and the hero whose id is 12, named or
/// not (the ids the inspector and the problems show). The tile or the id comes first. Find on the map (Ctrl+F) also searches the kinds
/// of the map's objects: "gold mine" lists every gold mine, named or not, after the names.
/// </summary>
public static partial class MapGoTo
{
    /// <summary>The most it offers.</summary>
    public const int MaxResults = 50;

    /// <summary>
    /// What fits <paramref name="query"/> in <paramref name="state"/>, the best first; <paramref name="level"/> is the shown level. With
    /// <paramref name="kinds"/> (Find on the map) a typed text also finds the objects whose kind it names.
    /// </summary>
    public static IReadOnlyList<MapLink> Find(GameState state, string query, int level, bool kinds = false)
    {
        ArgumentNullException.ThrowIfNull(state);
        query ??= "";
        var results = new List<MapLink>();
        if (Tile(state.Map, query, level) is { } tile)
        {
            results.Add(new MapLink(Texts.Line("editor.goto.tile", ("place", Where(state.Map, tile))), tile));
        }

        results.AddRange(ById(state, query));

        var named = Named(state);
        results.AddRange(CommandSearch.Find(query.Trim(), [.. named.Select(n => Texts.Shown(n.Name))]).Select(i => named[i].Link));
        if (kinds && !string.IsNullOrWhiteSpace(query))
        {
            var listed = results.Select(r => r.Object).OfType<MapObjectId>().ToHashSet();
            results.AddRange(OfKind(state, query.Trim()).Where(l => !listed.Contains(l.Object!.Value)));
        }

        return [.. results.Take(MaxResults)];
    }

    /// <summary>The objects whose kind (their definition's name) fits <paramref name="query"/>: the best-fitting kind first, each in the map's order.</summary>
    private static IEnumerable<MapLink> OfKind(GameState state, string query)
    {
        var map = state.Map;
        var byKind = state.Objects.GroupBy(o => o.Definition.Name, StringComparer.Ordinal).ToList();
        foreach (var index in CommandSearch.Find(query, [.. byKind.Select(g => Texts.Shown(g.Key))]))
        {
            foreach (var found in byKind[index].OrderBy(o => o.Id.Value))
            {
                var name = found.Name is { } own && own != found.Definition.Name ? $"{Texts.Shown(own)} ({Texts.Shown(found.Definition.Name)})" : found.Definition.Name;
                yield return new MapLink(Texts.Line("editor.goto.object", ("object", name), ("place", Where(map, found.VisitPosition))),
                    found.VisitPosition, found.Id);
            }
        }
    }

    /// <summary>
    /// The tile <paramref name="query"/> names: "x, y" or "x y" on <paramref name="level"/>, or "x, y, level"; null when it is not two or
    /// three numbers or the tile is off the map.
    /// </summary>
    public static MapPosition? Tile(AdventureMap map, string query, int level)
    {
        ArgumentNullException.ThrowIfNull(map);
        var match = Coordinates().Match(query ?? "");
        if (!match.Success)
        {
            return null;
        }

        int Number(int group) => int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
        var tile = new MapPosition(Number(1), Number(2), match.Groups[3].Success ? Number(3) : level);
        return map.Contains(tile) ? tile : null;
    }

    /// <summary>The object and the hero whose id "#n" names; none for any other text.</summary>
    private static IEnumerable<MapLink> ById(GameState state, string query)
    {
        var text = query.Trim();
        if (text.Length < 2 || text[0] != '#' || !int.TryParse(text[1..], NumberStyles.None, CultureInfo.InvariantCulture, out var id))
        {
            yield break;
        }

        var map = state.Map;
        if (state.Objects.FirstOrDefault(o => o.Id.Value == id) is { } found)
        {
            yield return new MapLink(Texts.Line("editor.goto.id-object", ("id", id), ("object", found.Name ?? found.Definition.Name),
                ("place", Where(map, found.VisitPosition))), found.VisitPosition, found.Id);
        }

        if (state.Heroes.FirstOrDefault(h => h.Id.Value == id) is { } hero)
        {
            yield return new MapLink(Texts.Line("editor.goto.id-hero", ("id", id), ("hero", hero.Name), ("place", Where(map, hero.Position))),
                hero.Position, Hero: hero.Id);
        }
    }

    /// <summary>The heroes, the named objects and the events with a cell, with their links, in the map's order.</summary>
    private static List<(string Name, MapLink Link)> Named(GameState state)
    {
        var map = state.Map;
        var named = new List<(string Name, MapLink Link)>();
        named.AddRange(state.Heroes.Select(h => (h.Name, new MapLink(Texts.Line("editor.goto.hero", ("hero", h.Name),
            ("place", Where(map, h.Position))), h.Position, Hero: h.Id))));
        named.AddRange(state.Objects
            .Where(o => o.Name is not null)
            .Select(o => (o.Name!, new MapLink(Texts.Line("editor.goto.named-object", ("name", o.Name), ("object", o.Definition.Name),
                ("place", Where(map, o.VisitPosition))), o.VisitPosition, o.Id))));
        var cells = state.MapEvents.Set.Cells;
        foreach (var definition in state.MapEvents.Set.Events)
        {
            if (cells.FirstOrDefault(c => c.Event == definition.Name) is { } cell)
            {
                named.Add((definition.Name, new MapLink(Texts.Line("editor.goto.event", ("event", definition.Name),
                    ("place", Where(map, cell.Position))), cell.Position)));
            }
        }

        return named;
    }

    /// <summary>"12, 7", and "underground" on a map's second level.</summary>
    private static string Where(AdventureMap map, MapPosition position) =>
        map.Levels == 1 ? Texts.Line("editor.place.tile", ("x", position.X), ("y", position.Y))
        : position.Level == 0 ? Texts.Line("editor.place.on-surface", ("x", position.X), ("y", position.Y))
        : Texts.Line("editor.place.underground", ("x", position.X), ("y", position.Y));

    // ASCII digits only: \d also takes other scripts' digits, which int.Parse refuses.
    [GeneratedRegex(@"^\s*([0-9]{1,3})\s*[,\s]\s*([0-9]{1,3})(?:\s*[,\s]\s*([0-9]))?\s*$")]
    private static partial Regex Coordinates();
}
