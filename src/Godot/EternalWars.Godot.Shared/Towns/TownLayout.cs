using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// A town type's layout as the town scene has loaded it (ADR-297, ADR-456): its nodes, built out of the tree (<see cref="TownScene3D"/> adds
/// them while a town of the type is open), its plots by node name, its scenery, and its hero shot. The layout's <c>Camera</c> is the hero
/// shot, taken out of it; a layout without its own camera, environment or sun gets defaults, and the town sky uses its own cloud lighting (<see cref="TownSky"/>).
/// </summary>
internal sealed class TownLayout
{
    private readonly Dictionary<string, TownPlot> _plots = [];

    /// <summary>
    /// Builds the layout <paramref name="root"/> of <paramref name="townType"/>, just instantiated and out of the tree: its plots, its hero shot
    /// and pivot, defaults for what it lacks, its scenery and its sky.
    /// </summary>
    public TownLayout(string townType, Node3D root, SceneryModels houses)
    {
        (Type, Root) = (townType, root);
        foreach (var marker in root.FindChildren(TownOverview.PlotNodePrefix + "*", nameof(Marker3D), recursive: true, owned: false).OfType<Marker3D>())
        {
            _plots[marker.Name] = new TownPlot(marker);
        }

        // The layout is not in the tree yet: its nodes' places in the scene's space (the camera's) are their transforms up to the layout's.
        Vector3? middle = _plots.Count == 0 ? null : _plots.Values.Aggregate(Vector3.Zero, (sum, p) => sum + InLayout(p.Marker).Origin) / _plots.Count;
        if (root.GetNodeOrNull<Camera3D>("Camera") is { } shot)
        {
            (Shot, ShotFov, Clip) = (InLayout(shot), shot.Fov, (shot.Near, shot.Far));
            root.RemoveChild(shot);
            shot.Free();
        }
        else
        {
            var centre = middle ?? Vector3.Zero;
            (Shot, ShotFov) = (new Transform3D(Basis.Identity, centre + new Vector3(0, 22, 48)).LookingAt(centre, Vector3.Up), 40f);
        }

        Pivot = middle ?? PivotOf(Shot); // the camera turns round the plots' middle
        TownSky.AddDefaults(root);
        Dressing = new TownDressing(root, townType, TownSky.Paint(root, townType, Shot), houses);
    }

    /// <summary>The town type whose layout this is.</summary>
    public string Type { get; }

    /// <summary>The layout's nodes.</summary>
    public Node3D Root { get; }

    /// <summary>The plots, by their markers' names (<see cref="TownOverview.PlotNode"/>).</summary>
    public IReadOnlyDictionary<string, TownPlot> Plots => _plots;

    /// <summary>The landscape, houses and banners (ADR-301, ADR-809).</summary>
    public TownDressing Dressing { get; }

    /// <summary>The hero shot, in the scene's space.</summary>
    public Transform3D Shot { get; }

    /// <summary>The hero shot's field of view.</summary>
    public float ShotFov { get; }

    /// <summary>The near and far planes of the layout's own camera; null for a layout without one.</summary>
    public (float Near, float Far)? Clip { get; }

    /// <summary>The point the camera turns round: the plots' middle.</summary>
    public Vector3 Pivot { get; }

    /// <summary>The plots were checked against a town of the type (<see cref="TownScene3D"/> reports the missing ones once).</summary>
    public bool PlotsChecked { get; set; }

    /// <summary>The plot <paramref name="plotId"/> (a building's or a line's), or null for one the layout has not.</summary>
    public TownPlot? Plot(string plotId) => _plots.GetValueOrDefault(TownOverview.PlotNode(plotId));

    /// <summary>Where the hero shot of a layout without plots looks: its ray's meeting with the ground, or 40 m ahead for a shot that does not look down.</summary>
    private static Vector3 PivotOf(Transform3D shot)
    {
        var forward = -shot.Basis.Z;
        return forward.Y < -0.05f ? shot.Origin + (forward * (-shot.Origin.Y / forward.Y)) : shot.Origin + (forward * 40f);
    }

    /// <summary><paramref name="node"/>'s transform in the scene's space: through its parents up to and with the layout's own.</summary>
    private Transform3D InLayout(Node3D node)
    {
        var transform = node.Transform;
        for (var parent = node.GetParent(); parent is not null; parent = parent.GetParent())
        {
            if (parent is Node3D spatial)
            {
                transform = spatial.Transform * transform;
            }

            if (parent == Root)
            {
                break;
            }
        }

        return transform;
    }
}
