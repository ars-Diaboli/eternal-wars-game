using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class MapObjectsView
{
    private readonly ForestCanopy _canopy = new();
    private readonly HashSet<MapPosition> _banks = [];
    private Func<MapPosition, bool> _explored = null!;
    private bool _showRivers;
    private readonly Dictionary<MapObjectId, IReadOnlyList<(SceneryModel Model, Transform3D Place, float Brightness)>> _newWoods = [];

    private static bool IsWood(KnownObject known) =>
        known.Definition.Id.StartsWith("scenery.tree.", StringComparison.Ordinal) ||
        known.Definition.Id.StartsWith("scenery.forest.", StringComparison.Ordinal);

    private bool BesideWater(MapPosition tile) =>
        _context.State.Map.Contains(tile) && ForestCanopy.BesideWater(_context.State.Map, tile, _showRivers, _explored);

    private void ShowRiverBanks()
    {
        if (_showRivers != _context.Shows(MapLayer.Rivers))
        {
            _showRivers = _context.Shows(MapLayer.Rivers);
            foreach (var wood in _drawn.Values.Where(IsWood))
            {
                RefreshBank(wood.Id);
            }
        }
    }

    private void RefreshBank(MapObjectId id)
    {
        foreach (var tile in _tilesOf[id])
        {
            if (BesideWater(tile) != _banks.Contains(tile))
            {
                _canopy.MarkChanged(id);
                QueueUpload();
                return;
            }
        }
    }

    // Terrain edits already redraw nearby objects. A newly explored river or a painted channel
    // need only refresh the pieces touching it. The caller also handles hiding the river layer.
    private void FollowWoods(IEventSubscriber events)
    {
        _showRivers = _context.Shows(MapLayer.Rivers);
        _explored = _context.IsExplored;
        void BanksChanged(IReadOnlyList<MapPosition> tiles, bool reveal)
        {
            var map = _context.State.Map;
            foreach (var tile in tiles)
            {
                if (tile.Level == _level && map.Contains(tile) && (!reveal || map.GetTerrain(tile) is TerrainType.Water or TerrainType.ShallowWater
                    || map.GetRiver(tile) is RiverType.Clear or RiverType.Muddy))
                {
                    _canopy.MarkNeighbours(tile);
                }
            }

            if (_canopy.Changed.Count > 0)
            {
                QueueUpload();
            }
        }

        this.SubscribeWhileInTree<TilesRevealed>(events, e =>
        {
            if (e.Player == _context.Viewer)
            {
                BanksChanged(e.Positions, true);
            }
        });
        this.SubscribeWhileInTree<RiversPainted>(events, e => BanksChanged(e.Positions, false));
    }

    // Let the viewer's whole set of known pieces settle before sizing crowns across their seams.
    // Keep the original placements only until upload. A later edge edit affects just its neighbours.
    private void DrawWoods()
    {
        if (_canopy.Changed.Count == 0)
        {
            return;
        }

        foreach (var id in _canopy.Changed)
        {
            if (!_drawn.TryGetValue(id, out var known) || !IsWood(known))
            {
                continue;
            }

            var dressed = _newWoods.GetValueOrDefault(id) ?? _scenery.Dress(_context.State.Map, known);
            if (dressed is null)
            {
                continue;
            }

            var cells = _cells[id];
            foreach (var (batch, slot) in cells)
            {
                batch.Remove(slot);
            }

            cells.Clear();
            foreach (var (art, place, brightness) in dressed)
            {
                var tile = MapSpace.ToMap(place.Origin, _level);
                var bank = BesideWater(tile);
                if (bank)
                {
                    _banks.Add(tile);
                }
                else
                {
                    _banks.Remove(tile);
                }

                var (width, height) = _canopy.Growth(tile, bank);
                var tint = new Color(brightness, brightness, brightness);
                if (bank && !SnowCover.Frozen(_context.State.Map.GetTerrain(tile)))
                {
                    tint *= new Color(0.90f, 1f, 0.96f);
                }

                AddArt(art, SceneryFit.Resize(art, place, width, height), tint, cells);
            }
        }

        _canopy.ClearChanges();
        _newWoods.Clear();
    }
}
