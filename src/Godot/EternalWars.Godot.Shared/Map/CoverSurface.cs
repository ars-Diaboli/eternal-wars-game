using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One filtered RGBA field for organic matter, dampness, dry wear and contact shade.
/// Workers paint disjoint tile interiors directly. A brush stroke or a reveal needs only the changed layers.</summary>
internal sealed class CoverSurface(AdventureMap map, ShaderMaterial material)
{
    private const int Samples = 3;
    private const int Channels = 4;
    private readonly int _width = map.Width * Samples;
    private readonly int _height = map.Height * Samples;
    // Match cover_soil.gdshaderinc. The outer texel on each side duplicates a neighbour
    // so hardware bilinear filtering is continuous across the 32-tile boundaries.
    private const int Chunk = CoverLayers.LayerTiles * Samples;
    private const int Edge = Chunk + 2;
    private readonly Texture2DArray _texture = new();
    private readonly List<byte[]> _uploaded = [];
    private byte[] _pixels = [];

    public void Visible(bool shown) => material.SetShaderParameter("has_cover", shown);

    public void Release() => _texture.Dispose();

    public void Allocate() => _pixels = new byte[_width * _height * Channels];

    public void Upload(HashSet<(int X, int Y)> rebuilt)
    {
        var first = _uploaded.Count == 0;
        var columns = (_width + Chunk - 1) / Chunk;
        var rows = (_height + Chunk - 1) / Chunk;
        Span<bool> dirty = stackalloc bool[columns * rows];
        dirty.Clear();
        if (!first)
        {
            foreach (var (cx, cy) in rebuilt)
            {
                CoverLayers.Mark(dirty, columns, rows, cx, cy, GroundClutterView.ChunkTiles);
            }
        }

        var layer = 0;
        for (var y = 0; y < _height; y += Chunk)
        {
            for (var x = 0; x < _width; x += Chunk, layer++)
            {
                if (first)
                {
                    _uploaded.Add(new byte[Edge * Edge * Channels]);
                }
                else if (!dirty[layer])
                {
                    continue;
                }

                if (CopyChanges(_uploaded[layer], x, y) && !first)
                {
                    using var image = Picture(_uploaded[layer]);
                    _texture.UpdateLayer(image, layer);
                }
            }
        }

        if (first)
        {
            global::Godot.Collections.Array<Image> images = [.. _uploaded.Select(Picture)];
            var error = _texture.CreateFromImages(images);
            foreach (var image in images)
            {
                image.Dispose();
            }

            if (error != Error.Ok)
            {
                throw new InvalidOperationException($"Could not create cover layers: {error}");
            }

            material.SetShaderParameter("cover_field", _texture);
        }
    }

    private static Image Picture(byte[] bytes) => Image.CreateFromData(Edge, Edge, false, Image.Format.Rgba8, bytes);

    private bool CopyChanges(byte[] bytes, int x, int y)
    {
        var changed = false;
        var left = Math.Max(0, x - 1);
        var width = Math.Min(_width, x + Chunk + 1) - left;
        var start = x == 0 ? 1 : 0;
        for (var row = 0; row < Edge && y + row <= _height; row++)
        {
            var source = ((Math.Max(0, y + row - 1) * _width) + left) * Channels;
            var incoming = _pixels.AsSpan(source, width * Channels);
            var prior = bytes.AsSpan(((row * Edge) + start) * Channels, incoming.Length);
            if (!incoming.SequenceEqual(prior))
            {
                incoming.CopyTo(prior);
                changed = true;
            }
        }

        return changed;
    }

    private int Offset(int x, int y) => ((y * _width) + x) * Samples * Channels;

    public void Clear(int x, int y)
    {
        var index = Offset(x, y);
        for (var j = 0; j < Samples; j++, index += _width * Channels)
        {
            _pixels.AsSpan(index, Samples * Channels).Clear();
        }
    }

    public void Paint(int x, int y, CoverSite site, Community colony)
    {
        var strength = colony.Strength;
        var organic = colony.Habitat switch
        {
            Habitat.Ferns or Habitat.Fungi or Habitat.Litter or Habitat.Moss => strength,
            Habitat.Brambles => strength * 0.63f,
            Habitat.Flowers => strength * 0.32f,
            _ => 0f,
        };
        var wet = Math.Clamp(-site.Relief * 2.3f, 0, 0.6f) + (colony.Habitat == Habitat.Bank ? strength * 0.5f : 0);
        var worn = Math.Clamp(site.Relief * 1.7f, 0, 0.52f) + (colony.Habitat switch
        {
            Habitat.Dry or Habitat.Gravel or Habitat.Frost => strength * 0.89f,
            _ => 0f,
        });
        var row = Offset(x, y);
        for (var j = 0; j < Samples; j++, row += _width * Channels)
        {
            for (var i = 0; i < Samples; i++)
            {
                var index = row + (i * Channels);
                var edge = (j == 0 ? site.North : j == 2 ? site.South : CoverEdge.None)
                    | (i == 0 ? site.West : i == 2 ? site.East : CoverEdge.None);
                var verge = (edge & CoverEdge.Road) != 0 ? 0.72f : (edge & CoverEdge.Stone) != 0 ? 0.42f : 0;
                var bank = (edge & (CoverEdge.Shore | CoverEdge.FreshWater)) != 0;
                _pixels[index] = Byte(organic + ((edge & CoverEdge.Woods) != 0 ? 0.55f : 0));
                _pixels[index + 1] = Byte(wet + (bank ? 0.75f : 0));
                _pixels[index + 2] = Byte(worn + verge);
                _pixels[index + 3] = 0;
            }
        }

        static byte Byte(float value) => (byte)(255 * Math.Min(value, 1));
    }

    // Share the existing soil mask. A weathered line continues between its scattered fragments.
    public void Weather(int x, int y, Remnant kind, float turn, float offset)
    {
        var (sin, cos) = MathF.SinCos(turn);
        var row = Offset(x, y);
        for (var j = 0; j < Samples; j++, row += _width * Channels)
        for (var i = 0; i < Samples; i++)
        {
            var index = row + (i * Channels);
            var cross = Math.Abs((((i - 1) * sin) + ((j - 1) * cos)) / Samples - offset);
            var wear = (byte)(255 * Math.Max(0, 1f - (2.12f * cross)));
            _pixels[index + 2] = Math.Max(_pixels[index + 2], wear);
            _pixels[index + 3] = (byte)(wear * (kind == Remnant.Wash ? .88f : .52f));
            if (kind == Remnant.Wash) _pixels[index + 1] = wear;
        }
    }

    public void Shade(int x, int y, float rootX, float rootY, float size)
    {
        var i = Math.Clamp((int)((rootX - x + 0.5f) * Samples), 0, Samples - 1);
        var j = Math.Clamp((int)((rootY - y + 0.5f) * Samples), 0, Samples - 1);
        var index = Offset(x, y) + (((j * _width) + i) * Channels) + 3;
        _pixels[index] = (byte)Math.Min(255, _pixels[index] + (int)(184 * size));
    }
}
