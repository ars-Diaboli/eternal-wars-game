using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Two RGBA pages filtered across the actual relief. Resolve after object batches change
/// so a guard never erases a mine apron and hidden objects leave no mark (ADR-605).</summary>
internal sealed class ObjectGround
{
    private readonly HashSet<MapPosition> _dirty = [];
    private readonly byte[] _marksRgba;
    private readonly int _pageBytes;
    private readonly Image _image;
    private readonly ImageTexture _texture;
    private readonly Dictionary<MapObjectDefinition, Color> _marks = new(ReferenceEqualityComparer.Instance);
    private static readonly HashSet<MapObjectKind> Settlements =
        [MapObjectKind.Town, MapObjectKind.Dwelling, MapObjectKind.MapTavern, MapObjectKind.Marketplace];
    private static readonly Dictionary<MapObjectKind, Color> SiteMaterials = new()
    {
        [MapObjectKind.Monster] = default,
        [MapObjectKind.Obelisk] = new(0.7f, 0, 0.75f, 0),
        [MapObjectKind.Shrine] = new(0.7f, 0, 0.75f, 0),
    };

    public ObjectGround(AdventureMap map, ShaderMaterial material)
    {
        Tracks = new SiteTracks(map, material);
        _pageBytes = map.Width * map.Height * 4;
        _marksRgba = new byte[2 * _pageBytes];
        _image = Image.CreateFromData(map.Width, 2 * map.Height, false, Image.Format.Rgba8, _marksRgba);
        _texture = ImageTexture.CreateFromImage(_image);
        material.SetShaderParameter("object_ground", _texture);
        material.SetShaderParameter("dirt_id", (int)TerrainType.Dirt);
    }

    public void Mark(MapPosition tile) => _dirty.Add(tile);

    public void Release()
    {
        Tracks.Release();
        _texture.Dispose();
        _image.Dispose();
    }

    public SiteTracks Tracks { get; }
    public PathStrips? Roads { get; set; }

    public void Upload(AdventureMap map, DrawnObjectTiles tiles, Dictionary<MapObjectId, KnownObject> objects)
    {
        Tracks.Upload();

        var changed = false;
        Span<byte> rgba = stackalloc byte[4];
        foreach (var tile in _dirty)
        {
            if (!map.Contains(tile))
            {
                continue;
            }

            var inhabited = false;
            var colour = default(Color);
            var treatment = SiteGround.None;
            if ((tiles.CoveredEntrance(tile) ?? tiles.At(tile)) is { } id && objects.TryGetValue(id, out var known)
                && map.GetTerrain(tile) is not (TerrainType.Water or TerrainType.ShallowWater))
            {
                inhabited = Settlements.Contains(known.Definition.Kind) || HamletYard.Supports(known.Definition.Id);
                treatment = SiteGrounding.For(known.Definition);
                if (!_marks.TryGetValue(known.Definition, out colour))
                {
                    _marks[known.Definition] = colour = MarkOf(known.Definition);
                }
            }

            Roads?.MarkHome(tile, inhabited);
            var index = ((tile.Y * map.Width) + tile.X) * 4;
            var pixel = _marksRgba.AsSpan(index, 4);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(rgba, colour.ToRgba32());
            if (!pixel.SequenceEqual(rgba))
            {
                rgba.CopyTo(pixel);
                changed = true;
            }

            // A separate mask keeps soil on dry, sea-level tiles independent of legacy yards.
            var site = _marksRgba.AsSpan(index + _pageBytes, 4);
            rgba.Clear();
            if (treatment == SiteGround.Foundation) rgba[0] = 255;
            if (treatment == SiteGround.Loose) rgba[1] = 255;
            if (!site.SequenceEqual(rgba))
            {
                rgba.CopyTo(site);
                changed = true;
            }
        }

        _dirty.Clear();
        Roads?.RefreshHomes();
        if (changed)
        {
            _image.SetData(map.Width, 2 * map.Height, false, Image.Format.Rgba8, _marksRgba);
            _texture.Update(_image);
        }
    }

    // Work yards, woodland litter and scree. Alpha admits terrain deposits around scenery.
    private static Color MarkOf(MapObjectDefinition definition)
    {
        if (SiteGrounding.For(definition) == SiteGround.Loose)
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

        // Leave grass between fruit trees and let the land reclaim abandoned plots.
        if (SceneryContact.IsOrchard(definition.Id)) return new Color(0.075f, 0.61f, 0, 1);
        if (definition.Id == "scenery.farmyard.authored-cropland-fallow") return new Color(0.18f, 0.33f, 0, 1);
        if (SceneryContact.IsField(definition.Id)) return new Color(0.48f, 0, 0, 0.25f);
        return SceneryTable.KindOf(definition) switch
        {
            "hamlet" or "farmyard" => new Color(1, 0, 0, 1),
            "ruins" or "graveyard" or "wall" => new Color(0.65f, 0, 0.8f, 1),
            "tree" or "forest" or "thicket" or "treeline" or "deadwood" or "dead-tree" => new Color(0, 1, 0, 1),
            "rock" or "mountain" or "butte" or "outcrop" or "tor" or "pillars" => new Color(0, 0, 1, 1),
            _ => new Color(0, 0, 0, 1),
        };
    }
}
