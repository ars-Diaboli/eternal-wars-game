using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// What the town scene's pointer is over, and how it shows (ADR-304, ADR-456): the plot under the pointer (or reached by the controller's ring
/// of plots) outlined, unused land the town can still build on with a translucent ghost of its building, and the ghost "Show in town" pins on
/// its plot. The plots are found by the camera's own ray against their hover shapes, not by physics.
/// </summary>
internal sealed class TownHover(Camera3D camera, Func<IEnumerable<TownPlot>> plots, Action<PlotInfo?> changed)
{
    private const string OutlineShader = "res://shared/shaders/town_outline.gdshader";

    private ShaderMaterial? _outline;
    private StandardMaterial3D? _ghostMaterial;

    /// <summary>The colour of the outline round the building under the pointer (the ghosts take it as it is when first shown).</summary>
    public Color Colour { get; set; } = new(0.85f, 0.68f, 0.36f);

    /// <summary>The plot under the pointer, or reached by <see cref="Ring"/>.</summary>
    public TownPlot? Hovered { get; private set; }

    /// <summary>Where the pointer is (viewport coordinates); null off the scene, or once the ring says what is hovered.</summary>
    public Vector2? Pointer { get; set; }

    /// <summary>The plot whose ghost "Show in town" keeps, and the level shown.</summary>
    public (TownPlot Plot, int Level)? Pinned { get; private set; }

    /// <summary>Makes <paramref name="plot"/> the one hovered (none for null), outlined; the change is told.</summary>
    public void Set(TownPlot? plot)
    {
        if (plot == Hovered)
        {
            return;
        }

        var old = Hovered;
        Hovered = plot;
        Highlight(old);
        Highlight(plot);
        changed(plot?.Info);
    }

    /// <summary>Pins a ghost of <paramref name="plot"/>'s building at <paramref name="level"/> on it, in place of any pinned before.</summary>
    public void Pin(TownPlot plot, int level)
    {
        var old = Pinned?.Plot;
        Pinned = (plot, level);
        Highlight(old);
        Highlight(plot);
    }

    /// <summary>The pinned ghost goes; false when there was none.</summary>
    public bool Unpin()
    {
        if (Pinned is not var (old, _))
        {
            return false;
        }

        Pinned = null;
        Highlight(old);
        return true;
    }

    /// <summary>
    /// The plot's outline and ghost as they should be: the building under the pointer outlined; the land under it, if the town can build there, with
    /// a ghost of its first level; the ghost of <see cref="Pin"/> on its plot.
    /// </summary>
    public void Highlight(TownPlot? plot)
    {
        if (plot is null)
        {
            return;
        }

        var hovered = plot == Hovered;
        plot.Outline(hovered && plot.IsShown ? OutlineMaterial() : null);
        if (Pinned is var (pinned, level) && plot == pinned)
        {
            plot.ShowGhost(level, GhostMaterial());
        }
        else if (hovered && !plot.IsShown && plot.Info is { Buildable: true })
        {
            plot.ShowGhost(1, GhostMaterial());
        }
        else
        {
            plot.HideGhost();
        }
    }

    /// <summary>The nearest plot whose hover shape the ray through <paramref name="screenPoint"/> meets.</summary>
    public TownPlot? PlotAt(Vector2 screenPoint)
    {
        var origin = camera.ProjectRayOrigin(screenPoint);
        var direction = camera.ProjectRayNormal(screenPoint);
        TownPlot? nearest = null;
        var best = float.MaxValue;
        foreach (var plot in plots())
        {
            if (plot.Hit(origin, direction) is { } distance && distance < best)
            {
                (nearest, best) = (plot, distance);
            }
        }

        return nearest;
    }

    /// <summary>
    /// The controller's ring of plots (ADR-304): the next pickable plot round <paramref name="middle"/> (a world point) as the screen shows them, to
    /// the right along the front (+1) or to the left (−1), from the one hovered, or the front's middle first; null when none can be.
    /// </summary>
    public TownPlot? Ring(Vector3 middle, int direction)
    {
        var centre = camera.UnprojectPosition(middle);
        var ring = plots()
            .Where(p => p.IsPickable && !camera.IsPositionBehind(p.Marker.GlobalPosition))
            .Select(p => (Plot: p, Angle: ScreenAngle(camera.UnprojectPosition(p.Marker.GlobalPosition) - centre)))
            .OrderBy(p => p.Angle)
            .ToList();
        if (ring.Count == 0)
        {
            return null;
        }

        var index = Hovered is null ? -1 : ring.FindIndex(p => p.Plot == Hovered);
        var next = index >= 0
            ? (index + Math.Sign(direction) + ring.Count) % ring.Count
            : ring.Select((p, i) => (Distance: Mathf.Abs(Mathf.AngleDifference(p.Angle, -Mathf.Pi / 2)), Index: i)).Min().Index; // the front's middle first
        return ring[next].Plot;
    }

    /// <summary>The angle of a point round the screen's centre as a map draws it: 0 to the right, −90° below (the screen's y runs down).</summary>
    private static float ScreenAngle(Vector2 offset) => Mathf.Atan2(-offset.Y, offset.X);

    private ShaderMaterial OutlineMaterial()
    {
        _outline ??= new ShaderMaterial { Shader = GD.Load<Shader>(OutlineShader) };
        _outline.SetShaderParameter("colour", Colour);
        return _outline;
    }

    private StandardMaterial3D GhostMaterial() => _ghostMaterial ??= new StandardMaterial3D
    {
        AlbedoColor = new Color(Colour, 0.35f),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        EmissionEnabled = false,
    };
}
