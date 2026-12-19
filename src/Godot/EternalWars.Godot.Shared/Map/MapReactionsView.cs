using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Effects;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Short-lived marks owned by the current viewer. Only visible map time ages a battle site (ADR-645).</summary>
internal partial class MapReactionsView : Node3D
{
    private static readonly StringName RiderSway = "rider_sway";
    private readonly List<Mark> _marks = [];
    private MapViewContext _context = null!;
    private Texture2D? _snow;
    private Texture2D? _scuffs;
    private Vector3 _brush;
    private float _swayLeft;

    public void Bind(MapViewContext context)
    {
        _context = context;
        SetProcess(false);
        this.WhileInTree(() =>
        {
            context.TrailShown += Step;
            context.ViewerChanged += Clear;
            context.LevelChanged += Clear;
        }, () =>
        {
            context.TrailShown -= Step;
            context.ViewerChanged -= Clear;
            context.LevelChanged -= Clear;
            Clear();
        });
        this.SubscribeWhileInTree<BattleEnded>(context.Events, Ended);
        this.SubscribeWhileInTree<SightChanged>(context.Events, e =>
        {
            if (e.Player == context.Viewer && e.Left.Count != 0)
            {
                for (var i = _marks.Count - 1; i >= 0; i--)
                {
                    if (!context.IsInSight(_marks[i].Tile))
                    {
                        Remove(i);
                    }
                }

                StopSway();
            }
        });
    }

    private void Ended(BattleEnded battle)
    {
        if (battle.Site is not { } site || _context.Viewer is not { } viewer || site.Position.Level != _context.Level ||
            !MapReactions.WitnessedBattle(_context.State, viewer, site))
        {
            return;
        }

        var at = site.Position;
        if (_context.State.Map.GetTerrain(at) is TerrainType.Water or TerrainType.ShallowWater)
        {
            return;
        }

        // Stay within the witnessed tile, leaving its centre readable under the surviving army.
        Stamp(at, _scuffs ??= GroundMarks.Scuffs(), new(.94f, .32f, .94f), 0, 14f);
    }

    private void Step(MapPosition from, MapPosition to)
    {
        if (from.Level != _context.Level || !_context.IsInSight(from) || !_context.IsInSight(to) || !IsVisibleInTree())
        {
            return;
        }

        var map = _context.State.Map;
        var point = MapSpace.ToGround(map, from);
        var surface = MapReactions.Surface(map, from);
        if (surface == TrailSurface.Snow)
        {
            var direction = MapSpace.ToWorld(to) - MapSpace.ToWorld(from);
            Stamp(from, _snow ??= GroundMarks.Hooves(), new(.38f, .29f, .93f), Mathf.Atan2(direction.X, direction.Z), 3.2f);
        }
        else if (surface == TrailSurface.Dust)
        {
            var dust = Vfx.Dust(Palette.ForTerrain(map.GetTerrain(from)).Lerp(new Color("bd9568"), .46f));
            Vfx.Play(this, dust, ToGlobal(point + Vector3.Up * .03f));
            Keep(new(from, dust, .75f));
        }

        if (surface != TrailSurface.None && _context.AtmosphereEnabled)
        {
            _brush = point;
            _swayLeft = .48f;
            SetProcess(true);
        }
    }

    private void Stamp(MapPosition tile, Texture2D texture, Vector3 size, float angle, float seconds)
    {
        var map = _context.State.Map;
        var decal = new Decal
        {
            TextureAlbedo = texture,
            Size = size,
            Transform = new Transform3D(MapSpace.OnSlope(map, tile) * new Basis(Vector3.Up, angle), MapSpace.ToGround(map, tile)),
            NormalFade = .6f,
            UpperFade = .5f,
            LowerFade = .4f,
            DistanceFadeEnabled = true,
            DistanceFadeBegin = 16f,
            DistanceFadeLength = 9f,
        };
        AddChild(decal);
        Keep(new(tile, decal, seconds));
    }

    private void Keep(Mark mark)
    {
        if (_marks.Count >= 48)
        {
            Remove(0);
        }

        _marks.Add(mark);
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        if (_context.Choosing || !IsVisibleInTree())
        {
            StopSway();
            return;
        }

        if (_swayLeft > 0)
        {
            _swayLeft = Math.Max(0, _swayLeft - (float)delta);
            var t = 1 - _swayLeft / .48f;
            var bend = Mathf.Sin(t * Mathf.Tau) * (1 - t) * Foliage.RiderStrength;
            RenderingServer.GlobalShaderParameterSet(RiderSway, new Vector4(_brush.X, _brush.Y, _brush.Z, bend));
        }

        for (var i = _marks.Count - 1; i >= 0; --i)
        {
            var mark = _marks[i];
            mark.Left -= (float)delta;
            if (mark.Left <= 0 || !IsInstanceValid(mark.Node))
            {
                Remove(i);
            }
            else if (mark.Node is Decal decal)
            {
                var alpha = Mathf.SmoothStep(0f, .68f, mark.Left / mark.Life);
                decal.Modulate = new Color(1, 1, 1, alpha);
            }
        }

        SetProcess(_swayLeft > 0 || _marks.Count != 0);
    }

    private void StopSway()
    {
        if (_swayLeft > 0)
        {
            RenderingServer.GlobalShaderParameterSet(RiderSway, Vector4.Zero);
            _swayLeft = 0;
        }
    }

    private void Remove(int index)
    {
        var node = _marks[index].Node;
        if (IsInstanceValid(node))
        {
            node.Visible = false;
            node.QueueFree();
        }

        _marks.RemoveAt(index);
    }

    private void Clear()
    {
        StopSway();
        while (_marks.Count > 0)
        {
            Remove(_marks.Count - 1);
        }

        SetProcess(false);
    }

    private sealed class Mark(MapPosition tile, Node3D node, float life)
    {
        public MapPosition Tile { get; } = tile;
        public Node3D Node { get; } = node;
        public float Life { get; } = life;
        public float Left { get; set; } = life;
    }
}
