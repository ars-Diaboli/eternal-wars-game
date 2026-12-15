using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// HoMM-style route preview (ADR-309): one marker per step coloured by the day it is reached (<see cref="Palette.ForPathDay"/>), a bigger one
/// at the end, and a "Day N" tag at the start of the route's first two days and its last when the caller gives today's date.
/// </summary>
public partial class PathPreview : Node3D
{
    private const float ArrivalHeight = 1.9f;

    /// <summary>How high a day's tag floats over its step.</summary>
    private const float TagHeight = 0.45f;

    private readonly MeshCache _meshes = new();
    private AdventureMap? _map;

    public HeroPath? Path { get; private set; }

    /// <summary>A route was shown (the town scene starts loading the town it ends at, ADR-306).</summary>
    public event Action<HeroPath>? Shown;

    /// <summary>The route was taken away (the Move button greys).</summary>
    public event Action? Cleared;

    /// <summary>The map whose ground the markers sit on.</summary>
    public void Bind(AdventureMap map) => _map = map;

    /// <summary>
    /// Shows the route and, given the date, its day tags and arrival information.
    /// </summary>
    public void Show(HeroPath path, GameDate? today = null)
    {
        Clear();
        Path = path;
        foreach (var step in path.Steps)
        {
            var last = step == path.Steps[^1];
            var size = last ? 0.35f : 0.16f;
            AddChild(new MeshInstance3D
            {
                Mesh = _meshes.Cylinder(size, size, 0.04f, Palette.ForPathDay(step.Day), unshaded: true), // one per size and day colour
                Transform = _map is null
                    ? new Transform3D(Basis.Identity, MapSpace.ToWorld(step.Position) + (Vector3.Up * 0.05f))
                    : new Transform3D(MapSpace.OnSlope(_map, step.Position), MapSpace.ToGround(_map, step.Position) + (MapSpace.GroundNormal(_map, step.Position) * 0.05f)),
            });
        }

        if (today is { } date)
        {
            foreach (var tag in RouteDays.Tags(path, date))
            {
                if (tag.Step == path.Steps.Count - 1 && path.MovementOnArrival.HasValue)
                {
                    continue;
                }

                var at = path.Steps[tag.Step].Position;
                AddChild(new Label3D
                {
                    Text = tag.Text,
                    FontSize = 64,
                    OutlineSize = 14,
                    PixelSize = 0.008f,
                    Modulate = Palette.ForPathDay(tag.Day),
                    OutlineModulate = new Color(0, 0, 0, 0.85f),
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                    NoDepthTest = true,
                    Position = (_map is null ? MapSpace.ToWorld(at) : MapSpace.ToGround(_map, at)) + (Vector3.Up * TagHeight),
                });
            }
        }

        if (today is not null && path.MovementOnArrival is { } remaining)
        {
            var end = path.Destination;
            var ground = _map is null ? MapSpace.ToWorld(end) : MapSpace.ToGround(_map, end);
            AddChild(new Label3D
            {
                Text = Texts.Line("route.arrival", ("days", path.Turns), ("points", remaining)),
                FontSize = 46, OutlineSize = 12, NoDepthTest = true,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Position = ground + (Vector3.Up * ArrivalHeight),
            });
        }

        Shown?.Invoke(path);
    }

    public void Clear()
    {
        var had = Path is not null;
        Path = null;
        this.ClearChildren();
        if (had)
        {
            Cleared?.Invoke();
        }
    }
}
