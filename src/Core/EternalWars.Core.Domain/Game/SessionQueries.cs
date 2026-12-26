using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Game;

/// <summary>Read-only operations for clients of a session. Commands and simulation settings stay outside this facade.</summary>
public sealed class SessionQueries
{
    private readonly GameSession _session;

    internal SessionQueries(GameSession session) => _session = session;

    public Economy.ResourceSet DailyIncome(PlayerId player) => _session.Economy.DailyIncome(player);

    /// <summary>Length of the first airborne leg for playback once a player commits to travel. Never use for route previews.</summary>
    public int FlightLength(Pathfinding.HeroPath path) => _session.Movement.FlightLength(path);

    public Pathfinding.HeroPath? FindPath(HeroId hero, MapPosition target) => _session.Movement.FindPath(hero, target);
    public int? HoverTurns(HeroId hero, MapPosition target) => _session.Movement.HoverTurns(hero, target);
    public long ArmyPower(Heroes.Hero hero) => _session.Guards.ArmyPower(hero);
    public PlayerId? Commander(BattleSide side) => _session.Battles.Commander(side);
    public BattleSeats Seats(Func<PlayerId, bool>? playsHere = null, bool watching = false) => _session.Battles.Seats(playsHere, watching);
    public PlayerId? AutoCombatPlayer() => _session.Battles.AutoCombatPlayer();
    public AutoCombatPreview Preview() => _session.Battles.Preview();
    public Task<AutoCombatPreview?> PreviewAsync() => _session.Battles.PreviewAsync();
    public bool EventRunning => _session.MapEvents.IsBusy;
    public MapEvents.MapEventQuestion? PendingQuestion => _session.MapEvents.PendingQuestion;
}
