using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One filtered RGBA field for organic matter, dampness, dry wear and contact shade.
/// Workers paint disjoint tile interiors directly. A brush stroke or a reveal needs one upload per changed level.</summary>
internal sealed class CoverSurface(AdventureMap map, ShaderMaterial material)
{
    private const int Samples = 3;
    private const int Channels = 4;
    private readonly int _width = map.Width * Samples;
    private readonly int _height = map.Height * Samples;
    private ImageTexture? _texture;
    private byte[] _pixels = [];

    public void Visible(bool shown) => material.SetShaderParameter("has_cover", shown);

    public void Allocate() => _pixels = new byte[_width * _height * Channels];

    public void Upload()
    {
        using var image = Image.CreateFromData(_width, _height, false, Image.Format.Rgba8, _pixels);
        if (_texture is null)
        {
            _texture = ImageTexture.CreateFromImage(image);
            material.SetShaderParameter("cover_field", _texture);
        }
        else
        {
            _texture.Update(image);
        }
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

    public void Shade(int x, int y, float rootX, float rootY, float size)
    {
        var i = Math.Clamp((int)((rootX - x + 0.5f) * Samples), 0, Samples - 1);
        var j = Math.Clamp((int)((rootY - y + 0.5f) * Samples), 0, Samples - 1);
        var index = Offset(x, y) + (((j * _width) + i) * Channels) + 3;
        _pixels[index] = (byte)Math.Min(255, _pixels[index] + (int)(184 * size));
    }
}
