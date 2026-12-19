using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Local tint and wetness, independent of the camera's adaptation. Hidden tiles stay neutral (ADR-574).</summary>
internal partial class AtmosphereField : Node
{
    private MapViewContext _context = null!;
    private int _level;
    private ShaderMaterial _ground = null!;
    private ImageTexture? _texture;
    private ImageTexture? _weather;
    private byte[] _rates = [];
    private int _rainTiles;
    private int _snowTiles;
    private ShaderMaterial _water = null!;
    private byte[] _pixels = [];
    private bool _all;
    private readonly HashSet<MapPosition> _changed = [];

    public void Bind(MapViewContext context, int level, ShaderMaterial ground, ShaderMaterial water)
    {
        _context = context;
        _level = level;
        _ground = ground;
        _water = water;
        this.WhileInTree(() =>
        {
            context.ViewerChanged += Refresh;
            context.AtmosphereChanged += Refresh;
        }, () =>
        {
            context.ViewerChanged -= Refresh;
            context.AtmosphereChanged -= Refresh;
        });
        this.SubscribeWhileInTree<AtmospherePainted>(context.Events, e => Dirty(e.Positions));
        this.SubscribeWhileInTree<TerrainPainted>(context.Events, e => Dirty(e.Positions));
        this.SubscribeWhileInTree<TilesRevealed>(context.Events, e =>
        {
            if (e.Player == context.Viewer)
            {
                Dirty(e.Positions);
            }
        });
        Refresh();
    }

    private void Refresh()
    {
        _ground.SetShaderParameter("has_air", false);
        _water.SetShaderParameter("has_air", false);
        _context.WeatherMaps.Remove(_level);
        _all = true;
        SetProcess(_context.AtmosphereEnabled);
    }

    private void Dirty(IEnumerable<MapPosition> tiles)
    {
        if (!_all && _context.AtmosphereEnabled)
        {
            _changed.UnionWith(tiles.Where(p => p.Level == _level));
            SetProcess(true);
        }
    }

    public override void _Process(double delta)
    {
        SetProcess(false);
        var map = _context.State.Map;
        if (_pixels.Length != map.Width * map.Height * 4)
        {
            _pixels = new byte[map.Width * map.Height * 4];
            _rates = new byte[map.Width * map.Height * 2];
            _rainTiles = _snowTiles = 0;
            _all = true;
            _texture = null;
        }

        foreach (var p in _all ? map.Positions(_level) : _changed.AsEnumerable())
        {
            if (!map.Contains(p))
            {
                continue;
            }

            var index = ((p.Y * map.Width) + p.X) * 4;
            var known = _context.IsExplored(p);
            var zone = known ? map.GetAtmosphere(p) : null;
            var air = known ? Atmospheres.For(map.GetTerrain(p), zone) : Atmospheres.Neutral;
            var tint = Rgb.White.Towards(air.Tint, 0.37f * air.Strength).Times(0.81f + (0.19f * air.Brightness));
            _pixels[index] = (byte)(tint.R * 200);
            _pixels[index + 1] = (byte)(tint.G * 200);
            _pixels[index + 2] = (byte)(tint.B * 200);
            _pixels[index + 3] = (byte)Math.Round(air.Wet * 255);
            UpdateRate(index / 2, air.Rain, ref _rainTiles);
            UpdateRate((index / 2) + 1, air.Flakes, ref _snowTiles);
        }

        _all = false;
        _changed.Clear();
        using var image = Image.CreateFromData(map.Width, map.Height, false, Image.Format.Rgba8, _pixels);
        image.GenerateMipmaps();
        using var rates = Image.CreateFromData(map.Width, map.Height, false, Image.Format.Rg8, _rates);
        if (_texture is null)
        {
            _texture = ImageTexture.CreateFromImage(image);
            _ground.SetShaderParameter("air_map", _texture);
            _weather = ImageTexture.CreateFromImage(rates);
            _ground.SetShaderParameter("precipitation", _weather);
            _water.SetShaderParameter("precipitation", _weather);
        }
        else
        {
            _texture.Update(image);
            _weather!.Update(rates);
        }

        _context.WeatherMaps[_level] = (_weather!, _ground.GetShaderParameter("object_ground").As<Texture2D>(), _rainTiles > 0, _snowTiles > 0);
        _ground.SetShaderParameter("has_air", true);
        _water.SetShaderParameter("has_air", true);
    }

    private void UpdateRate(int index, float rate, ref int count)
    {
        var value = (byte)Math.Round(rate * 255);
        count += Math.Sign((int)value) - Math.Sign((int)_rates[index]);
        _rates[index] = value;
    }
}
