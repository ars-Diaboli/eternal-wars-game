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
    private sealed class Woods(MapObjectsView owner)
    {
        private readonly ForestCanopy _canopy = new();
        private readonly HashSet<MapObjectId> _planted = [];
        private readonly HashSet<MapPosition> _banks = [];
        private Func<MapPosition, bool> _explored = null!;
        private bool _showRivers;
        private readonly Dictionary<MapObjectId, IReadOnlyList<(SceneryModel Model, Transform3D Place, float Brightness)>> _newWoods = [];

        public static bool IsWood(KnownObject known) =>
            known.Definition.Dressing == Core.Domain.Objects.SceneryTreatment.Wood;

        public void Add(KnownObject known, IEnumerable<MapPosition> tiles, IReadOnlyList<(SceneryModel Model, Transform3D Place, float Brightness)> dressed)
        {
            _planted.Add(known.Id);
            foreach (var tile in tiles)
            {
                _canopy.Plant(tile, known.Id);
            }

            _newWoods[known.Id] = dressed;
            owner.QueueUpload();
        }

        public void Forget(MapObjectId id)
        {
            _planted.Remove(id);
            _newWoods.Remove(id);
        }

        // A ground edit changes placement, snow and banks, but leaves the footprint and
        // neighbouring crown sizes intact. Keep the canopy and spatial indices in place.
        public bool Reground(KnownObject known)
        {
            if (!_planted.Contains(known.Id) || owner._scenery.Dress(owner._context.State.Map, known) is not { } dressed)
            {
                return false;
            }

            foreach (var tile in owner._tilesOf[known.Id])
            {
                owner.Ground?.Mark(tile);
                owner._yards.MarkYard(tile);
            }

            _newWoods[known.Id] = dressed;
            _canopy.MarkChanged(known.Id);
            owner.QueueUpload();
            return true;
        }

        public void Remove(MapPosition tile, MapObjectId id)
        {
            _canopy.Remove(tile, id);
            _banks.Remove(tile);
        }

        private bool BesideWater(MapPosition tile) =>
            owner._context.State.Map.Contains(tile) && ForestCanopy.BesideWater(owner._context.State.Map, tile, _showRivers, _explored);

        public void ShowRiverBanks()
        {
            if (_showRivers != owner._context.Shows(MapLayer.Rivers))
            {
                _showRivers = owner._context.Shows(MapLayer.Rivers);
                foreach (var wood in owner._drawn.Values.Where(IsWood))
                {
                    RefreshBank(wood.Id);
                }
            }
        }

        public void RefreshBank(MapObjectId id)
        {
            foreach (var tile in owner._tilesOf[id])
            {
                if (BesideWater(tile) != _banks.Contains(tile))
                {
                    _canopy.MarkChanged(id);
                    owner.QueueUpload();
                    return;
                }
            }
        }

        // Terrain edits already redraw nearby objects. A newly explored river or a painted channel
        // need only refresh the pieces touching it. The caller also handles hiding the river layer.
        public void FollowWoods(IEventSubscriber events)
        {
            _showRivers = owner._context.Shows(MapLayer.Rivers);
            _explored = owner._context.IsExplored;
            void BanksChanged(IReadOnlyList<MapPosition> tiles, bool reveal)
            {
                var map = owner._context.State.Map;
                foreach (var tile in tiles)
                {
                    if (tile.Level == owner._level && map.Contains(tile) && (!reveal || map.GetTerrain(tile) is TerrainType.Water or TerrainType.ShallowWater
                        || map.GetRiver(tile) is RiverType.Clear or RiverType.Muddy))
                    {
                        _canopy.MarkNeighbours(tile);
                    }
                }

                if (_canopy.Changed.Count > 0)
                {
                    owner.QueueUpload();
                }
            }

            owner.SubscribeWhileInTree<TilesRevealed>(events, e =>
            {
                if (e.Player == owner._context.Viewer)
                {
                    BanksChanged(e.Positions, true);
                }
            });
            owner.SubscribeWhileInTree<RiversPainted>(events, e => BanksChanged(e.Positions, false));
        }

        // Let the viewer's whole set of known pieces settle before sizing crowns across their seams.
        // Keep the original placements only until upload. A later edge edit affects just its neighbours.
        public void DrawWoods()
        {
            if (_canopy.Changed.Count == 0)
            {
                return;
            }

            foreach (var id in _canopy.Changed)
            {
                if (!owner._drawn.TryGetValue(id, out var known) || !IsWood(known))
                {
                    continue;
                }

                var dressed = _newWoods.GetValueOrDefault(id) ?? owner._scenery.Dress(owner._context.State.Map, known);
                if (dressed is null)
                {
                    continue;
                }

                var cells = owner._cells[id];
                foreach (var (batch, slot) in cells)
                {
                    batch.Remove(slot);
                }

                cells.Clear();
                foreach (var (art, place, brightness) in dressed)
                {
                    var tile = MapSpace.ToMap(place.Origin, owner._level);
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
                    if (bank && !SnowCover.Frozen(owner._context.State.Map.GetTerrain(tile)))
                    {
                        tint *= new Color(0.90f, 1f, 0.96f);
                    }

                    owner.AddArt(art, SceneryFit.Resize(art, place, width, height), tint, cells);
                }
            }

            _canopy.ClearChanges();
            _newWoods.Clear();
        }
    }
}
