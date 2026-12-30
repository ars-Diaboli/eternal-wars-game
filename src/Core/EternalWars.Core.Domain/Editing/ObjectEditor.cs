using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Editing;

/// <summary>Places and removes map objects, links gates and flags owned objects (mines, providers, garrisons, dwellings).</summary>
public sealed class ObjectEditor
{
    private readonly EditorContext _context;
    private readonly HeightEditor _heights;
    private readonly MapMover _mover;
    private readonly SceneryTurner _turner;

    internal ObjectEditor(EditorContext context, HeightEditor heights, MapMover mover, SceneryTurner turner)
    {
        _context = context;
        _heights = heights;
        _mover = mover;
        _turner = turner;
    }

    private Game.GameState Scenario => _context.Scenario;

    /// <summary>Whether an object of <paramref name="definition"/> fits with its top-left tile on <paramref name="topLeft"/> (<see cref="PlacementRules.Fits(Game.GameState, MapObjectDefinition, MapPosition)"/>).</summary>
    public EditResult CanPlace(MapObjectDefinition definition, MapPosition topLeft) => PlacementRules.Fits(Scenario, definition, topLeft);

    /// <summary>Whether the map may hold one more object of <paramref name="definition"/>: the Eyes of a colour and the obelisks are counted.</summary>
    public EditResult CheckLimit(MapObjectDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return PlacementRules.CheckLimits(Scenario, [definition]);
    }

    /// <summary>Places an object; a multi-tile one with an entrance (a town, a mine…) gets its ground levelled in the same command (ADR-182 f).</summary>
    public EditResult Place(string definitionId, MapPosition topLeft, out MapObjectId id) => Place(definitionId, topLeft, out id, null);

    // The browser knows the recruit before placement. Check and level just its cells, even against the map edge.
    internal EditResult Place(string definitionId, MapPosition topLeft, out MapObjectId id, Common.CreatureId? recruit)
    {
        id = default;
        if (!_context.Catalog.TryGet(definitionId, out var definition))
        {
            return EditResult.InvalidTarget;
        }

        // Direct placement by catalog id has no browser entry. Its default recruit still determines the footprint.
        if (recruit is null && definition.Id == BuiltInMapObjects.Dwelling && MapObject.Create(default, definition, default) is CreatureDwelling dwelling)
        {
            recruit = dwelling.Creature;
        }

        if (recruit is { } line)
        {
            definition = BuiltInMapObjects.DwellingFor(definition, line);
        }

        var check = CanPlace(definition, topLeft);
        if (check != EditResult.Ok)
        {
            return check;
        }

        var limit = CheckLimit(definition);
        if (limit != EditResult.Ok)
        {
            return limit;
        }

        var mapObject = recruit is { } sold
            ? new CreatureDwelling(Scenario.NextObjectId(), definition, topLeft, sold)
            : MapObject.Create(Scenario.NextObjectId(), definition, topLeft);
        id = mapObject.Id;
        var ground = _heights.Under(mapObject); // levelled first, so the object's view is built on its ground
        _context.RunPlacement(
            Texts.Line("edit.object.place", ("object", definition.Name)),
            () =>
            {
                ground?.Apply();
                _context.AddObject(mapObject);
            },
            () =>
            {
                _context.RemoveObject(mapObject);
                ground?.Revert();
            },
            () => UndoHistory.SmallStep + (ground?.Bytes ?? 0));
        return EditResult.Ok;
    }

    /// <summary>
    /// Moves an object so that its top-left tile is <paramref name="topLeft"/> on its level (<see cref="MapMover"/>): the footprint is
    /// checked and the ground levelled as placement does; its links, owner and contents stay.
    /// </summary>
    public EditResult Move(MapObjectId id, MapPosition topLeft) =>
        _context.Object<MapObject>(id) is not { } mapObject ? EditResult.InvalidTarget
        : topLeft.Level != mapObject.Position.Level ? EditResult.InvalidValue
        : _mover.Move(Texts.Line("edit.object.move", ("object", mapObject.Definition.Name)), [mapObject], [], topLeft.X - mapObject.Position.X,
            topLeft.Y - mapObject.Position.Y);

    /// <summary>
    /// Whether the eligible objects <paramref name="ids"/> can be turned a quarter turn clockwise (<paramref name="mirror"/>: mirrored
    /// left to right instead), and the cells they would take. <see cref="EditResult.InvalidTarget"/> when there is none or one of them is
    /// ineligible for the requested transform.
    /// </summary>
    public MoveCheck CheckTurn(IEnumerable<MapObjectId> ids, bool mirror = false) =>
        Pieces(ids, mirror) is { } pieces ? _turner.Check(pieces, mirror) : new MoveCheck(EditResult.InvalidTarget, []);

    /// <summary>
    /// Turns the eligible objects a quarter turn clockwise (EDIT-6, ADR-252), each round the middle of its own box, as one undo step.
    /// The turned shapes must fit as placed ones do (on the map, on no other object or hero); when one does not, nothing is turned.
    /// </summary>
    public EditResult Rotate(IEnumerable<MapObjectId> ids) => Turn(ids, mirror: false);

    /// <summary>Mirrors the eligible objects left to right, each in its own box, as one undo step; the rules are <see cref="Rotate"/>'s.</summary>
    public EditResult Mirror(IEnumerable<MapObjectId> ids) => Turn(ids, mirror: true);

    private EditResult Turn(IEnumerable<MapObjectId> ids, bool mirror)
    {
        if (Pieces(ids, mirror) is not { } pieces)
        {
            return EditResult.InvalidTarget;
        }

        var step = (pieces.Count, mirror) switch
        {
            (1, true) => Texts.Line("edit.scenery.mirror", ("object", pieces[0].Definition.Name)),
            (1, false) => Texts.Line("edit.scenery.rotate", ("object", pieces[0].Definition.Name)),
            (var count, true) => Texts.Plural("edit.scenery.mirror-many", count),
            (var count, false) => Texts.Plural("edit.scenery.rotate-many", count),
        };
        return _turner.Turn(step, pieces, mirror);
    }

    /// <summary>Every requested object must support this transform.</summary>
    private List<MapObject>? Pieces(IEnumerable<MapObjectId> ids, bool mirror)
    {
        var wanted = ids.ToHashSet();
        var pieces = Scenario.Objects.Where(s => wanted.Contains(s.Id) && (mirror ? s.Definition.CanMirror : s.Definition.CanRotate)).ToList();
        return pieces.Count == 0 || pieces.Count != wanted.Count ? null : pieces;
    }

    public EditResult Remove(MapObjectId id)
    {
        if (_context.Object<MapObject>(id) is not { } mapObject)
        {
            return EditResult.InvalidTarget;
        }

        // Whatever points at the removed object loses its link: a two-way partner, or one-way entrances.
        var dependents = mapObject switch
        {
            TwoWayGate { LinkedGate: { } partner } => new List<MapObjectId> { partner },
            OneWayGateExit => Scenario.ObjectsOf<OneWayGateEntrance>().Where(e => e.Exit == id).Select(e => e.Id).ToList(),
            _ => new List<MapObjectId>(),
        };
        var links = SnapshotLinks([id, .. dependents]);
        var index = -1;
        _context.Run(
            Texts.Line("edit.object.remove", ("object", mapObject.Definition.Name)),
            () =>
            {
                dependents.ForEach(d => SetLink(d, null));
                index = _context.RemoveObject(mapObject);
            },
            () =>
            {
                _context.AddObject(mapObject, index);
                RestoreLinks(links);
            });
        return EditResult.Ok;
    }

    /// <summary>
    /// Names an object (ADR-257), trimmed (<see cref="MapObject.IsFitName"/>: at most <see cref="MapObject.NameLength"/> characters, not only
    /// digits); blank takes the name away (a town's goes back to its definition's). Names should be unique: <see cref="MapValidator"/> reports two
    /// objects of one name.
    /// </summary>
    public EditResult SetName(MapObjectId id, string? name)
    {
        if (_context.Object<MapObject>(id) is not { } mapObject)
        {
            return EditResult.InvalidTarget;
        }

        var next = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        if (next is not null && !MapObject.IsFitName(next))
        {
            return EditResult.InvalidValue;
        }

        if (mapObject is Towns.Town && next == mapObject.Definition.Name)
        {
            next = null; // a town named as its definition has no name of its own
        }

        _context.Edit(Texts.Line("edit.object.rename", ("object", mapObject.Definition.Name)), () => mapObject.GivenName, value =>
        {
            mapObject.Rename(value);
            _context.Publish(new MapObjectChanged(mapObject.Id));
        }, next);
        return EditResult.Ok;
    }

    /// <summary>Points a one-way entrance at an exit (or clears it with null).</summary>
    public EditResult SetGateExit(MapObjectId entranceId, MapObjectId? exitId)
    {
        if (_context.Object<OneWayGateEntrance>(entranceId) is not { } entrance ||
            (exitId is { } e && _context.Object<OneWayGateExit>(e) is null))
        {
            return EditResult.InvalidTarget;
        }

        _context.Edit(Texts.Line("edit.object.gate-exit"), () => entrance.Exit, value => SetLink(entrance.Id, value), exitId);
        return EditResult.Ok;
    }

    /// <summary>Links two two-way gates both ways, unlinking whatever they were linked to before.</summary>
    public EditResult LinkGates(MapObjectId first, MapObjectId second)
    {
        if (first == second || _context.Object<TwoWayGate>(first) is not { } a || _context.Object<TwoWayGate>(second) is not { } b)
        {
            return EditResult.InvalidTarget;
        }

        var links = SnapshotLinks(a.Id, b.Id, a.LinkedGate, b.LinkedGate);
        _context.Run(
            Texts.Line("edit.object.link-gates"),
            () =>
            {
                foreach (var old in new[] { a.LinkedGate, b.LinkedGate })
                {
                    if (old is { } partner && partner != a.Id && partner != b.Id)
                    {
                        SetLink(partner, null);
                    }
                }

                SetLink(a.Id, b.Id);
                SetLink(b.Id, a.Id);
            },
            () => RestoreLinks(links));
        return EditResult.Ok;
    }

    /// <summary>
    /// Gives a town, a mine, a map dwelling, a resource provider or a map garrison to a player from the start (null = neutral), as one undo step.
    /// A provider given to a player counts as claimed (its first flagging brings no week's output, ADR-079); a neutral one does not.
    /// </summary>
    public EditResult SetOwner(MapObjectId id, PlayerId? owner)
    {
        if (Scenario.FindObject(id) is not IFlaggable flagged)
        {
            return EditResult.InvalidTarget;
        }

        if (owner is { } player && !Scenario.HasPlayer(player))
        {
            return EditResult.UnknownPlayer;
        }

        _context.Edit(OwnerStep(flagged), () => flagged.Owner, value => GiveTo(flagged, value), owner);
        return EditResult.Ok;
    }

    /// <summary>Gives a mine a guard that must be beaten before the first flagging (null removes it).</summary>
    public EditResult SetMineGuard(MapObjectId id, GuardStack? guard)
    {
        if (_context.Object<Mine>(id) is not { } mine)
        {
            return EditResult.InvalidTarget;
        }

        if (guard is not null && !Scenario.Creatures.Contains(guard.Creature))
        {
            return EditResult.UnknownCreature;
        }

        if (guard?.Count < 1)
        {
            return EditResult.InvalidValue;
        }

        _context.Edit(Texts.Line("edit.object.mine-guard"), () => mine.Guard, value =>
        {
            mine.Guard = value;
            _context.Publish(new MapObjectChanged(mine.Id));
        }, guard);
        return EditResult.Ok;
    }

    /// <summary>
    /// Edits a map dwelling (ADR-054): its creature, its owner and the creatures waiting in it (null = one week's growth when
    /// the game starts). Map dwellings sell base creatures only (ADR-073).
    /// </summary>
    public EditResult SetDwelling(MapObjectId id, Common.CreatureId creature, PlayerId? owner, int? available)
    {
        if (_context.Object<CreatureDwelling>(id) is not { } dwelling)
        {
            return EditResult.InvalidTarget;
        }

        if (!Scenario.Creatures.Contains(creature))
        {
            return EditResult.UnknownCreature;
        }

        if (Scenario.Creatures.IsUpgrade(creature))
        {
            return EditResult.UpgradedCreature;
        }

        if (owner is { } player && !Scenario.HasPlayer(player))
        {
            return EditResult.UnknownPlayer;
        }

        if (available < 0)
        {
            return EditResult.InvalidValue;
        }

        var previous = (dwelling.Creature, dwelling.Owner, dwelling.Available);
        if (previous == (creature, owner, available))
        {
            return EditResult.Ok;
        }

        var footprint = BuiltInMapObjects.DwellingFor(dwelling.Definition, creature).Footprint;
        var resize = footprint != dwelling.Footprint;
        GroundEdit? ground = null;
        if (resize)
        {
            foreach (var (dx, dy, cell) in footprint.OccupiedCells.Except(dwelling.Footprint.OccupiedCells))
            {
                var check = PlacementRules.Fits(Scenario, dwelling.Position.Offset(dx, dy), cell, placing: dwelling.Kind);
                if (check != EditResult.Ok)
                {
                    return check;
                }
            }

            ground = _heights.Under(dwelling);
        }

        _context.Run(Texts.Line("edit.object.dwelling"),
            () => Set((creature, owner, available), undo: false),
            () => Set(previous, undo: true),
            () => UndoHistory.SmallStep + (ground?.Bytes ?? 0));
        return EditResult.Ok;

        void Set((Common.CreatureId Creature, PlayerId? Owner, int? Available) value, bool undo)
        {
            var before = dwelling.Owner;
            // Unindex the old footprint, keeping the same object, selection and order for the inspector and undo.
            var index = resize ? Scenario.RemoveObject(dwelling) : -1;
            (dwelling.Creature, dwelling.Owner, dwelling.Available) = value;
            if (resize)
            {
                Scenario.AddObject(dwelling, index);
                if (undo) ground?.Revert();
                else ground?.Apply();
            }

            _context.Publish(new MapObjectChanged(dwelling.Id));
            if (before != value.Owner)
            {
                Ownership.Announce(dwelling, before, _context.Bus); // after the change as a whole, as SetOwner would
            }
        }
    }

    /// <summary>The owner step of every edit that gives an object to a player (<see cref="Ownership.SetOwner"/>, which tells the views).</summary>
    private void GiveTo(IFlaggable flagged, PlayerId? owner)
    {
        if (flagged is ResourceProvider provider)
        {
            provider.WasClaimed = owner is not null;
        }

        Ownership.SetOwner(flagged, owner, _context.Bus);
    }

    /// <summary>What an owner step is called in the undo history: "Set mine owner".</summary>
    private static string OwnerStep(IFlaggable flagged) => flagged switch
    {
        Towns.Town => Texts.Line("edit.owner.town"),
        Mine => Texts.Line("edit.owner.mine"),
        CreatureDwelling => Texts.Line("edit.owner.dwelling"),
        ResourceProvider => Texts.Line("edit.owner.provider"),
        MapGarrison => Texts.Line("edit.owner.garrison"),
        _ => Texts.Line("edit.owner.object"),
    };

    /// <summary>Sets a two-way gate's partner or a one-way entrance's exit.</summary>
    private void SetLink(MapObjectId gateId, MapObjectId? linked)
    {
        switch (Scenario.GetObject(gateId))
        {
            case TwoWayGate gate:
                gate.LinkedGate = linked;
                break;
            case OneWayGateEntrance entrance:
                entrance.Exit = linked;
                break;
            default:
                throw new InvalidOperationException($"{gateId} is not a linkable gate.");
        }

        _context.Publish(new GateLinkChanged(gateId, linked));
    }

    private Dictionary<MapObjectId, MapObjectId?> SnapshotLinks(params MapObjectId?[] gateIds) =>
        gateIds.OfType<MapObjectId>()
            .Distinct()
            .Select(Scenario.FindObject) // the index, not a walk over every object: erasing many objects calls this once each
            .Where(o => o is TwoWayGate or OneWayGateEntrance)
            .ToDictionary(o => o!.Id, o => o!.TeleportTarget);

    private void RestoreLinks(Dictionary<MapObjectId, MapObjectId?> links)
    {
        foreach (var (gate, linked) in links)
        {
            SetLink(gate, linked);
        }
    }
}
