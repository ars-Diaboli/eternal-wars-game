using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The Thieves' Guild (ADR-079, TOWN-11, ADR-678): named, sortable player rankings with category units. From a tavern the rows grow with the
/// player's taverns; a hero's visit to a Den of Thieves opens the whole table. In a tournament it says only that the thieves have nothing to
/// tell (ADR-366). Closes with Escape or "Close".
/// </summary>
public partial class ThievesGuildPanel : PanelContainer
{
    private readonly Label _title = new();
    private readonly Label _message = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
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
        box.AddChild(_message);
        box.AddChild(_table);
        _table.FitTo(this);
        Visible = false;

        // Only the human whose hero walked in sees the den's table.
        this.SubscribeWhileInTree<ThievesDenVisited>(session.Events, e =>
        {
            var state = _session.State;
            if (state.MapHero(e.Hero) is { } hero && hero.Owner == state.CurrentPlayer.Id && state.CurrentPlayer.IsHuman)
            {
                Show(hero.Owner, null);
            }
        });
        this.SubscribeWhileInTree<TurnStarted>(session.Events, _ => Close());
    }

    /// <summary>Opens the table the player's taverns show.</summary>
    public void Open(PlayerId player) => Show(player, ThievesGuild.Taverns(_session.State, player));

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Show(PlayerId viewer, int? taverns)
    {
        var state = _session.State;
        _title.Text = taverns is { } count ? Texts.Line("guild.title.tavern", ("count", count)) : Texts.Key("guild.title.den");
        if (ThievesGuild.Closed(state) is { } closed)
        {
            ShowMessage(closed.Text);
            _table.Clear();
            _table.Visible = false;
            Visible = true;
            return;
        }

        var players = state.Players.Where(p => !p.IsDefeated).OrderBy(p => p.Id.Value).ToList();
        if (taverns == 0)
        {
            ShowMessage(Texts.Key("guild.no-tavern"));
            _table.Clear();
            _table.Visible = false;
            Visible = true;
            return;
        }

        var columns = new List<ReportTableColumn>
        {
            new(Texts.Key("report.column.category"), 190),
            new(Texts.Key("report.column.unit"), 160),
        };
        columns.AddRange(players.Select(player => new ReportTableColumn(
            player.Id == viewer ? Texts.Line("guild.player.you", ("player", player.Name)) : player.Name, 170, ReportTableSortKind.Number)));

        var rows = new List<ReportTableRow>();
        foreach (var (row, entries) in ThievesGuild.Table(state, taverns))
        {
            var cells = new List<ReportTableCell>
            {
                new(Title(row), TextSort: Title(row)),
                new(Texts.Key(Unit(row))),
            };
            foreach (var player in players)
            {
                var entry = entries.First(e => e.Player == player.Id);
                var place = Texts.Line("guild.rank", ("rank", entry.Place));
                cells.Add(new ReportTableCell(entry.Detail is { } detail ? $"{place}: {detail}" : place, Number: entry.Place));
            }

            rows.Add(new ReportTableRow(cells));
        }

        ShowMessage("");
        _table.Display(columns, rows);
        _table.Visible = true;
        Visible = true;
    }

    private void ShowMessage(string text)
    {
        _message.Text = text;
        _message.Visible = text.Length > 0;
    }

    private void Close()
    {
        _table.Clear();
        Visible = false;
    }

    private static string Title(ThievesGuildRow row) => Texts.Key(row switch
    {
        ThievesGuildRow.Towns => "guild.category.towns",
        ThievesGuildRow.Heroes => "guild.category.heroes",
        ThievesGuildRow.Gold => "guild.category.gold",
        ThievesGuildRow.LumberAndOre => "guild.category.lumber-ore",
        ThievesGuildRow.RareResources => "guild.category.rare-resources",
        ThievesGuildRow.Artifacts => "guild.category.artifacts",
        ThievesGuildRow.Income => "guild.category.income",
        ThievesGuildRow.ArmyStrength => "guild.category.army-strength",
        ThievesGuildRow.BestHero => "guild.category.best-hero",
        _ => "guild.category.best-creature",
    });

    private static string Unit(ThievesGuildRow row) => row switch
    {
        ThievesGuildRow.Towns => "guild.unit.towns",
        ThievesGuildRow.Heroes => "guild.unit.heroes",
        ThievesGuildRow.Gold => "guild.unit.gold",
        ThievesGuildRow.LumberAndOre => "guild.unit.lumber-ore",
        ThievesGuildRow.RareResources => "guild.unit.rare-resources",
        ThievesGuildRow.Artifacts => "guild.unit.artifacts",
        ThievesGuildRow.Income => "guild.unit.gold-per-day",
        ThievesGuildRow.ArmyStrength => "guild.unit.fight-value",
        ThievesGuildRow.BestHero => "guild.unit.hero-level",
        _ => "guild.unit.creature-value",
    };
}
