using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Game;
using EternalWars.Godot.Shared.Battle;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Battle;

/// <summary>
/// Auto combat (ADR-090, CMB-10). When a battle against a computer player or neutrals begins and the human player's setting is "ask", the
/// panel asks whether to fight by hand or see auto combat's outcome; with "always" it shows the outcome at once. The outcome is a preview
/// (<see cref="BattleService.Preview"/>) that leaves the game untouched: Accept runs quick combat, which ends the battle exactly so, and
/// returns to the map without a second result screen; Fight fights the battle by hand from where it stands. A battle loaded from a save is
/// not asked about. The panel covers the screen while it is open, the field dimmed behind its framed window (ADR-314), so nothing else takes
/// the clicks; the expected losses and the raised undead show as portraits. Over the battle scene it waits until the scene has played what
/// happened so far (a command given while it animates would be lost); over the map, until the hero has walked to the fight (ADR-754).
/// </summary>
public partial class AutoCombatPanel : DimmedCenter
{
    private readonly BattleReport _report = new();
    private GameSession _session = null!;
    private BattleState? _seen;
    private PlayerId? _waiting;
    private bool _accepted;
    private BattleView3D _view = null!;
    private Action<Action> _afterWalk = null!;

    public void Bind(GameSession session, BattleView3D view, Action<Action> afterWalk)
    {
        _session = session;
        _view = view;
        _afterWalk = afterWalk;
        Name = "AutoCombat";
        Visible = false;

        AddChild(_report);

        // A battle under way when the game is loaded is not asked about.
        _seen = session.State.Battle;
        this.SubscribeWhileInTree<CommandExecuted>(session.Events, _ => Check());
        view.Idle += () =>
        {
            if (_waiting is { } player)
            {
                _waiting = null;
                Offer(player);
            }
        };
        view.Finished += _ =>
        {
            if (_accepted)
            {
                // The outcome was seen before it was accepted: straight back to the map.
                _accepted = false;
                Callable.From(view.Close).CallDeferred();
            }
        };
    }

    /// <summary>A battle that has just begun gets the player's auto combat setting.</summary>
    private void Check()
    {
        var battle = _session.State.Battle;
        if (battle is null || ReferenceEquals(battle, _seen))
        {
            return;
        }

        _seen = battle;

        // Only for a player at this computer; a LAN client's view cannot preview a battle (the host keeps the random numbers, ADR-193).
        if (_session.FollowsHost || _session.Queries.AutoCombatPlayer() is not { } player || !_view.Seats.Here(player))
        {
            return;
        }

        if (_view.IsOpen && _view.IsBusy)
        {
            _waiting = player;
            return;
        }

        if (_view.IsOpen)
        {
            Offer(player);
        }
        else
        {
            _afterWalk(() => Offer(player));
        }
    }

    private void Offer(PlayerId player)
    {
        if (_session.Queries.AutoCombatPlayer() != player)
        {
            return; // the battle ended while the scene played it
        }

        switch (_session.State.GetPlayer(player).AutoCombat)
        {
            case AutoCombatMode.Ask:
                Ask(player);
                break;
            case AutoCombatMode.Always:
                ShowPreview(player);
                break;
        }
    }

    private void Ask(PlayerId player)
    {
        _report.Prompt(Texts.Key("battle.auto"), Names(), Texts.Key("battle.preview.ask"));
        _report.Actions.ClearChildren(detach: true);
        AddAction(Texts.Line("battle.auto"), () => ShowPreview(player), UiIcon.AutoCombat);
        AddAction(Texts.Line("battle.fight"), Hide);
        Visible = true;
    }

    private void ShowPreview(PlayerId player)
    {
        _report.Prompt(Texts.Key("battle.preview.pending"), Names(), "");
        _report.Actions.ClearChildren(detach: true);
        AddAction(Texts.Line("battle.fight"), Hide);
        Visible = true;
        _ = FinishPreview(player);
    }

    private async Task FinishPreview(PlayerId player)
    {
        var original = _seen;
        AutoCombatPreview? result;
        try
        {
            result = await _session.Queries.PreviewAsync();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            if (GodotObject.IsInstanceValid(this) && IsInsideTree() && Visible)
            {
                Hide();
            }

            return;
        }

        if (!IsInstanceValid(this) || !IsInsideTree() || !Visible || !ReferenceEquals(original, _seen))
        {
            return;
        }

        if (result is null || _session.Queries.AutoCombatPlayer() != player)
        {
            Hide();
            return;
        }

        _report.Display(_session.State, BattleSummary.Preview(result, SideName), preview: true);
        _report.Actions.ClearChildren(detach: true);
        AddAction(Texts.Line("battle.fight"), Hide);
        AddAction(Texts.Line("battle.accept"), () => Accept(player), UiIcon.Confirm);
    }

    private void Accept(PlayerId player)
    {
        Hide();
        _accepted = true;
        if (!_session.Execute(new AutoResolveBattleCommand(player)).IsAccepted)
        {
            _accepted = false;
        }
    }

    private void AddAction(string text, Action pressed, UiIcon? icon = null)
    {
        var button = new Button { Text = text, CustomMinimumSize = UiSizes.Width(UiSizes.DialogButtonWidth) };
        if (icon is { } glyph)
        {
            button.WithIcon(glyph, keepText: true);
        }

        UiFrames.Bevel(button, BevelKind.Button);
        button.Pressed += pressed;
        _report.Actions.AddChild(button);
    }

    private string Names() => Texts.Line("battle.preview.armies",
        ("attacker", SideName(BattleSide.Attacker)), ("defender", SideName(BattleSide.Defender)));

    private string SideName(BattleSide side) => BattleNarrator.NameOf(_session.State, _session.State.Battle!.Participant(side));
}
