using EternalWars.Godot.Shared.Controls;
using System.Globalization;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The kingdom overview (ADR-077, ADR-084, ADR-678): named and sortable income rows with explicit resource columns, units and pinned totals.
/// A right click on a source or total opens its information window (ADR-154). Opened from the HUD (or K), closed with Escape or "Close".
/// </summary>
public partial class KingdomOverviewPanel : PanelContainer
{
    private readonly Label _title = new();
    private readonly SortableReportTable _table = new();
    private GameSession _session = null!;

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
        header.AddCloseButton(Close);
        box.AddChild(_table);
        _table.FitTo(this);
        Visible = false;

        this.SubscribeWhileInTree<TurnStarted>(session.Events, _ => Close());
    }

    public void Open(PlayerId player)
    {
        var overview = KingdomOverviews.For(_session.State, player);
        _title.Text = Texts.Line("kingdom.title", ("player", _session.State.GetPlayer(player).Name), ("date", _session.State.Date));
        var columns = new List<ReportTableColumn>
        {
            new(Texts.Key("report.column.source"), 180),
            new(Texts.Key("report.column.detail"), 230),
            new(Texts.Key("report.column.unit"), 110),
        };
        columns.AddRange(Enum.GetValues<ResourceType>().Select(resource =>
            new ReportTableColumn(Texts.Key($"report.resource.{resource.ToString().ToLowerInvariant()}"), 88, ReportTableSortKind.Number, HorizontalAlignment.Right)));
        var rows = new List<ReportTableRow>();

        foreach (var row in overview.Rows)
        {
            var stored = row.Kind == IncomeSourceKind.Provider;
            var amounts = stored ? row.Stored : row.Daily;
            var info = (bool detailed) => InfoSheets.Income(_session.State, player, row, detailed);
            rows.Add(new ReportTableRow(
            [
                new ReportTableCell(row.Name, TextSort: row.Name, Info: info),
                new ReportTableCell(row.Detail, TextSort: row.Detail, Info: info),
                new ReportTableCell(Texts.Key(stored ? "report.unit.stored" : "report.unit.per-day")),
                .. Amounts(amounts),
            ]));
        }

        rows.Add(TotalRow("kingdom.total.daily", "report.unit.per-day", overview.DailyTotal, overview));
        rows.Add(TotalRow("kingdom.total.stored", "report.unit.stored", overview.StoredTotal, overview));
        _table.Display(columns, rows.Take(rows.Count - 2).ToList(), rows.TakeLast(2).ToList());

        Visible = true;
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Close()
    {
        _table.Clear();
        Visible = false;
    }

    private static IEnumerable<ReportTableCell> Amounts(ResourceSet amounts) =>
        Enum.GetValues<ResourceType>().Select(resource =>
            new ReportTableCell(amounts[resource].ToString("N0", CultureInfo.InvariantCulture), Number: amounts[resource]));

    private static ReportTableRow TotalRow(string nameKey, string unitKey, ResourceSet amounts, KingdomOverview overview)
    {
        var info = (bool _) => InfoSheets.KingdomTotal(overview);
        return new ReportTableRow(
        [
            new ReportTableCell(Texts.Key(nameKey), Info: info),
            new ReportTableCell(""),
            new ReportTableCell(Texts.Key(unitKey)),
            .. Amounts(amounts),
        ], Pinned: true);
    }
}
