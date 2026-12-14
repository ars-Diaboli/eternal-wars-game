using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Game;

namespace EternalWars.Godot.UI.Hud.Decisions;

/// <summary>
/// A battle under way: the battlefield width for the side whose Tactics chooses it, a battle of other computers' players waited for (ADR-195),
/// else its round; and quick combat for a player at this screen. <paramref name="playsHere"/> says whose questions are asked at this screen.
/// </summary>
internal sealed class BattleBuilder(GameSession session, Func<PlayerId, bool> playsHere) : DecisionBuilder<BattleDecision>
{
    private readonly GameSession _session = session;
    private readonly Func<PlayerId, bool> _playsHere = playsHere;

    protected override void Build(DecisionCard card, BattleDecision decision)
    {
        if (_session.State.Battle is not { } battle)
        {
            return;
        }

        var seats = _session.Battles.Seats(_playsHere);
        if (seats.WidthChooser is { } chooser)
        {
            card.Prompt = DecisionText.BattleWidth;
            foreach (var width in battle.WidthOptions)
            {
                card.Button(width.ToString(System.Globalization.CultureInfo.InvariantCulture), new ChooseBattleWidthCommand(chooser, width));
            }
        }
        else if (seats.People is { Count: > 0 } people && !people.Any(seats.Here))
        {
            // A LAN battle of other computers (ADR-195): its players fight it; this screen only waits. In a tournament it says nothing: the players
            // learn nothing of each other before their battle (ADR-366).
            if (_session.State.Rules.Tournament)
            {
                card.Hide();
                return;
            }

            card.Prompt = DecisionText.BattleElsewhere(_session.State, people);
        }
        else
        {
            card.Prompt = DecisionText.BattleRound(battle);
        }

        if (seats.QuickCombatPlayer is { } player)
        {
            card.Button(DecisionText.QuickCombat, new AutoResolveBattleCommand(player));
        }
    }
}
