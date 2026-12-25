using System.Globalization;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;

namespace EternalWars.Tools.Maps;

/// <summary>
/// Gets maps ready for pictures from the game's camera (<c>tools/map-pictures.ps1</c>): the opening messages would cover the view, and the hero
/// that stands in the middle of it needs a free tile.
/// </summary>
internal static class Views
{
    /// <summary>
    /// Writes a copy of every map the views name, without its players' events, and returns the views with each tile moved to the nearest free one.
    /// A view is <c>map:x,y[,level][:wheel]</c>.
    /// </summary>
    public static List<string> Prepare(string folder, string copies, List<string> views)
    {
        Directory.CreateDirectory(copies);
        var maps = new Dictionary<string, HashSet<MapPosition>>(StringComparer.Ordinal);
        var prepared = new List<string>();
        foreach (var view in views)
        {
            var parts = view.Split(':');
            if (parts.Length is < 2 or > 3 || parts[1].Split(',').Select(n => int.TryParse(n, CultureInfo.InvariantCulture, out var number) ? number : -1).ToList() is not [>= 0, >= 0, ..] at)
            {
                throw new ArgumentException($"'{view}' is no view (map:x,y[,level][:wheel]).", nameof(views));
            }

            if (!maps.TryGetValue(parts[0], out var free))
            {
                maps[parts[0]] = free = Copy(Path.Combine(folder, parts[0] + MapSerializer.FileExtension), Path.Combine(copies, parts[0] + MapSerializer.FileExtension));
            }

            var wanted = new MapPosition(at[0], at[1], at.Count > 2 ? at[2] : 0);
            var tile = free.Where(p => p.Level == wanted.Level).OrderBy(p => Math.Abs(p.X - wanted.X) + Math.Abs(p.Y - wanted.Y)).ThenBy(p => p.Y).ThenBy(p => p.X).First();
            prepared.Add($"{parts[0]}:{tile.X},{tile.Y},{tile.Level}:{(parts.Length > 2 ? parts[2] : "0")}");
        }

        return prepared;
    }

    /// <summary>The copy without the players' events, and the map's free tiles.</summary>
    private static HashSet<MapPosition> Copy(string file, string copy)
    {
        var document = MapSerializer.Load(file);
        MapSerializer.Save(document with { Events = document.Events is { } events ? events with { Events = [.. events.Events.Where(e => e.Kind != MapEventKind.Player)] } : null }, copy);
        var state = MapConverter.ToGameState(document);
        var taken = state.Objects.SelectMany(o => o.OccupiedCells()).Select(c => c.Position).ToHashSet();
        return Enumerable.Range(0, state.Map.Levels).SelectMany(state.Map.Positions).Where(p => state.Terrains.IsPassable(state.Map.GetTerrain(p)) && !taken.Contains(p)).ToHashSet();
    }
}
