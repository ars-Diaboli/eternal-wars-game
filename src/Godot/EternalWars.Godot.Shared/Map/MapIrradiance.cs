using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One bilinear probe texture for the shown level (ADR-725). Changes of light
/// only change the incident RGB. A paint stroke or reveal refreshes nearby probes once.</summary>
internal sealed class MapIrradiance
{
    private static readonly StringName Probes = "map_irradiance";
    private static readonly StringName Bounce = "map_bounce";
    private static readonly Rgb[] Reflectance = Enum.GetValues<TerrainType>().Select(t =>
    {
        var c = Palette.ForTerrain(t).SrgbToLinear();
        return new Rgb(c.R, c.G, c.B);
    }).ToArray();

    private MapViewContext _context = null!;
    private Func<MapPosition, bool> _known = null!;
    private Callable _upload;
    private TerrainIrradiance? _grid;
    private Image? _image;
    private ImageTexture? _texture;
    private Vector4 _light;
    private CornerArea? _dirty;
    private bool _enabled;
    private bool _released;

    public void Bind(Node owner, MapViewContext context)
    {
        _context = context;
        _known = context.IsExplored;
        _upload = Callable.From(Upload);
        owner.WhileInTree(() =>
        {
            context.ViewerChanged += Refresh;
            context.LevelChanged += Refresh;
        }, () =>
        {
            context.ViewerChanged -= Refresh;
            context.LevelChanged -= Refresh;
        });
        owner.SubscribeWhileInTree<TilesRevealed>(context.Events, e =>
        {
            if (e.Player == context.Viewer) Changed(e.Positions);
        });
        owner.SubscribeWhileInTree<TerrainPainted>(context.Events, e => Changed(e.Positions));
        owner.SubscribeWhileInTree<GroundHeightsChanged>(context.Events, e =>
        {
            if (e.Level == context.Level) Queue(e.Area);
        });
        owner.SubscribeWhileInTree<MapResized>(context.Events, _ =>
        {
            _grid = null;
            Refresh();
        });
    }

    public void Enable(bool enabled)
    {
        if (_released || _enabled == enabled) return;
        _enabled = enabled;
        if (enabled) Refresh();
        RenderingServer.GlobalShaderParameterSet(Bounce, enabled ? _light : Vector4.Zero);
    }

    public void Illuminate(MapLighting lighting, float elevation)
    {
        var rgb = TerrainIrradiance.Incident(lighting, elevation);
        _light = new(rgb.R, rgb.G, rgb.B, 1f / (TerrainIrradiance.Spacing * MapSpace.TileSize));
        if (_enabled) RenderingServer.GlobalShaderParameterSet(Bounce, _light);
    }

    public void Release()
    {
        if (_released) return;
        Enable(false);
        _released = true;
        if (_texture is not null) RenderingServer.GlobalShaderParameterSet(Probes, default);
        _texture?.Dispose();
        _image?.Dispose();
        _image = null;
        _texture = null;
        _grid = null;
    }

    private void Changed(IReadOnlyList<MapPosition> positions)
    {
        if (!_enabled) return;
        for (var i = 0; i < positions.Count; i++)
        {
            var p = positions[i];
            if (p.Level == _context.Level) Queue(new CornerArea(p.X, p.Y, p.X + 1, p.Y + 1));
        }
    }

    private void Queue(CornerArea area)
    {
        if (!_enabled || area.IsEmpty) return;
        if (_dirty is { } pending)
        {
            _dirty = new(Math.Min(area.Left, pending.Left), Math.Min(area.Top, pending.Top),
                Math.Max(area.Right, pending.Right), Math.Max(area.Bottom, pending.Bottom));
            return;
        }
        _dirty = area;
        _upload.CallDeferred();
    }

    private void Refresh()
    {
        if (!_enabled) return;
        var map = _context.State.Map;
        _grid ??= new(map, Reflectance);
        _dirty = CornerArea.Whole(map);
        Upload(); // Replace all of the previous viewer's probes before drawing.
    }

    private void Upload()
    {
        if (!_enabled || _grid is not { } grid || _dirty is not { } area) return;
        _dirty = null;
        grid.Update(_context.Level, _known, area);
        var image = _image ??= new Image();
        image.SetData(grid.Width, grid.Height, false, Image.Format.Rgba8, grid.Rgba);
        if (_texture is null)
        {
            _texture = ImageTexture.CreateFromImage(image);
            RenderingServer.GlobalShaderParameterSet(Probes, _texture);
        }
        else if (_texture.GetWidth() != grid.Width || _texture.GetHeight() != grid.Height)
            _texture.SetImage(image);
        else
            _texture.Update(image);
    }
}
