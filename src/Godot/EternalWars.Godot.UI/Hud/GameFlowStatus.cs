using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Presentation;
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
            Say(Texts.Line("hud.game-flow-status.deciding-battle", ("day", session.State.Date.AbsoluteDay),
                ("battle", DecidingBattles.Name(session.State.Rules)), ("summary", session.State.DecidingBattle?.Summary))));

        owner.SubscribeWhileInTree<PlayerDefeated>(session.Events, e =>
            Say(Texts.Line("hud.notice.defeated", ("player", session.State.GetPlayer(e.Player).Name), ("reason", e.Reason))));
        owner.SubscribeWhileInTree<GracePeriodStarted>(session.Events, e =>
            Say(Texts.Line("hud.game-flow-status.last-town-lost", ("player", session.State.GetPlayer(e.Player).Name), ("day", e.DefeatDay))));
        owner.SubscribeWhileInTree<GracePeriodEnded>(session.Events, e =>
            Say(Texts.Line("hud.game-flow-status.owns-town-again", ("player", session.State.GetPlayer(e.Player).Name))));

        // A human's lost town or hero is a status line, not a card (ADR-317). A garrison hero falls just before its town: one line tells both.
        var fallen = new FallenGarrisonHero();
        owner.SubscribeWhileInTree<TurnStarted>(session.Events, _ => fallen.Forget());
        owner.SubscribeWhileInTree<ObjectOwnerChanged>(session.Events, e =>
        {
            var hero = fallen.FellWith(e);
            if (e.Previous is { } previous && session.State.GetPlayer(previous).IsHuman && session.State.FindObject(e.Object) is Town town)
            {
                tell(
                    Texts.Line(e.Current is null ? Texts.Key("hud.game-flow-status.town-lost")
                        : hero is null ? Texts.Key("hud.game-flow-status.town-taken")
                        : Texts.Key("hud.game-flow-status.town-taken-hero-defeated"),
                        ("player", session.State.GetPlayer(previous).Name), ("town", town.Name), ("hero", hero ?? ""),
                        ("taker", e.Current is { } taker ? session.State.GetPlayer(taker).Name : "")),
                    e.Current is { } winner ? [previous, winner] : [previous]);
            }
        });
        owner.SubscribeWhileInTree<HeroDefeated>(session.Events, e =>
        {
            fallen.Note(e);
            if (session.State.GetPlayer(e.Owner).IsHuman)
            {
                tell(
                    Texts.Line(e.Retreated ? Texts.Key("hud.game-flow-status.hero-retreated") : Texts.Key("hud.game-flow-status.hero-defeated"),
                        ("player", session.State.GetPlayer(e.Owner).Name), ("hero", e.Name)),
                    [e.Owner, session.State.CurrentPlayer.Id]);
            }
        });
    }
}
