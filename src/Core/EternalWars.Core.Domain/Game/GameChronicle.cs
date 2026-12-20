using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// One player's standing at the start of a week (ADR-490): the strength of its armies (the creatures' fight value, heroes' and towns'
/// garrisons), its gold, and the territory it holds (the towns, mines, dwellings and other flagged objects it owns).
/// </summary>
/// <param name="Day">The game day it was taken on (1 at the start; the first day of each week; the last day when the game ended).</param>
/// <param name="Army">The fight value of every creature it has, with its heroes and in its towns' garrisons.</param>
/// <param name="Gold">Its gold.</param>
/// <param name="Territory">The flagged objects it owns (towns, mines, dwellings, garrisons, providers).</param>
/// <param name="Towns">The towns it owns.</param>
/// <param name="Heroes">Its heroes on the map.</param>
public sealed record WeekRecord(int Day, long Army, int Gold, int Territory, int Towns, int Heroes);

/// <summary>What one player did over a game (ADR-490, ADR-491): its weekly standing and its tallies.</summary>
public sealed class PlayerChronicle
{
    private readonly List<WeekRecord> _weeks = [];

    /// <summary>Its standing at the start, at each new week and at the end, in order.</summary>
    public IReadOnlyList<WeekRecord> Weeks => _weeks;

    /// <summary>Adventure turns begun, including the final turn if the game ended during it (ADR-681).</summary>
    public int Turns { get; private set; }

    private int _lastTurnDay;

    internal void BeginTurn(GameDate date)
    {
        // A simultaneous day can reopen the same turn in player order (ADR-366).
        if (date.AbsoluteDay != _lastTurnDay)
        {
            _lastTurnDay = date.AbsoluteDay;
            Turns++;
        }
    }

    public int BattlesWon { get; internal set; }

    public int BattlesLost { get; internal set; }

    /// <summary>Creatures of others its side killed in battle.</summary>
    public long CreaturesKilled { get; internal set; }

    /// <summary>Its own creatures killed in battle.</summary>
    public long CreaturesLost { get; internal set; }

    /// <summary>The greatest fight value its armies ever had at once.</summary>
    public long StrongestArmy { get; internal set; }

    /// <summary>Its battles won without losing a creature.</summary>
    public int FlawlessVictories { get; internal set; }

    /// <summary>Enemy heroes its armies beat (killed or made flee).</summary>
    public int HeroesBeaten { get; internal set; }

    public int SpellsCast { get; internal set; }

    /// <summary>Towns it took from another owner or from no one.</summary>
    public int TownsCaptured { get; internal set; }

    /// <summary>Mines, dwellings and other objects (not towns) it flagged.</summary>
    public int ObjectsFlagged { get; internal set; }

    public int ArtifactsFound { get; internal set; }

    public int BuildingsBuilt { get; internal set; }

    public long CreaturesRecruited { get; internal set; }

    public int HighestHeroLevel { get; internal set; }

    public bool FoundGrail { get; internal set; }

    internal void Record(WeekRecord week)
    {
        if (_weeks.Count > 0 && _weeks[^1].Day == week.Day)
        {
            _weeks[^1] = week; // taken again on the same day (the game ended on a week's first day): the later one stands
        }
        else
        {
            _weeks.Add(week);
        }

        StrongestArmy = Math.Max(StrongestArmy, week.Army);
    }
}

/// <summary>
/// The game's chronicle (ADR-490): every player's weekly standing and tallies, kept from the rules' events by <see cref="ChronicleService"/>.
/// Not a rule: nothing reads it to decide anything, it is not in the digest, and a loaded game builds it again as its commands replay. The
/// result screen draws it; the achievements read it (ADR-491).
/// </summary>
public sealed class GameChronicle
{
    private readonly Dictionary<PlayerId, PlayerChronicle> _players = [];

    /// <summary>The chronicle of <paramref name="player"/> (empty until it has done something).</summary>
    public PlayerChronicle Of(PlayerId player)
    {
        if (!_players.TryGetValue(player, out var chronicle))
        {
            chronicle = new PlayerChronicle();
            _players[player] = chronicle;
        }

        return chronicle;
    }

    /// <summary>
    /// A battle of a turn slot: its sides' owners and heroes, and once it has ended, the losing side's hero until it leaves the map
    /// (<see cref="Beaten"/>).
    /// </summary>
    private sealed record SlotBattle((PlayerId? Attacker, PlayerId? Defender) Owners, (HeroId? Attacker, HeroId? Defender) Heroes, HeroId? Loser = null);

    private static readonly SlotBattle NoBattle = new(default, default);

    /// <summary>The battles last started in each turn slot of a simultaneous day (ADR-366): each open turn has a battle of its own.</summary>
    private readonly Dictionary<PlayerId, SlotBattle> _slotBattles = [];

    /// <summary>The battle last started outside a turn slot of its own.</summary>
    private SlotBattle _battle = NoBattle;

    private SlotBattle In(PlayerId? slot) => slot is { } s ? _slotBattles.GetValueOrDefault(s, NoBattle) : _battle;

    private void Set(PlayerId? slot, SlotBattle battle)
    {
        if (slot is { } s)
        {
            _slotBattles[s] = battle;
        }
        else
        {
            _battle = battle;
        }
    }

    /// <summary>
    /// The owners of the two sides of the battle last started in the turn slot of <paramref name="slot"/> (<see cref="GameState.SlotPlayer"/>;
    /// null for the game's one turn), null for a neutral side or when unknown.
    /// </summary>
    public (PlayerId? Attacker, PlayerId? Defender) BattleIn(PlayerId? slot) => In(slot).Owners;

    /// <summary>The owner of <paramref name="side"/> in the battle last started in the turn slot of <paramref name="slot"/>.</summary>
    public PlayerId? OwnerOf(BattleSide side, PlayerId? slot) => side == BattleSide.Attacker ? BattleIn(slot).Attacker : BattleIn(slot).Defender;

    /// <summary>A battle started in the turn slot of <paramref name="slot"/>: its sides' owners and heroes.</summary>
    internal void Started(PlayerId? slot, (PlayerId? Attacker, PlayerId? Defender) owners, (HeroId? Attacker, HeroId? Defender) heroes = default) =>
        Set(slot, new SlotBattle(owners, heroes));

    /// <summary>The battle of the turn slot of <paramref name="slot"/> ended with <paramref name="winner"/> winning: its losing side's hero is beaten.</summary>
    internal void Ended(PlayerId? slot, BattleSide winner)
    {
        var battle = In(slot);
        Set(slot, battle with { Loser = winner == BattleSide.Attacker ? battle.Heroes.Defender : battle.Heroes.Attacker });
    }

    /// <summary>
    /// Whether <paramref name="hero"/>, leaving the map, is the losing hero of the battle that just ended in the turn slot of <paramref name="slot"/>,
    /// and the owner of the side that beat it (null for a neutral one). A hero that leaves for any other reason (its player was defeated) was beaten
    /// by no one. Answered once: the battle forgets its loser.
    /// </summary>
    internal (bool Beaten, PlayerId? By) Beaten(PlayerId? slot, HeroId hero)
    {
        var battle = In(slot);
        if (battle.Loser != hero)
        {
            return (false, null);
        }

        Set(slot, battle with { Loser = null });
        return (true, battle.Heroes.Attacker == hero ? battle.Owners.Defender : battle.Owners.Attacker);
    }
}

/// <summary>
/// Keeps the <see cref="GameState.Chronicle"/> (ADR-490): it listens to the rules' events and only adds up; it changes nothing the rules read
/// and draws no randomness, so a game plays the same with it.
/// </summary>
public sealed class ChronicleService(GameState state)
{
    private GameChronicle Chronicle => state.Chronicle;

    public void SubscribeTo(IEventSubscriber bus)
    {
        bus.Subscribe<GameStarted>(_ => TakeStanding());
        bus.Subscribe<TurnStarted>(e => Chronicle.Of(e.Player).BeginTurn(e.Date));
        bus.Subscribe<WeekStarted>(_ => TakeStanding());
        bus.Subscribe<GameEnded>(_ => TakeStanding());
        bus.Subscribe<BattleStarted>(OnBattleStarted);
        bus.Subscribe<BattleEnded>(OnBattleEnded);
        bus.Subscribe<HeroDefeated>(OnHeroDefeated);
        bus.Subscribe<BattleSpellCast>(e => Add(Chronicle.OwnerOf(e.Side, state.SlotPlayer), c => c.SpellsCast++));
        bus.Subscribe<AdventureSpellCast>(e => Add(OwnerOf(e.Hero), c => c.SpellsCast++));
        bus.Subscribe<ObjectOwnerChanged>(OnOwnerChanged);
        bus.Subscribe<ArtifactGained>(e =>
        {
            if (e.Source is ArtifactSource.Pickup or ArtifactSource.Found or ArtifactSource.Loot)
            {
                Add(OwnerOf(e.Hero), c => c.ArtifactsFound++);
            }
        });
        bus.Subscribe<TownBuilt>(e => Add(TownOwner(e.Town), c => c.BuildingsBuilt++));
        bus.Subscribe<DwellingBuilt>(e => Add(TownOwner(e.Town), c => c.BuildingsBuilt++));
        bus.Subscribe<CreaturesRecruited>(e => Add(TownOwner(e.Town), c => c.CreaturesRecruited += e.Count));
        bus.Subscribe<CreaturesRecruitedMany>(e => Add(TownOwner(e.Town), c => c.CreaturesRecruited += e.Orders.Sum(o => (long)o.Count)));
        bus.Subscribe<HeroLeveledUp>(e => Add(OwnerOf(e.Hero), c => c.HighestHeroLevel = Math.Max(c.HighestHeroLevel, e.Level)));
        bus.Subscribe<HoleDug>(e =>
        {
            if (e.Grail is not null)
            {
                Add(OwnerOf(e.Hero), c => c.FoundGrail = true);
            }
        });
    }

    /// <summary>The standing of <paramref name="player"/> now.</summary>
    public static WeekRecord StandingOf(GameState state, PlayerId player)
    {
        var army = state.AllHeroesOf(player).Sum(h => Power(state, h.Army));
        var towns = state.ObjectsById<Town>().Where(t => t.Owner == player).ToList();
        army += towns.Sum(t => Power(state, t.Garrison));
        var territory = state.ObjectsById<MapObject>().Count(o => o is IFlaggable { Owner: { } owner } && owner == player);
        return new(state.Date.AbsoluteDay, army, state.GetPlayer(player).Resources.Gold, territory, towns.Count, state.HeroesOf(player).Count());
    }

    private static long Power(GameState state, Armies.Army army) =>
        army.Stacks.Sum(s => state.Creatures.TryGet(s.Stack.Creature, out var creature) ? (long)s.Stack.Count * creature.FightValue : 0L);

    private void TakeStanding()
    {
        foreach (var player in state.Players)
        {
            var chronicle = Chronicle.Of(player.Id);
            chronicle.Record(StandingOf(state, player.Id));
            chronicle.HighestHeroLevel = Math.Max(chronicle.HighestHeroLevel, state.AllHeroesOf(player.Id).Select(h => h.Level).DefaultIfEmpty(0).Max());
        }
    }

    private void OnBattleStarted(BattleStarted e)
    {
        var attacker = e.AttackerHero is { } a ? state.FindHero(a)?.Owner : null;
        var defender = e.DefenderHero is { } d ? state.FindHero(d)?.Owner
            : e.Guard is { } guard && state.FindObject(guard) is IFlaggable flagged ? flagged.Owner : null;
        Chronicle.Started(state.SlotPlayer, (attacker, defender), (e.AttackerHero, e.DefenderHero));
    }

    private void OnBattleEnded(BattleEnded e)
    {
        Chronicle.Ended(state.SlotPlayer, e.Winner);
        var winner = Chronicle.OwnerOf(e.Winner, state.SlotPlayer);
        var loser = Chronicle.OwnerOf(e.Winner.Opponent(), state.SlotPlayer);
        long LostBy(BattleSide side) => e.Casualties.Where(c => c.Side == side).Sum(c => (long)c.Lost);
        Add(winner, c =>
        {
            c.BattlesWon++;
            c.CreaturesKilled += LostBy(e.Winner.Opponent());
            c.CreaturesLost += LostBy(e.Winner);
            if (LostBy(e.Winner) == 0)
            {
                c.FlawlessVictories++;
            }
        });
        Add(loser, c =>
        {
            c.BattlesLost++;
            c.CreaturesKilled += LostBy(e.Winner);
            c.CreaturesLost += LostBy(e.Winner.Opponent());
        });
    }

    /// <summary>A hero beaten in battle counts for the side that beat it; one removed with its defeated player counts for no one.</summary>
    private void OnHeroDefeated(HeroDefeated e)
    {
        if (Chronicle.Beaten(state.SlotPlayer, e.Hero) is (true, var victor))
        {
            Add(victor, c => c.HeroesBeaten++);
        }
    }

    private void OnOwnerChanged(ObjectOwnerChanged e)
    {
        if (e.Current is not { } owner || e.Previous == owner)
        {
            return;
        }

        Add(owner, c =>
        {
            if (e.Kind == MapObjectKind.Town)
            {
                c.TownsCaptured++;
            }
            else
            {
                c.ObjectsFlagged++;
            }
        });
    }

    private PlayerId? OwnerOf(HeroId hero) => state.FindHero(hero)?.Owner;

    private PlayerId? TownOwner(MapObjectId town) => state.FindObject(town) is Town t ? t.Owner : null;

    private void Add(PlayerId? player, Action<PlayerChronicle> change)
    {
        if (player is { } id && state.Players.Any(p => p.Id == id))
        {
            change(Chronicle.Of(id));
        }
    }
}
