using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One RGBA sample per tile, filtered across the actual relief. Resolve after object batches change
/// so a guard never erases a mine apron and hidden objects leave no mark (ADR-605).</summary>
internal sealed class ObjectGround
{
    private readonly HashSet<MapPosition> _dirty = [];
    private readonly Image _image;
    private readonly ImageTexture _texture;
    private readonly ShaderMaterial _material;
    private readonly Dictionary<MapObjectId, (Vector2 From, Vector2 To)> _approaches = [];
    private ImageTexture? _tracks;
    private bool _tracksChanged;
    private readonly Dictionary<MapObjectDefinition, Color> _marks = new(ReferenceEqualityComparer.Instance);
    private static readonly Dictionary<MapObjectKind, Color> SiteMaterials = new()
    {
        [MapObjectKind.Monster] = default,
        [MapObjectKind.Obelisk] = new(0.7f, 0, 0.75f, 0),
        [MapObjectKind.Shrine] = new(0.7f, 0, 0.75f, 0),
    };

    public ObjectGround(AdventureMap map, ShaderMaterial material)
    {
        _material = material;
        _image = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.Rgba8);
        _image.Fill(default);
        _texture = ImageTexture.CreateFromImage(_image);
        material.SetShaderParameter("object_ground", _texture);
        material.SetShaderParameter("dirt_id", (int)TerrainType.Dirt);
    }

    public void Mark(MapPosition tile) => _dirty.Add(tile);

    public void SetApproach(MapObjectId id, (Vector2 From, Vector2 To)? path)
    {
        if (path is not { } link)
        {
            _tracksChanged |= _approaches.Remove(id);
        }
        else if (!_approaches.TryGetValue(id, out var previous) || previous != link)
        {
            _approaches[id] = link;
            _tracksChanged = true;
        }
    }

    // Narrow footpaths need finer sampling than the footprints. Only allocate on levels with
    // connected hamlets. Max coverage keeps overlapping approaches independent of reveal order.
    private void UploadTracks(AdventureMap map)
    {
        _tracksChanged = false;
        _material.SetShaderParameter("has_tracks", _approaches.Count > 0);
        if (_approaches.Count == 0)
        {
            return;
        }

        const int samples = 6;
        var width = map.Width * samples;
        var height = map.Height * samples;
        var data = new byte[width * height];
        foreach (var (from, to) in _approaches.Values)
        {
            var centre = Vector2.One * ((samples - 1) * 0.5f);
            var start = (from * samples) + centre;
            var end = (to * samples) + centre;
            var left = Math.Max(0, Mathf.FloorToInt(Math.Min(start.X, end.X)) - 2);
            var top = Math.Max(0, Mathf.FloorToInt(Math.Min(start.Y, end.Y)) - 2);
            var right = Math.Min(width - 1, Mathf.CeilToInt(Math.Max(start.X, end.X)) + 2);
            var bottom = Math.Min(height - 1, Mathf.CeilToInt(Math.Max(start.Y, end.Y)) + 2);
            for (var y = top; y <= bottom; y++)
            {
                for (var x = left; x <= right; x++)
                {
                    var point = new Vector2(x, y);
                    var distance = point.DistanceTo(Geometry2D.GetClosestPointToSegment(point, start, end));
                    var index = (y * width) + x;
                    data[index] = Math.Max(data[index], (byte)(255 * (1 - Mathf.SmoothStep(0.35f, 1.65f, distance))));
                }
            }
        }

        using var image = Image.CreateFromData(width, height, false, Image.Format.R8, data);
        if (_tracks is null)
        {
            _tracks = ImageTexture.CreateFromImage(image);
            _material.SetShaderParameter("yard_tracks", _tracks);
        }
        else
        {
            _tracks.Update(image);
        }
    }

    public void Upload(AdventureMap map, DrawnObjectTiles tiles, Dictionary<MapObjectId, KnownObject> objects)
    {
        if (_tracksChanged)
        {
            UploadTracks(map);
        }

        var changed = false;
        foreach (var tile in _dirty)
        {
            if (!map.Contains(tile))
            {
                continue;
            }

            var colour = default(Color);
            if ((tiles.CoveredEntrance(tile) ?? tiles.At(tile)) is { } id && objects.TryGetValue(id, out var known)
                && map.GetTerrain(tile) is not (TerrainType.Water or TerrainType.ShallowWater))
            {
                if (!_marks.TryGetValue(known.Definition, out colour))
                {
                    _marks[known.Definition] = colour = MarkOf(known.Definition);
                }
            }

            if (_image.GetPixel(tile.X, tile.Y) != colour)
            {
                _image.SetPixel(tile.X, tile.Y, colour);
                changed = true;
            }
        }

        _dirty.Clear();
        if (changed)
        {
            _texture.Update(_image);
        }
    }

    // Work yards, woodland litter and scree. Collectables leave the surface unchanged.
    private static Color MarkOf(MapObjectDefinition definition)
    {
        if (MapObjectsView.IsCollectable(definition.Kind))
        {
            return default;
        }

        if (MapObjectKinds.Get(definition.Kind).Entrance == MapObjectKinds.EntranceRole.ResourceSite)
        {
            return new Color(1, 0, 0.6f, 0);
        }

        if (MapLayers.Of(definition.Kind) != MapLayer.Scenery)
        {
            return SiteMaterials.GetValueOrDefault(definition.Kind, new Color(1, 0, 0, 0));
        }

        return SceneryTable.KindOf(definition) switch
        {
            "hamlet" or "farmyard" => new Color(1, 0, 0, 0),
            "ruins" or "graveyard" or "wall" => new Color(0.65f, 0, 0.8f, 0),
            "tree" or "forest" or "thicket" or "treeline" or "deadwood" or "dead-tree" => new Color(0, 1, 0, 0),
            "rock" or "mountain" or "butte" or "outcrop" or "tor" or "pillars" => new Color(0, 0, 1, 0),
            _ => default,
        };
    }
}
