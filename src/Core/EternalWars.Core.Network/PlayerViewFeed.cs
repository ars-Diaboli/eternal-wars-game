using System.Buffers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;

namespace EternalWars.Core.Network;

/// <summary>
/// The host's side of one client's view (ADR-193, MP-3): what the player may see of the game, sent as it changes. The host's rules keep the
/// player's fog and memory; this sends
/// <list type="bullet">
/// <item>the player's own heroes, towns and everything it owns, as they are;</item>
/// <item>other heroes while the player sees them, taken away when it no longer does, and the heroes of the battle it fights while it lasts
/// (a tournament's champions meet from zones that never saw each other, ADR-366);</item>
/// <item>map objects while any of their cells is in the player's sight; out of sight the client keeps them as last sent ("as last seen"), and
/// an object the player remembers but has not seen since joining comes as a bare object of its kind;</item>
/// <item>the game's date, whose turn it is and the outcome; a question only when it is the player's; a battle only when the player fights it;</item>
/// <item>of other players their name, team and whether they are out, never their resources;</item>
/// <item>the events the player may see (<see cref="Shows"/>).</item>
/// </list>
/// Nothing else under the player's fog is ever sent: no other hero it does not see, no other object it has not seen, not the seed.
/// </summary>
/// <remarks>
/// An update compares each piece it looks at with what was last sent of it, by a hash of its JSON. After only <see cref="Localised"/> events it
/// looks only at the pieces that may have changed: the heroes and objects those events (and the command) name, a named hero's town (whose
/// garrison it may be), the objects on tiles that came into sight or went out of it, those whose memory changed, and any piece not sent yet.
/// After any other event (a new turn, day or week, a battle, a spell, an event the list does not know) it looks at every piece, so nothing the
/// rules change without naming it is missed.
/// </remarks>
internal sealed class PlayerViewFeed(GameState state, PlayerId viewer)
{
    /// <summary>The <see cref="Audience.Special"/> events, each decided in <see cref="ShowsSpecial"/>.</summary>
    internal static readonly IReadOnlySet<Type> SpecialEvents =
        new HashSet<Type> { typeof(CommandExecuted), typeof(DecisionRequested), typeof(DecisionResolved), typeof(HeroMoved), typeof(HeroTeleported),
            typeof(HeroDismissed) };

    /// <summary>
    /// The events after which an update looks only at the pieces they name: their rules change no hero or map object they do not name (a player's
    /// resources, fog and memory are looked at in every update). Most of what a computer player's turn publishes; <see cref="CommandExecuted"/>
    /// only for the <see cref="LocalisedCommands"/>.
    /// </summary>
    internal static readonly IReadOnlySet<Type> Localised = new HashSet<Type>
    {
        typeof(CommandExecuted), typeof(HeroMoved), typeof(SightChanged), typeof(TilesRevealed), typeof(KnownObjectsChanged), typeof(ResourcesChanged),
        typeof(MapObjectVisited), typeof(MapObjectCollected), typeof(ResourcePileCollected), typeof(ResourcesFound), typeof(MapObjectRemoved),
        typeof(ObeliskVisited), typeof(ObjectOwnerChanged), typeof(MineGuardDefeated),
        typeof(GuardJoined), typeof(ArmyChanged), typeof(GarrisonChanged), typeof(CreaturesRecruited), typeof(DwellingRecruited), typeof(StackUpgraded),
        typeof(DwellingCreaturesGrew), typeof(TownCreaturesGrew), typeof(TownBuilt), typeof(DwellingBuilt), typeof(HeroHired),
        typeof(HeroExperienceGained), typeof(HeroMovementRestored), typeof(HeroManaRestored), typeof(HeroManaSpent),
    };

    /// <summary>The commands whose rules publish an event for each hero and object they change (any other makes the next update look at everything).</summary>
    internal static readonly IReadOnlySet<Type> LocalisedCommands = new HashSet<Type>
    {
        typeof(MoveHeroCommand), typeof(StepHeroCommand), typeof(RecruitCommand), typeof(RecruitAtDwellingCommand), typeof(BuildCommand),
        typeof(BuildDwellingCommand), typeof(UpgradeStackCommand), typeof(MoveTownStackCommand), typeof(MoveStackCommand), typeof(HireHeroCommand),
    };

    private static readonly string[] KindNames = ["game", "player", "object", "hero", "retired", "caravans"];

    private static readonly Dictionary<Type, EventShape> ShapesByType = [];

    private readonly StateCodec _codec = new(state);

    /// <summary>A hash of the JSON last sent of each piece of the view (128 bits of SHA-256: a missed change would need a collision).</summary>
    private readonly Dictionary<Piece, UInt128> _sent = [];

    private readonly ArrayBufferWriter<byte> _json = new();
    private readonly Utf8JsonWriter _writer = new(Stream.Null);

    private readonly Dictionary<MapObjectId, KnownObject> _memory = [];
    private readonly List<JsonNode> _events = [];
    private readonly List<MapPosition> _explored = [];

    /// <summary>The heroes and objects named since the last update (<see cref="Localised"/>).</summary>
    private readonly HashSet<HeroId> _namedHeroes = [];

    private readonly HashSet<MapObjectId> _namedObjects = [];
    private HashSet<MapPosition> _sight = [];
    private readonly HashSet<MapObjectId> _changedMemory = [];
    private readonly HashSet<MapObjectId> _visible = [];
    private readonly HashSet<int> _shownHeroes = [];
    private bool _sightChanged;

    /// <summary>The next update looks at every piece: the first, and any after an event not <see cref="Localised"/>.</summary>
    private bool _everything = true;

    /// <summary><see cref="GameState.HeroMoveCount"/> at the last update.</summary>
    private long _heroMoves = -1;

    private int _sequence;

    /// <summary>A piece of the view: its kind (the <see cref="ViewChange.Kind"/>) and id.</summary>
    private enum PieceKind
    {
        Game,
        Player,
        Object,
        Hero,
        Retired,
        Caravans,
    }

    public PlayerId Viewer => viewer;

    /// <summary>Every update looks at every piece, as if no event were <see cref="Localised"/> (what the tests compare the others with).</summary>
    internal bool LooksAtEverything { get; init; }

    /// <summary>How many updates looked only at the pieces named since the one before.</summary>
    internal int PartialUpdates { get; private set; }

    /// <summary>Notes an event the host's game just published, if the player may see it; <paramref name="battleSides"/> fight the current battle.</summary>
    public void Capture(IEvent e, IReadOnlyCollection<PlayerId> battleSides)
    {
        if (e is KnownObjectsChanged known && known.Player == viewer)
        {
            _changedMemory.UnionWith(known.Objects);
        }

        if (e is SightChanged sight && sight.Player == viewer)
        {
            _sightChanged = true;
            // LastSeenDay changes on leaving sight, even without a KnownObjectsChanged event.
            state.Memory.VisitBodies(viewer, sight.Left, id => _changedMemory.Add(id));
            state.Memory.VisitBodies(viewer, sight.Entered, id => _namedObjects.Add(id));
        }

        if (battleSides.Contains(viewer) || !BattleOnly(e))
        {
            Note(e);
        }
        if (e is TilesRevealed revealed && revealed.Player == viewer)
        {
            _explored.AddRange(revealed.Positions);
        }

        if (Shows(e, battleSides))
        {
            _events.Add(_codec.Write<IEvent>(e)!);
        }
    }

    // Battle outcomes can also change the adventure map. Keep the end and its aftermath conservative.
    private static bool BattleOnly(IEvent e) => e is not BattleEnded && (EventShape.Of(e.GetType()).Audience == Audience.BattleSides
        || e is CommandExecuted { Command: IBattleCommand } or DecisionRequested { Decision: BattleDecision } or DecisionResolved { Decision: BattleDecision });

    /// <summary>The first update: the whole view.</summary>
    public ViewUpdate First()
    {
        _explored.Clear();
        _explored.AddRange(state.Fog.ExploredOf(viewer));
        _events.Clear();
        _everything = true;
        return Next()!;
    }

    /// <summary>What changed since the last update; null when nothing did.</summary>
    public ViewUpdate? Next()
    {
        var everything = _everything || LooksAtEverything;
        PartialUpdates += everything ? 0 : 1;

        // Recheck visibility after movement. The shared movement counter itself stays off the wire.
        var heroesMoved = _heroMoves != state.HeroMoveCount;
        _heroMoves = state.HeroMoveCount;
        var changes = new List<ViewChange>();
        Put(changes, new Piece(PieceKind.Game, 0), GameView.Of(state, viewer));
        foreach (var player in state.Players)
        {
            Put(changes, new Piece(PieceKind.Player, player.Id.Value), PlayerView.Of(player, viewer));
        }

        // The memory is compared before the objects (and sent after them): an object the player remembers anew or otherwise is looked at again.
        var memory = new List<ViewChange>();
        var scan = _sequence == 0 || LooksAtEverything;
        var remembered = PutMemory(memory, scan);
        var now = (scan || _sightChanged) && state.Fog.Mode != FogMode.PermanentReveal ? state.Fog.SightOf(viewer) : null;
        var sightNow = now is null ? null : new HashSet<MapPosition>(now);
        var looked = LookedAt(remembered, sightNow, heroesMoved);
        if (everything)
        {
            if (scan)
            {
                looked.UnionWith(_memory.Keys);
            }
            looked.UnionWith(state.Flaggables.OfType<MapObject>().Where(Owns).Select(o => o.Id));
            looked.UnionWith(_visible);
        }

        PutObjects(changes, looked);
        _changedMemory.Clear();
        _sightChanged = false;
        changes.AddRange(memory);
        PutHeroes(changes, everything || heroesMoved);
        Put(changes, new Piece(PieceKind.Retired, 0), state.RetiredHeroesOf(viewer).ToList());
        Put(changes, new Piece(PieceKind.Caravans, 0), state.Caravans.Where(c => c.Owner == viewer).ToList());

        IReadOnlyList<MapPosition>? sight = null;
        if (sightNow is not null && !_sight.SetEquals(sightNow))
        {
            _sight = sightNow;
            sight = [.. now!];
        }

        _everything = false;
        _namedHeroes.Clear();
        _namedObjects.Clear();
        if (changes.Count == 0 && _explored.Count == 0 && sight is null && _events.Count == 0)
        {
            return null;
        }

        var update = new ViewUpdate(++_sequence, changes, [.. _explored], sight, [.. _events]);
        _explored.Clear();
        _events.Clear();
        return update;
    }

    /// <summary>
    /// Whether the player may see the event, by the event's declared <see cref="Audience"/> (ADR-202). An event that declares none is
    /// never shown.
    /// </summary>
    internal bool Shows(IEvent e, IReadOnlyCollection<PlayerId> battleSides)
    {
        var shape = EventShape.Of(e.GetType());
        return shape.Audience switch
        {
            Audience.Everyone => true,
            Audience.Owner => shape.Owner?.GetValue(e) is PlayerId owner && owner == viewer,
            Audience.Witnesses => Witnesses(e, shape.Subjects),
            Audience.BattleSides => battleSides.Contains(viewer),
            Audience.Special => ShowsSpecial(e, battleSides),
            _ => false,
        };
    }

    private bool ShowsSpecial(IEvent e, IReadOnlyCollection<PlayerId> battleSides)
    {
        switch (e)
        {
            case CommandExecuted executed:
                return executed.Command.Player == viewer;
            case DecisionRequested or DecisionResolved:
                var decision = e is DecisionRequested requested ? requested.Decision : ((DecisionResolved)e).Decision;
                return decision is BattleDecision ? battleSides.Contains(viewer) : GameView.Asks(state, decision) == viewer;
            case HeroMoved moved:
                return SeesHeroAt(moved.Hero, moved.From, moved.To);
            case HeroTeleported teleported:
                return SeesHeroAt(teleported.Hero, teleported.From, teleported.To);
            case HeroDismissed dismissed: // gone by now, from the map or from a garrison the view never held as a hero
                return dismissed.Owner == viewer || SeesHero(dismissed.Hero) || (dismissed.Town is { } town && SeesObject(town));
            default:
                return false;
        }
    }

    /// <summary>The player sees a hero the event names; naming no hero, an object it names.</summary>
    private bool Witnesses(IEvent e, PropertyInfo[] subjects)
    {
        var heroes = new List<HeroId>();
        var objects = new List<MapObjectId>();
        foreach (var property in subjects)
        {
            switch (property.GetValue(e))
            {
                case HeroId hero:
                    heroes.Add(hero);
                    break;
                case MapObjectId mapObject:
                    objects.Add(mapObject);
                    break;
                case IEnumerable<HeroId> many:
                    heroes.AddRange(many);
                    break;
                case IEnumerable<MapObjectId> many:
                    objects.AddRange(many);
                    break;
            }
        }

        return heroes.Count > 0 ? heroes.Any(SeesHero) : objects.Any(SeesObject);
    }

    /// <summary>
    /// What <see cref="Shows"/> reads of an event type: its declared audience (null when it declares none), the property naming the player an
    /// <see cref="Audience.Owner"/> event is for, and the properties naming the heroes and objects a <see cref="Audience.Witnesses"/> event is about.
    /// </summary>
    internal sealed record EventShape(Audience? Audience, PropertyInfo? Owner, PropertyInfo[] Subjects)
    {
        public static EventShape Of(Type type)
        {
            lock (ShapesByType)
            {
                if (!ShapesByType.TryGetValue(type, out var shape))
                {
                    var properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                        .Where(p => p.GetIndexParameters().Length == 0 && p.Name != "EqualityContract").ToArray();
                    shape = new EventShape(
                        type.GetCustomAttribute<SeenByAttribute>()?.Audience,
                        properties.FirstOrDefault(p => p.PropertyType == typeof(PlayerId) && p.Name is "Player" or "Owner"),
                        properties.Where(p => Names<HeroId>(p.PropertyType) || Names<MapObjectId>(p.PropertyType)).ToArray());
                    ShapesByType[type] = shape;
                }

                return shape;
            }
        }

        private static bool Names<TId>(Type type)
            where TId : struct =>
            type == typeof(TId) || type == typeof(TId?) || typeof(IEnumerable<TId>).IsAssignableFrom(type);
    }

    /// <summary>Notes what the event names for the next update to look at, or that it is to look at everything (<see cref="Localised"/>).</summary>
    private void Note(IEvent e)
    {
        if (_everything)
        {
            return;
        }

        if (!Localised.Contains(e.GetType()) || (e is CommandExecuted executed && !LocalisedCommands.Contains(executed.Command.GetType())))
        {
            _everything = true;
            return;
        }

        NoteSubjects(e);
        if (e is CommandExecuted command)
        {
            NoteSubjects(command.Command);
        }
    }

    private void NoteSubjects(object named)
    {
        foreach (var property in EventShape.Of(named.GetType()).Subjects)
        {
            switch (property.GetValue(named))
            {
                case HeroId hero:
                    NoteHero(hero);
                    break;
                case MapObjectId mapObject:
                    _namedObjects.Add(mapObject);
                    break;
                case IEnumerable<HeroId> many:
                    foreach (var hero in many)
                    {
                        NoteHero(hero);
                    }

                    break;
                case IEnumerable<MapObjectId> many:
                    _namedObjects.UnionWith(many);
                    break;
            }
        }
    }

    /// <summary>A named hero, and the town whose garrison it is (a garrison hero is written within its town).</summary>
    private void NoteHero(HeroId hero)
    {
        _namedHeroes.Add(hero);
        if (state.GarrisonOf(hero) is { } town)
        {
            _namedObjects.Add(town.Id);
        }
    }

    /// <summary>
    /// The objects an update after only <see cref="Localised"/> events looks at (besides those not sent yet): the named ones, those whose memory
    /// changed, those on tiles that came into sight or went out of it (under a permanent reveal, where what is explored is in sight, the tiles
    /// revealed since), and the towns with a garrison hero once a hero moved.
    /// </summary>
    private HashSet<MapObjectId> LookedAt(IEnumerable<MapObjectId> remembered, HashSet<MapPosition>? sightNow, bool heroesMoved)
    {
        var looked = new HashSet<MapObjectId>(_namedObjects);
        looked.UnionWith(remembered);
        if (heroesMoved)
        {
            looked.UnionWith(state.ObjectsOf<Town>().Where(t => t.GarrisonHero is not null).Select(t => t.Id));
        }

        if (sightNow is not null && !_sight.SetEquals(sightNow))
        {
            foreach (var position in sightNow)
            {
                if (!_sight.Contains(position))
                {
                    LookAt(position);
                }
            }

            foreach (var position in _sight)
            {
                if (!sightNow.Contains(position))
                {
                    LookAt(position);
                }
            }
        }

        foreach (var position in _explored)
        {
            LookAt(position);
        }

        return looked;

        void LookAt(MapPosition position)
        {
            if (state.ObjectCellAt(position) is { Object: var mapObject })
            {
                looked.Add(mapObject.Id);
            }
        }
    }

    private Hero? FindHero(HeroId id) => state.FindHero(id);

    /// <summary>
    /// The heroes of the battle the player fights: its view holds them while it lasts, seen or not, so its screen can show the battle. A
    /// tournament's champions meet from zones that never saw each other (ADR-366). A champion from its town's garrison has come out onto the
    /// map by then, so its town stays unseen.
    /// </summary>
    private HashSet<HeroId> Fought() =>
        state.BattleOf(viewer) is { } battle ? [.. new[] { battle.Attacker.Hero, battle.Defender.Hero }.OfType<HeroId>()] : [];

    /// <summary>The player's own heroes, those it sees, and one it was shown that is gone now (its defeat, its removal).</summary>
    private bool SeesHero(HeroId id) => FindHero(id) is { } hero
        ? hero.Owner == viewer || (state.Heroes.Contains(hero) ? state.CanSee(viewer, hero) : SeesObject(state.GarrisonOf(id)!.Id))
        : _sent.ContainsKey(new Piece(PieceKind.Hero, id.Value));

    private bool SeesHeroAt(HeroId id, MapPosition from, MapPosition to) =>
        FindHero(id)?.Owner == viewer || state.Fog.IsInSight(viewer, from) || state.Fog.IsInSight(viewer, to);

    /// <summary>The player's own objects, those with a cell in its sight, and one it remembers that is gone now.</summary>
    private bool SeesObject(MapObjectId id) => state.FindObject(id) is { } mapObject
        ? Owns(mapObject) || InSight(mapObject)
        : _memory.ContainsKey(id);

    private bool Owns(MapObject mapObject) => mapObject is IFlaggable { Owner: { } owner } && owner == viewer;

    private bool InSight(MapObject mapObject) => mapObject.OccupiedCells().Any(c => state.Fog.IsInSight(viewer, c.Position));

    /// <summary>The heroes the player sees; after only <see cref="Localised"/> events, only the named ones and those not sent yet are written again.</summary>
    private void PutHeroes(List<ViewChange> changes, bool everything)
    {
        var foes = Fought();
        var shown = new List<int>();
        foreach (var hero in state.Heroes)
        {
            if (state.CanSee(viewer, hero) || foes.Contains(hero.Id))
            {
                var piece = new Piece(PieceKind.Hero, hero.Id.Value);
                shown.Add(piece.Id);
                if (everything || _namedHeroes.Contains(hero.Id) || !_sent.ContainsKey(piece))
                {
                    Put(changes, piece, hero.ForViewer(viewer));
                }
            }
        }

        _shownHeroes.ExceptWith(shown);
        foreach (var id in _shownHeroes)
        {
            Remove(changes, new Piece(PieceKind.Hero, id));
        }

        _shownHeroes.Clear();
        _shownHeroes.UnionWith(shown);
    }

    /// <summary>Reconcile only objects affected by visibility, ownership, memory or rule changes.</summary>
    private void PutObjects(List<ViewChange> changes, HashSet<MapObjectId> looked)
    {
        // Stable wire order whether this update came from an event delta or a full scan.
        foreach (var id in looked.OrderBy(id => id.Value))
        {
            var piece = new Piece(PieceKind.Object, id.Value);
            var mapObject = state.FindObject(id);
            var known = _memory.GetValueOrDefault(id);
            if (mapObject is not null && (Owns(mapObject) || (known is not null && InSight(mapObject))))
            {
                if (mapObject is not Scenery)
                {
                    _visible.Add(id);
                }

                if (LooksAtEverything || mapObject is not Scenery || !_sent.ContainsKey(piece) || _changedMemory.Contains(id))
                {
                    Put(changes, piece, mapObject.ForViewer(state, viewer));
                }
            }
            else
            {
                _visible.Remove(id);
                if (known is null)
                {
                    Remove(changes, piece);
                }
                else if (!_sent.ContainsKey(piece) && Bare(known) is { } bare)
                {
                    Put(changes, piece, bare);
                }
            }
        }
    }

    private static MapObject? Bare(KnownObject known)
    {
        try
        {
            var bare = known.CreatePlaceholder();
            if (known.Owner is { } owner && bare.GetType().GetProperty(nameof(IFlaggable.Owner)) is { CanWrite: true } flag)
            {
                flag.SetValue(bare, owner);
            }

            return bare;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Sends what the player's memory changed; returns the objects whose memory did.</summary>
    private List<MapObjectId> PutMemory(List<ViewChange> changes, bool everything)
    {
        var changed = new List<MapObjectId>();
        if (everything)
        {
            _changedMemory.UnionWith(_memory.Keys);
            _changedMemory.UnionWith(state.Memory.Of(viewer).Select(k => k.Id));
        }

        foreach (var id in _changedMemory.OrderBy(id => id.Value))
        {
            var known = state.Memory.Get(viewer, id);
            if (known is null && _memory.Remove(id))
            {
                changes.Add(new ViewChange("memory", id.Value, null));
                changed.Add(id);
            }
            else if (known is not null && _memory.GetValueOrDefault(id) != known)
            {
                _memory[id] = known;
                changes.Add(new ViewChange("memory", id.Value, _codec.Write(known)));
                changed.Add(id);
            }
        }

        return changed;
    }

    /// <summary>Adds the piece when it differs from what was last sent of it.</summary>
    private void Put<T>(List<ViewChange> changes, Piece piece, T value)
    {
        var hash = Hash(value);
        if (!_sent.TryGetValue(piece, out var sent) || sent != hash)
        {
            _sent[piece] = hash;
            changes.Add(new ViewChange(KindNames[(int)piece.Kind], piece.Id, JsonNode.Parse(_json.WrittenSpan)));
        }
    }

    /// <summary>A hash of the piece's JSON, written straight from the codec (the bytes its node would write).</summary>
    private UInt128 Hash<T>(T value)
    {
        _json.ResetWrittenCount();
        _writer.Reset(_json);
        _codec.WriteTo(_writer, value);
        _writer.Flush();

        Span<byte> digest = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(_json.WrittenSpan, digest);
        return System.Buffers.Binary.BinaryPrimitives.ReadUInt128LittleEndian(digest);
    }

    private void Remove(List<ViewChange> changes, Piece piece)
    {
        if (_sent.Remove(piece))
        {
            changes.Add(new ViewChange(KindNames[(int)piece.Kind], piece.Id, null));
        }
    }

    private readonly record struct Piece(PieceKind Kind, int Id);
}
