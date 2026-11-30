using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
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

    public EditResult CanPlace(MapObjectDefinition definition, MapPosition topLeft)
    {
        var probe = MapObject.Create(default, definition, topLeft);
        foreach (var (position, cell) in probe.OccupiedCells())
        {
            if (!Scenario.Map.Contains(position))
            {
                return EditResult.OutOfBounds;
            }

            if (Scenario.ObjectCellAt(position) is not null || Scenario.HeroAt(position) is not null)
            {
                return EditResult.Overlaps;
            }

            if (cell == FootprintCell.Visit && !Scenario.Terrains.IsPassable(Scenario.Map.GetTerrain(position)))
            {
                return EditResult.ImpassableTerrain;
            }
        }

        return EditResult.Ok;
    }

    /// <summary>Whether the map may hold one more object of <paramref name="definition"/>: the Eyes of a colour and the obelisks are counted.</summary>
    public EditResult CheckLimit(MapObjectDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return definition.Kind == MapObjectKind.MagiEye && Scenario.Objects.OfType<MagiEye>().Count(e => e.Colour == definition.Colour) >= MagiWindow.MaxEyes
            ? EditResult.TooManyEyes
            : definition.Kind == MapObjectKind.Obelisk && Scenario.ObjectsOf<Obelisk>().Count() >= GrailRules.MaxObelisks
                ? EditResult.TooManyObelisks
                : EditResult.Ok;
    }

    /// <summary>Places an object; a multi-tile one with an entrance (a town, a mine…) gets its ground levelled in the same command (ADR-182 f).</summary>
    public EditResult Place(string definitionId, MapPosition topLeft, out MapObjectId id)
    {
        id = default;
        if (!_context.Catalog.TryGet(definitionId, out var definition))
        {
            return EditResult.InvalidTarget;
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

        var mapObject = MapObject.Create(Scenario.NextObjectId(), definition, topLeft);
        id = mapObject.Id;
        var ground = _heights.Under(mapObject); // levelled first, so the object's view is built on its ground
        _context.Run(
            $"Place {definition.Name}",
            () =>
            {
                ground?.Apply();
                _context.AddObject(mapObject);
            },
            () =>
            {
                _context.RemoveObject(mapObject);
                ground?.Revert();
            });
        return EditResult.Ok;
    }

    /// <summary>
    /// Moves an object so that its top-left tile is <paramref name="topLeft"/> on its level (<see cref="MapMover"/>): the footprint is
    /// checked and the ground levelled as placement does; its links, owner and contents stay.
    /// </summary>
    public EditResult Move(MapObjectId id, MapPosition topLeft) =>
        _context.Object<MapObject>(id) is not { } mapObject ? EditResult.InvalidTarget
        : topLeft.Level != mapObject.Position.Level ? EditResult.InvalidValue
        : _mover.Move($"Move {mapObject.Definition.Name}", [mapObject], [], topLeft.X - mapObject.Position.X, topLeft.Y - mapObject.Position.Y);

    /// <summary>
    /// Whether the pieces of scenery <paramref name="ids"/> can be turned a quarter turn clockwise (<paramref name="mirror"/>: mirrored
    /// left to right instead), and the cells they would take. <see cref="EditResult.InvalidTarget"/> when there is none or one of them is
    /// not scenery: game objects keep their facing.
    /// </summary>
    public MoveCheck CheckTurn(IEnumerable<MapObjectId> ids, bool mirror = false) =>
        Pieces(ids) is { } pieces ? _turner.Check(pieces, mirror) : new MoveCheck(EditResult.InvalidTarget, []);

    /// <summary>
    /// Turns the pieces of scenery a quarter turn clockwise (EDIT-6, ADR-252), each round the middle of its own box, as one undo step.
    /// The turned shapes must fit as placed ones do (on the map, on no other object or hero); when one does not, nothing is turned.
    /// </summary>
    public EditResult Rotate(IEnumerable<MapObjectId> ids) => Turn(ids, mirror: false);

    /// <summary>Mirrors the pieces of scenery left to right, each in its own box, as one undo step; the rules are <see cref="Rotate"/>'s.</summary>
    public EditResult Mirror(IEnumerable<MapObjectId> ids) => Turn(ids, mirror: true);

    private EditResult Turn(IEnumerable<MapObjectId> ids, bool mirror)
    {
        if (Pieces(ids) is not { } pieces)
        {
            return EditResult.InvalidTarget;
        }

        var verb = mirror ? "Mirror" : "Rotate";
        return _turner.Turn(pieces.Count == 1 ? $"{verb} {pieces[0].Definition.Name}" : $"{verb} {pieces.Count} pieces of scenery", pieces, mirror);
    }

    /// <summary>The scenery of those ids in the scenario's order; null when there is none or an id is not scenery on the map.</summary>
    private List<Scenery>? Pieces(IEnumerable<MapObjectId> ids)
    {
        var wanted = ids.ToHashSet();
        var pieces = Scenario.Objects.OfType<Scenery>().Where(s => wanted.Contains(s.Id)).ToList();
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
            $"Remove {mapObject.Definition.Name}",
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

        _context.Edit($"Rename the {mapObject.Definition.Name}", () => mapObject.GivenName, value =>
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

        _context.Edit("Set gate exit", () => entrance.Exit, value => SetLink(entrance.Id, value), exitId);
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
            "Link gates",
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

        _context.Edit($"Set {OwnedName(flagged)} owner", () => flagged.Owner, value => GiveTo(flagged, value), owner);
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

        _context.Edit("Set mine guard", () => mine.Guard, value =>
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

        _context.Edit<(Common.CreatureId Creature, PlayerId? Owner, int? Available)>("Edit dwelling", () => (dwelling.Creature, dwelling.Owner, dwelling.Available), value =>
        {
            (dwelling.Creature, dwelling.Available) = (value.Creature, value.Available);
            _context.Publish(new MapObjectChanged(dwelling.Id));
            GiveTo(dwelling, value.Owner);
        }, (creature, owner, available));
        return EditResult.Ok;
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
    private static string OwnedName(IFlaggable flagged) => flagged switch
    {
        Towns.Town => "town",
        Mine => "mine",
        CreatureDwelling => "dwelling",
        ResourceProvider => "provider",
        MapGarrison => "garrison",
        _ => "object",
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
            .Select(id => Scenario.Objects.FirstOrDefault(o => o.Id == id))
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
