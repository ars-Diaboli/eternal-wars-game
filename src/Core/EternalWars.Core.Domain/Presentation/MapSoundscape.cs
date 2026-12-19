using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using static EternalWars.Core.Domain.Presentation.AmbienceBed;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Linear gain and left (−1) to right (+1) placement of one family of nearby sounds.</summary>
public readonly record struct LocalVoice(AmbienceBed Bed, float Gain, float Pan);

/// <summary>
/// A listener on the ground under the strategy camera (ADR-641). Sample only when the view changes.
/// A river, forest or town can cover many cells. Their contributions pull the sound towards the nearest
/// audible part, but a long river plays just once and never gets louder than its closest reach.
/// </summary>
public sealed class MapSoundscape
{
    public const int Limit = 4;
    private const int Radius = 10;
    private readonly Source[] _sources = new Source[Enum.GetValues<AmbienceBed>().Length];
    private readonly LocalVoice[] _voices = new LocalVoice[Limit];
    private int _count;

    private struct Source
    {
        public float Peak;
        public float Weight;
        public float Direction;
    }

    public TerrainMix Ground { get; private set; } = TerrainMix.Of(0);
    public ReadOnlySpan<LocalVoice> Voices => _voices.AsSpan(0, _count);

    /// <summary>Camera focus and horizontal right axis in tile space, zoom 1 at travel distance.</summary>
    public void Listen(GameState state, PlayerId? viewer, int level, Vector2 focus, Vector2 right, float zoom, MapLayer hidden = MapLayer.None)
    {
        ArgumentNullException.ThrowIfNull(state);
        var map = state.Map;
        bool Explored(MapPosition at) => viewer is not { } player || state.Fog.IsExplored(player, at);
        Func<MapPosition, bool> known = Explored;
        zoom = Math.Clamp(zoom, .4f, 2.7f);
        var radius = Math.Clamp((int)MathF.Round(8f / zoom), 4, Radius);
        Ground = (hidden & MapLayer.Terrain) == 0
            ? TerrainMix.Around(map, level, focus.X, focus.Y, radius, step: 1, known: known) : TerrainMix.Of(level);
        var detail = Math.Clamp((zoom - .25f) * .98f, .14f, 1f) * Ambience.SnowDamping(Ground);
        var centre = new MapPosition((int)MathF.Round(focus.X), (int)MathF.Round(focus.Y), level);
        Array.Clear(_sources);
        for (var y = -Radius; y <= Radius; y++)
        {
            for (var x = -Radius; x <= Radius; x++)
            {
                var at = centre.Offset(x, y);
                var offset = new Vector2(at.X, at.Y) - focus;
                var distance = offset.LengthSquared();
                if (distance >= Radius * Radius || !map.Contains(at) || !Explored(at))
                {
                    continue;
                }

                var pan = Math.Clamp(Vector2.Dot(offset, right) * Math.Min(zoom, 1.65f) / 6f, -.86f, .86f);
                var rolloff = 1f - (distance / (Radius * Radius));
                var gain = detail * rolloff * rolloff / (1f + (.039f * distance * zoom));
                if (level == 0 && (hidden & MapLayer.Terrain) == 0)
                {
                    switch (map.GetTerrain(at))
                    {
                        case TerrainType.ForestFloor: Add(Leaves, gain * .46f, pan); break;
                        case TerrainType.Sand or TerrainType.Wasteland: Add(Sand, gain * .44f, pan); break;
                        case TerrainType.Rock or TerrainType.Highlands or TerrainType.RockyGround: Add(Scree, gain * .42f, pan); break;
                    }
                }

                if ((hidden & MapLayer.Terrain) == 0 && map.GetTerrain(at) == TerrainType.Lava)
                {
                    Add(Lava, gain * .59f, pan);
                }

                if ((hidden & MapLayer.Rivers) == 0 && map.GetRiver(at) is not RiverType.None)
                {
                    Channel(map, at, gain, pan, known, (hidden & MapLayer.Roads) == 0);
                }

                // No activity from a remembered business, even on explored ground. Never consult
                // the live object index on another player's behalf.
                var definition = viewer is { } owner
                    ? state.Fog.IsInSight(owner, at) && state.Memory.At(owner, at) is { } seen &&
                        !MapReactions.IdleMine(seen) ? seen.Definition : null
                    : state.ObjectCellAt(at)?.Object.Definition;
                if (definition is not null && (hidden & MapLayers.Of(definition.Kind)) == 0)
                {
                    Site(definition, gain, pan, level);
                }
            }
        }

        SelectVoices();
    }

    private static readonly Dictionary<MapObjectKind, (AmbienceBed Bed, float Strength)> Sites = new()
    {
        [MapObjectKind.Town] = (Settlement, .66f),
        [MapObjectKind.Marketplace] = (Settlement, .53f),
        [MapObjectKind.MapTavern] = (Settlement, .58f),
        [MapObjectKind.Mine] = (Hammer, .69f),
        [MapObjectKind.WarMachineFactory] = (Hammer, .75f),
        [MapObjectKind.TwoWayGate] = (AmbienceBed.Magic, .48f),
        [MapObjectKind.OneWayGateEntrance] = (AmbienceBed.Magic, .48f),
        [MapObjectKind.OneWayGateExit] = (AmbienceBed.Magic, .48f),
        [MapObjectKind.Shrine] = (AmbienceBed.Magic, .42f),
        [MapObjectKind.MagiEye] = (AmbienceBed.Magic, .4f),
        [MapObjectKind.MagiWindow] = (AmbienceBed.Magic, .4f),
    };

    private void Site(MapObjectDefinition site, float gain, float pan, int level)
    {
        if (site.Becomes is not null)
        {
            return; // abandoned mine
        }

        if (Sites.TryGetValue(site.Kind, out var sound))
        {
            Add(sound.Bed, gain * sound.Strength, pan);
        }
        else if (level == 0 && MapLayers.Of(site.Kind) == MapLayer.Scenery)
        {
            switch (SceneryTable.KindSpan(site))
            {
                case "mountain": Add(Scree, gain * .56f, pan); break;
                case "tree" or "forest": Add(Leaves, gain * .54f, pan); break;
            }
        }
        else
        {
            switch (site.Id)
            {
                case BuiltInMapObjects.Windmill: Add(Windmill, gain * .79f, pan); break;
                case BuiltInMapObjects.WaterWheel: Add(WaterWheel, gain * .83f, pan); break;
                case BuiltInMapObjects.MysticalGarden or BuiltInMapObjects.MagicWell or BuiltInMapObjects.FountainOfMagic:
                    Add(AmbienceBed.Magic, gain * .42f, pan);
                    break;
            }
        }
    }

    private void Channel(AdventureMap map, MapPosition at, float gain, float pan, Func<MapPosition, bool> explored, bool roads)
    {
        var water = map.GetRiver(at);
        if (water == RiverType.Lava)
        {
            Add(Lava, gain * .66f, pan);
            return;
        }

        var strength = water switch { RiverType.Icy => .32f, RiverType.Muddy => .51f, _ => .63f };
        Add(River, gain * strength, pan);
        // Use the authored slope between known banks. The rendered curve and smoothed
        // shoreline sample the surrounding tiles, which may still be under the shroud.
        if ((roads && map.GetRoad(at) != RoadType.None) || !RiverReach.DryBank(map, at))
        {
            return;
        }

        var high = map.GroundHeightAt(at);
        var known = true;
        var coast = false;
        for (var i = 0; i < PathLinks.Directions.Count; i++)
        {
            var (dx, dy) = PathLinks.Directions[i];
            var next = at.Offset(dx, dy);
            if (!map.Contains(next))
            {
                continue;
            }

            if (!explored(next))
            {
                known = false;
                continue;
            }

            coast |= map.GetTerrain(next) is TerrainType.Water or TerrainType.ShallowWater;
            if (map.GetRiver(next) != water || (roads && map.GetRoad(next) != RoadType.None) || !RiverReach.DryBank(map, next))
            {
                continue;
            }

            if (dx != 0 && dy != 0 && (!Clear(at.Offset(dx, 0)) || !Clear(at.Offset(0, dy))))
            {
                continue;
            }

            if (high - map.GroundHeightAt(next) >= RiverReach.CascadeDescent)
            {
                Add(Waterfall, gain * .92f, pan);
                return;
            }
        }

        if (coast && known && high > .42f && RiverReach.Outlet(map, at, roads) is not null)
        {
            Add(Waterfall, gain * .82f, pan);
        }

        bool Clear(MapPosition tile) => explored(tile) && map.GetRiver(tile) == RiverType.None;
    }

    private void Add(AmbienceBed bed, float gain, float pan)
    {
        ref var source = ref _sources[(int)bed];
        source.Peak = Math.Max(source.Peak, gain);
        var weight = gain * gain;
        source.Weight += weight;
        source.Direction += weight * pan;
    }

    private void SelectVoices()
    {
        _count = 0;
        var power = 0f;
        for (var i = 0; i < _sources.Length; i++)
        {
            var source = _sources[i];
            if (source.Peak < .025f)
            {
                continue;
            }

            var rank = _count;
            while (rank > 0 && _voices[rank - 1].Gain < source.Peak)
            {
                if (rank < Limit)
                {
                    _voices[rank] = _voices[rank - 1];
                }

                rank--;
            }

            if (rank < Limit)
            {
                _voices[rank] = new((AmbienceBed)i, source.Peak, source.Direction / source.Weight);
                _count = Math.Min(Limit, _count + 1);
            }
        }

        foreach (var voice in Voices)
        {
            power += voice.Gain * voice.Gain;
        }

        var trim = 1f / MathF.Sqrt(Math.Max(1f, power));
        for (var i = 0; i < _count; i++)
        {
            _voices[i] = _voices[i] with { Gain = _voices[i].Gain * trim };
        }
    }
}
