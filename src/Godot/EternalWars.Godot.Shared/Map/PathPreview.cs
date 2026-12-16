using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Cursors;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>D1 route wisps and V2 interaction signs (ADR-581). A blocked sign never arms the Move action.</summary>
public partial class PathPreview : Node3D
{
    private MapViewContext _context = null!;
    private readonly Dictionary<int, Node3D> _levels = [];
    private readonly RouteMarkers _markers = new();

    public HeroPath? Path { get; private set; }

    /// <summary>A route was shown (the town scene starts loading the town it ends at, ADR-306).</summary>
    public event Action<HeroPath>? Shown;

    /// <summary>The route was taken away (the Move button greys).</summary>
    public event Action? Cleared;

    public void Bind(MapViewContext context) => _context = context;

    internal void ShowLevel(int level)
    {
        foreach (var (index, root) in _levels)
        {
            root.Visible = level == index;
        }
    }

    private Node3D Layer(int level)
    {
        if (!_levels.TryGetValue(level, out var root))
        {
            root = new Node3D { Visible = _context.Level == level };
            _levels.Add(level, root);
            AddChild(root);
        }

        return root;
    }

    public void Show(HeroPath path, RouteEnd end = RouteEnd.None)
    {
        Clear();
        Path = path;
        var last = path.Steps.Count - 1;
        var map = _context.State.Map;
        var lights = new List<RouteMarkers.Light>();
        for (var i = 0; i <= last; i++)
        {
            var step = path.Steps[i];
            var tile = step.Position;
            var ground = MapSpace.ToGround(map, tile);
            var colour = Palette.ForPathDay(step.Day);
            var kind = RouteMarkers.Kind.Wisp;
            if (i == last)
            {
                if (end != RouteEnd.None)
                {
                    colour = end == RouteEnd.Attack ? new Color("ffab32") : new Color("49f5d6");
                    kind = end == RouteEnd.Attack ? RouteMarkers.Kind.Encounter : RouteMarkers.Kind.Visit;
                    AddSign(tile, kind, colour);
                }
                else
                {
                    kind = RouteMarkers.Kind.Destination;
                }
            }

            lights.Add(new(tile.Level, ground, colour, i + 1, step.Day > 0, kind));
        }

        DrawLights(lights);
        Shown?.Invoke(path);
    }

    public void ShowBlocked(MapPosition tile)
    {
        Clear();
        if (!_context.State.Map.Contains(tile) || !_context.IsExplored(tile))
        {
            return;
        }

        var colour = new Color("ff5147");
        AddSign(tile, RouteMarkers.Kind.Blocked, colour);
        DrawLights([new(tile.Level, MapSpace.ToGround(_context.State.Map, tile), colour, 0, false, RouteMarkers.Kind.Blocked)]);
    }

    private void DrawLights(IEnumerable<RouteMarkers.Light> lights)
    {
        foreach (var group in lights.GroupBy(light => light.Level))
        {
            Layer(group.Key).AddChild(_markers.Wisps(group.ToArray()));
        }
    }

    private void AddSign(MapPosition tile, RouteMarkers.Kind kind, Color colour)
    {
        var map = _context.State.Map;
        var sign = _markers.Sign(kind, colour);
        sign.Transform = new Transform3D(MapSpace.OnSlope(map, tile), MapSpace.ToGround(map, tile));
        Layer(tile.Level).AddChild(sign);
    }

    public void Clear()
    {
        var had = Path is not null;
        Path = null;
        _levels.Clear();
        this.ClearChildren();
        if (had)
        {
            Cleared?.Invoke();
        }
    }
}
