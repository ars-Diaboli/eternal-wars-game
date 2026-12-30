using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Tools.Maps;

internal sealed partial class Composer
{
    private readonly HashSet<int> _fixedScenery = [];
    private readonly HashSet<MapPosition> _approaches = [];

    /// <summary>Keep a local path clear of scatter when fitting sites to an existing recipe.</summary>
    public void KeepApproach(int x, int y, int level = 0) => _approaches.Add(new MapPosition(x, y, level));

    /// <summary>
    /// Fit the current buildings to the lots after the draw. Changing a lot during the draw would also move the
    /// treasures, roads and hand-picked scenery of the rest of the map. A mine keeps its old yard and the end
    /// of its track becomes the free tile immediately outside the new entrance.
    /// </summary>
    private void FitSites(int firstFill)
    {
        static IEnumerable<MapPosition> Cells(Placed o) =>
            o.Definition.Footprint.OccupiedCells.Select(c => o.At.Offset(c.Dx, c.Dy));

        var taken = _placed.Where(p => p.Id <= firstFill || _fixedScenery.Contains(p.Id))
            .SelectMany(Cells).Concat(_heroes.Select(h => h.At)).ToHashSet();
        foreach (var plot in _placed.Where(p => p.Definition.Footprint.HasVisit))
        {
            // Dwellings already fit their recruit. Fixed plots reserve the wider lot with the same interaction point.
            if (plot.Definition.Kind == MapObjectKind.Dwelling) continue;
            var site = Content.Objects.Get(plot.Definition.Id);
            if ((site.Footprint == plot.Definition.Footprint && !site.CanMirror && !site.CanRotate)
                || site.Kind is MapObjectKind.Mine or MapObjectKind.Deposit)
            {
                continue;
            }

            var lot = Cells(plot).ToHashSet();
            taken.ExceptWith(lot);
            var guard = _siteGuards.GetValueOrDefault(plot.Id);
            if (guard is not null) taken.Remove(guard.At);
            var fit = SiteFits(plot, site, lot, taken, guard).FirstOrDefault();
            if (fit == default)
            {
                Problems.Add($"No room for {site.Id} in the plot near {plot.Entrance}.");
                // Leave the failed plot intact for the diagnostic overview. No recipe with problems is written.
                _objects[plot.Id - 1] = _objects[plot.Id - 1] with { LegacySite = true };
                taken.UnionWith(lot);
                if (guard is not null) taken.Add(guard.At);
                continue;
            }

            var index = plot.Id - 1;
            var (at, facing, cells, post) = fit;
            taken.UnionWith(cells);
            if (guard is not null)
            {
                taken.Add(post);
                _objects[guard.Id - 1] = _objects[guard.Id - 1] with { X = post.X, Y = post.Y };
            }

            _objects[index] = _objects[index] with
            {
                X = at.X, Y = at.Y, Mirrored = facing.Mirrored ? true : null, Turns = facing.Turns == 0 ? null : facing.Turns,
            };
        }

        foreach (var cell in _approaches)
        {
            if (!Passable(cell) || !taken.Add(cell)) Problems.Add($"Cannot open the approach at {cell}.");
        }

        // Only ordinary scatter can give way. Replant each displaced piece on its own terrain if there is room nearby.
        var displaced = _placed.Skip(firstFill).Where(o => !_fixedScenery.Contains(o.Id) && Cells(o).Any(taken.Contains))
            .OrderByDescending(o => o.Definition.Footprint.OccupiedCells.Count).ToList();
        foreach (var piece in displaced)
        {
            foreach (var p in Cells(piece))
            {
                _use[p.Level][p.X, p.Y] &= ~Use.Body;
            }
        }

        var crowded = new HashSet<int>();
        foreach (var piece in displaced)
        {
            var spot = Outwards(piece.At, 16).FirstOrDefault(at => Suits(piece.Definition, at, p => !taken.Contains(p)), new MapPosition(-1, -1));
            if (spot.X == -1)
            {
                crowded.Add(piece.Id);
                continue;
            }

            taken.UnionWith(Cells(piece with { At = spot }));
            _objects[piece.Id - 1] = _objects[piece.Id - 1] with { X = spot.X, Y = spot.Y };
        }

        _objects.RemoveAll(o => crowded.Contains(o.Id));
    }

    private IEnumerable<(MapPosition At, Orientation Facing, MapPosition[] Cells, MapPosition Post)> SiteFits(
        Placed plot, MapObjectDefinition site, HashSet<MapPosition> lot, HashSet<MapPosition> taken, Placed? guard)
    {
        var mirror = new Orientation(0, mirrored: true);
        Orientation[] choices = site.CanRotate ? [default, new(1)] :
            !site.CanMirror ? [default] : (Part($"facing {plot.Id}") & 1) == 0 ? [default, mirror] : [mirror, default];
        var sameBox = site.Footprint.Width == plot.Definition.Footprint.Width && site.Footprint.Height == plot.Definition.Footprint.Height;
        // Keep the building in place when either facing fits. Otherwise try to keep the entrance on the same tile.
        foreach (var centre in Outwards(sameBox ? plot.At : plot.Entrance, 14))
        {
            foreach (var facing in choices)
            {
                var shape = site.Footprint.Oriented(facing);
                var (dx, dy) = shape.VisitOffset;
                var at = sameBox ? centre : centre.Offset(-dx, -dy);
                var entrance = at.Offset(dx, dy);
                var cells = shape.OccupiedCells.Select(c => at.Offset(c.Dx, c.Dy)).ToArray();
                if (cells.Any(p => !Passable(p) || taken.Contains(p) ||
                    (!lot.Contains(p) && (Is(p, Use.Way) || OnRoad(p) || InRiver(p))))) continue;
                if (entrance != plot.Entrance && !Around(entrance).Any(p =>
                    Passable(p) && !taken.Contains(p) && !cells.Contains(p) && Is(p, Use.Way))) continue;
                var post = guard?.At ?? default;
                if (guard is not null && (!Around(entrance).Contains(post) || cells.Contains(post)))
                {
                    var south = entrance.Offset(0, 1);
                    if (!Passable(south) || taken.Contains(south) || cells.Contains(south)) continue;
                    post = south;
                }

                yield return (at, facing, cells, post);
            }
        }
    }
}
