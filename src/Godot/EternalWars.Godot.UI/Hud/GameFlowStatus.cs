using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The status line's news of the game's flow: the deciding battle's day (ADR-097, ADR-366), defeats, a lost last town's grace period, and a
/// human's lost town or hero (ADR-317).
/// </summary>
internal static class GameFlowStatus
{
    /// <summary>
    /// Tells <paramref name="tell"/> of <paramref name="session"/>'s flow while <paramref name="owner"/> is in the tree, with the players a line is
    /// for: null for all of them. A lost town or hero is news to its owner and to whoever took it, not to the others at the screen (hot-seat).
    /// </summary>
    public static void Report(Node owner, GameSession session, Action<string, IReadOnlyList<PlayerId>?> tell)
    {
        void Say(string text) => tell(text, null);

        // The deciding battle's day (an arena's day 2, a tournament's day after the last; ADR-097, ADR-366): the battle opens by itself; the
        // status line says who meets whom.
        owner.SubscribeWhileInTree<ChampionsChosen>(session.Events, _ =>
            Say($"Day {session.State.Date.AbsoluteDay}: the {DecidingBattles.Name(session.State.Rules)}. {session.State.DecidingBattle?.Summary}"));

        owner.SubscribeWhileInTree<PlayerDefeated>(session.Events, e =>
            Say($"{session.State.GetPlayer(e.Player).Name} is defeated: {e.Reason}"));
        owner.SubscribeWhileInTree<GracePeriodStarted>(session.Events, e =>
            Say($"{session.State.GetPlayer(e.Player).Name} lost its last town and is defeated on {e.DefeatDay} unless it owns one again."));
        owner.SubscribeWhileInTree<GracePeriodEnded>(session.Events, e =>
            Say($"{session.State.GetPlayer(e.Player).Name} owns a town again."));

        // A human's lost town or hero is a status line, not a card (ADR-317).
        owner.SubscribeWhileInTree<ObjectOwnerChanged>(session.Events, e =>
        {
            if (e.Previous is { } previous && session.State.GetPlayer(previous).IsHuman && session.State.FindObject(e.Object) is Town town)
            {
                tell(
                    $"{session.State.GetPlayer(previous).Name} lost {town.Name}"
                        + (e.Current is { } taker ? $" to {session.State.GetPlayer(taker).Name}." : "."),
                    e.Current is { } winner ? [previous, winner] : [previous]);
            }
        });
        owner.SubscribeWhileInTree<HeroDefeated>(session.Events, e =>
        {
            if (session.State.GetPlayer(e.Owner).IsHuman)
            {
                var name = session.State.MapHero(e.Hero)?.Name ?? "A hero";
                tell($"{session.State.GetPlayer(e.Owner).Name}: {name} {(e.Retreated ? "retreated" : "was defeated")}.", [e.Owner, session.State.CurrentPlayer.Id]);
            }
        });
    }
}
