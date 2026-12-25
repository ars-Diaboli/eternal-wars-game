using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Turns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The holes heroes have dug (ADR-140), as dark pits on the explored cells of the shown level; in the editor (no viewer) also the buried Grail, a
/// gold marker with its name, which players never see. Redrawn when a hole is dug, the Grail moves, a turn starts, the level changes or the editor
/// reshapes the ground.
/// </summary>
public partial class GrailView : Node3D
{
    private static readonly Color Pit = new(0.12f, 0.09f, 0.06f);
    private MapViewContext _context = null!;

    public void Bind(MapViewContext context)
    {
        _context = context;
        this.WhileInTree(
            () =>
            {
                context.ViewerChanged += Rebuild;
                context.LevelChanged += Rebuild;
            },
            () =>
            {
                context.ViewerChanged -= Rebuild;
                context.LevelChanged -= Rebuild;
            });
        new RefreshScheduler(this, Rebuild) // once at the end of the frame, however many of these came (ADR-546)
            .On<HoleDug>(context.Events)
            .On<GrailMoved>(context.Events)
            .On<TurnStarted>(context.Events)
            .On<GroundHeightsChanged>(context.Events);
        Rebuild();
    }

    private void Rebuild()
    {
        this.ClearChildren();

        var state = _context.State;
        foreach (var hole in state.Grail.Holes.Where(h => h.Level == _context.Level))
        {
            if (_context.Viewer is { } viewer && !state.Fog.IsExplored(viewer, hole))
            {
                continue;
            }

            AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.3f, BottomRadius = 0.22f, Height = 0.03f, Material = new StandardMaterial3D { AlbedoColor = Pit } },
                Transform = new Transform3D(MapSpace.OnSlope(state.Map, hole), MapSpace.ToGround(state.Map, hole) + (MapSpace.GroundNormal(state.Map, hole) * 0.03f)),
            });
        }

        if (_context.Viewer is null && state.Grail.Position is { } grail && grail.Level == _context.Level)
        {
            var at = MapSpace.ToGround(state.Map, grail);
            AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.18f, BottomRadius = 0.1f, Height = 0.3f, Material = new StandardMaterial3D { AlbedoColor = Colors.Gold } },
                Position = at + (Vector3.Up * 0.15f),
            });
            AddChild(new Label3D
            {
                Text = Texts.Key("map.grail.grail"),
                Position = at + (Vector3.Up * 0.6f),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                PixelSize = 0.005f,
                Modulate = Colors.Gold,
                OutlineSize = 8,
            });
        }
    }
}
