using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// What the information spells show (Distant Vision, Detect Magic, Grave Whisper, Ledger of Ages, Eavesdrop): a read-only sortable report for
/// the human player whose hero cast the spell. It uses only event-supplied facts and marks the spell and game day that produced the snapshot
/// (ADR-678); Veil's amounts remain ranges. Escape or "Close" shut it.
/// </summary>
public partial class AdventureIntelPanel : PanelContainer
{
    private readonly Label _title = new();
    private readonly Label _date = new() { Modulate = UiTheme.DimmedText };
    private readonly Button _columns = new Button { Text = Texts.Key("report.columns"), ToggleMode = true }.WithIcon(UiIcon.Grid);
    private readonly SortableReportTable _table = new();
    private GameSession _session = null!;

    public event Action<MapPosition>? ShowRequested;

    private Action? JumpTo(MapPosition? destination)
    {
        var state = _session.State;
        var viewer = state.CurrentPlayer.Id;
        if (destination is not { } position || !AdventureReport.CanShow(state, viewer, position))
        {
            return null;
        }

        return () =>
        {
            if (Visible && viewer == state.CurrentPlayer.Id && AdventureReport.CanShow(state, viewer, position))
            {
                Close();
                ShowRequested?.Invoke(position);
            }
        };
    }

    public void Bind(GameSession session)
    {
        _session = session;
        this.CenterAsScreen();
        var box = new VBoxContainer();
        AddChild(box);
        var header = new HBoxContainer();
        box.AddChild(header);
        _title.AddThemeColorOverride("font_color", UiTheme.Accent);
        header.AddChild(_title);
        var close = header.AddCloseButton(Close);
        header.AddChild(_date);
        header.AddChild(_columns);
        header.MoveChild(close, -1);
        _columns.Toggled += detailed =>
        {
            _date.Visible = !detailed;
            _table.ShowColumns(detailed ? null : FactColumns);
        };
        box.AddChild(_table);
        _table.FitTo(this);
        Visible = false;

        this.SubscribeWhileInTree<ArmiesSighted>(session.Events, e =>
        {
            if (ForViewer(e.Owner))
            {
                ShowArmies(e);
            }
        });
        this.SubscribeWhileInTree<MagicDetected>(session.Events, e =>
        {
            if (ForViewer(e.Owner))
            {
                ShowDetected(e);
            }
        });
        this.SubscribeWhileInTree<GravesMarked>(session.Events, e =>
        {
            if (ForViewer(e.Owner))
            {
                ShowGraves(e);
            }
        });
        this.SubscribeWhileInTree<LedgerRead>(session.Events, e =>
        {
            if (ForViewer(e.Owner))
            {
                ShowLedger(e.Report);
            }
        });
        this.SubscribeWhileInTree<TownOverheard>(session.Events, e =>
        {
            if (ForViewer(e.Owner))
            {
                ShowTown(e.Town);
            }
        });
        this.SubscribeWhileInTree<TurnStarted>(session.Events, _ => Close());
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Ledger of Ages: next week's event and the enemy heroes' armies.</summary>
    public void ShowLedger(LedgerReport report)
    {
        ShowLedgerReport(report);
    }

    /// <summary>Eavesdrop: an enemy town's screen, read-only; or, with <paramref name="title"/>, a town as Scouting shows it (ADR-125).</summary>
    public void ShowTown(TownIntel town, string? title = null)
    {
        ShowTownReport(town, title);
    }

    private void Close()
    {
        _table.Clear();
        Visible = false;
    }

    private bool ForViewer(PlayerId owner) => owner == _session.State.CurrentPlayer.Id && _session.State.CurrentPlayer.IsHuman;
}
