using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Godot.Shared.Effects;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Lower the old colours and reopen the yard at the end of the visit, then raise the new flag (ADR-645).</summary>
internal partial class MineTransitions : Node3D
{
    private readonly Dictionary<MapObjectId, Transform3D> _yards = [];
    private readonly Dictionary<MapObjectId, (CellBatch Batch, int Slot, float Top)> _flags = [];
    private readonly Dictionary<MapObjectId, Change> _pending = [];
    private readonly List<MapObjectId> _playing = [];
    private readonly HashSet<MapObjectId> _witnessed = [];
    private MapViewContext _context = null!;
    private Action<MapObjectId> _redraw = null!;

    public void Bind(MapViewContext context, Action<MapObjectId> redraw)
    {
        _context = context;
        _redraw = redraw;
        SetProcess(false);
        this.SubscribeWhileInTree<ObjectOwnerChanged>(context.Events, e => Witness(e.Object));
        this.SubscribeWhileInTree<MapObjectChanged>(context.Events, e => Witness(e.Object));
        this.WhileInTree(() =>
        {
            context.LevelChanged += Finish;
            context.ViewerChanged += Finish;
        }, () =>
        {
            context.LevelChanged -= Finish;
            context.ViewerChanged -= Finish;
        });
        this.SubscribeWhileInTree<SightChanged>(context.Events, e =>
        {
            if (_pending.Count != 0 && e.Player == context.Viewer && e.Left.Count != 0)
            {
                foreach (var (id, change) in _pending.ToArray())
                {
                    if (!context.IsInSight(change.Tile))
                    {
                        _redraw(id);
                    }
                }
            }
        });
    }

    private void Witness(MapObjectId id)
    {
        if (_yards.ContainsKey(id) && _context.Viewer is { } viewer &&
            _context.State.Memory.Get(viewer, id) is { } known && _context.IsInSight(known.VisitPosition()))
        {
            _witnessed.Add(id);
            SetProcess(true);
        }
    }

    public void Place(MapObjectId id, Transform3D place) => _yards[id] = place;

    public void Flag(MapObjectId id, (CellBatch Batch, int Slot) flag, float top) =>
        _flags[id] = (flag.Batch, flag.Slot, top);

    public void Forget(MapObjectId id)
    {
        _flags.Remove(id);
        _yards.Remove(id);
        if (_pending.Remove(id, out var change))
        {
            change.Clear();
        }
    }

    public bool Schedule(KnownObject before, KnownObject after)
    {
        var tile = after.VisitPosition();
        if (tile.Level != _context.Level || !_context.IsInSight(tile) || !MapReactions.MineChanged(before, after))
        {
            return false;
        }

        // Clearing the guard, replacing the abandoned site and flagging it can all arrive together.
        // At the handover read the final remembered model once.
        if (_pending.Remove(before.Id, out var previous))
        {
            previous.Clear();
        }

        _pending[before.Id] = new Change(tile, _context.PlaybackEnd, before.Definition.Becomes is not null,
            before.Definition.Id == BuiltInMapObjects.AbandonedMineId(ResourceType.Ore));
        SetProcess(true);
        return true;
    }

    private void Finish()
    {
        _witnessed.Clear();
        foreach (var id in _pending.Keys.ToArray())
        {
            _redraw(id);
        }
    }

    public override void _Process(double delta)
    {
        // Owner and memory messages can arrive in either order. A refreshed snapshot alone
        // (e.g. returning through fog) must never replay a capture that happened out of sight.
        _playing.Clear();
        _playing.AddRange(_pending.Keys);
        foreach (var id in _playing)
        {
            if (_pending.TryGetValue(id, out var change) && !change.Confirmed)
            {
                change.Confirmed = _witnessed.Contains(id);
                if (!change.Confirmed)
                {
                    _redraw(id);
                }
            }
        }
        _witnessed.Clear();
        SetProcess(_pending.Count != 0);
        // Battles can keep the map hidden for the whole results screen.
        if (_context.Choosing || !IsVisibleInTree())
        {
            return;
        }

        foreach (var id in _playing)
        {
            if (_pending.TryGetValue(id, out var change) && _context.Now >= change.Start)
            {
                Play(id, change, (float)delta);
            }
        }

        SetProcess(_pending.Count != 0);
    }

    private void Play(MapObjectId id, Change change, float seconds)
    {
        const float Drop = .46f;
        const float Raise = .72f;
        change.Time += seconds;
        if (change.Time < Drop)
        {
            Hoist(id, Mathf.SmoothStep(0, Drop, change.Time));
            return;
        }

        if (!change.Open)
        {
            change.Open = true;
            _pending.Remove(id);
            _redraw(id);
            _pending[id] = change;
            if (change.Reopen && _yards.TryGetValue(id, out var place))
            {
                var work = new Node3D { Name = "Reopening", Transform = place };
                AddChild(work);
                change.Work = work;
                Vfx.Play(work, Vfx.Dust(new Color("b8956a")), work.ToGlobal(new Vector3(0, .28f, .34f)));
                if (change.Boarded)
                {
                    change.Boards = Boards(work);
                }
            }
        }

        var elapsed = change.Time - Drop;
        Hoist(id, 1 - Mathf.SmoothStep(.06f, Raise, elapsed));
        for (var i = 0; i < change.Boards.Length; i++)
        {
            var t = Mathf.SmoothStep(i * .05f, .39f + i * .05f, elapsed);
            var side = i % 2 == 0 ? 1 : -1;
            var plank = change.Boards[i];
            plank.Position = new Vector3(side * t * .68f, (.19f + i * .107f) * (1 - t * t), -.04f + .27f * t);
            plank.Rotation = new Vector3(.35f * t, side * t * .65f, .09f + side * t * .34f);
            plank.Transparency = Mathf.SmoothStep(.54f, 1, t);
        }

        if (elapsed >= Raise)
        {
            change.Clear();
            _pending.Remove(id);
        }
    }

    private void Hoist(MapObjectId id, float drop)
    {
        if (_flags.TryGetValue(id, out var flag))
        {
            flag.Batch.SetHeight(flag.Slot, flag.Top - .52f * drop);
        }
    }

    // The five timbers in the ore tunnel, in the same local coordinates as mine-models.py.
    private static MeshInstance3D[] Boards(Node3D work)
    {
        var mesh = new BoxMesh
        {
            Size = new(.85f, .067f, .067f),
            Material = new StandardMaterial3D { AlbedoColor = new("745038"), Roughness = .91f },
        };
        var boards = new MeshInstance3D[5];
        for (var i = 0; i < boards.Length; i++)
        {
            boards[i] = new MeshInstance3D { Mesh = mesh };
            work.AddChild(boards[i]);
        }

        return boards;
    }

    private sealed class Change(MapPosition tile, double start, bool reopen, bool boarded)
    {
        public MapPosition Tile { get; } = tile;
        public double Start { get; } = start;
        public bool Reopen { get; } = reopen;
        public bool Boarded { get; } = boarded;
        public bool Open { get; set; }
        public bool Confirmed { get; set; }
        public float Time { get; set; }
        public Node3D? Work { get; set; }
        public MeshInstance3D[] Boards { get; set; } = [];

        public void Clear()
        {
            if (Work is { } work)
            {
                work.Visible = false;
                work.QueueFree();
            }
        }
    }
}
