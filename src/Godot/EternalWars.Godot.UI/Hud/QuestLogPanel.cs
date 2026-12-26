using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>One player's journal. Keep the selection across changes to the log and resolve the entrance from memory (ADR-687).</summary>
public partial class QuestLogPanel : PanelContainer
{
    private readonly Label _title = new() { ThemeTypeVariation = UiTheme.TitleLabel };
    private readonly VBoxContainer _list = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly VBoxContainer _details = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly ScrollContainer _page = Scroll(476);
    private readonly Button _show = new Button().WithIcon(UiIcon.Map, keepText: true);
    private readonly Label _location = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Dictionary<Button, QuestObjective> _rows = [];
    private GameSession _session = null!;
    private PlayerId _player;
    private QuestObjective? _selected;

    public event Action<MapPosition>? ShowRequested;

    public void Bind(GameSession session)
    {
        _session = session;
        this.CenterAsScreen();
        var box = new VBoxContainer();
        AddChild(box);
        var header = new HBoxContainer();
        box.AddChild(header);
        header.AddChild(_title);
        header.AddCloseButton(Hide);
        var body = new HBoxContainer();
        box.AddChild(body);
        var index = Scroll(310);
        body.AddChild(index);
        index.AddChild(_list);

        var sheet = new PanelContainer { ThemeTypeVariation = UiTheme.CardPanel };
        body.AddChild(sheet);
        var column = new VBoxContainer();
        sheet.AddChild(column);
        column.AddChild(_page);
        _page.AddChild(_details);
        column.AddChild(new HSeparator());
        var footer = new HBoxContainer();
        column.AddChild(footer);
        footer.AddChild(_location);
        footer.AddChild(_show);
        _show.Pressed += Jump;
        Hide();

        this.SubscribeWhileInTree<TurnStarted>(session.Events, _ => Hide());
        this.SubscribeWhileInTree<QuestLogChanged>(session.Events, e => RefreshFor(e.Player));
        this.SubscribeWhileInTree<KnownObjectsChanged>(session.Events, e =>
        {
            if (Visible && _rows.Values.Any(q => e.Objects.Contains(q.Site)))
            {
                RefreshFor(e.Player);
            }
        });
        this.SubscribeWhileInTree<TilesRevealed>(session.Events, e => RefreshFor(e.Player));
    }

    private static ScrollContainer Scroll(int width) => new()
    {
        CustomMinimumSize = UiSizes.Size(width, 382), FollowFocus = true,
        HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
    };

    private void RefreshFor(PlayerId viewer)
    {
        if (Visible && viewer == _player)
        {
            Fill();
        }
    }

    public void Open(PlayerId player)
    {
        _player = player;
        _selected = null;
        Show();
        Fill();
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Hide();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Fill()
    {
        _rows.Clear();
        _list.ClearChildren(detach: true);
        var state = _session.State;
        var log = QuestObjective.For(state, _player);
        var choices = new ButtonGroup();
        var playerColour = Palette.ForPlayer(state, _player);
        _title.Text = Texts.Line("quests.title", ("player", state.GetPlayer(_player).Name));
        foreach (var status in Enum.GetValues<QuestStatus>())
        {
            var group = log.Where(q => q.Status == status).ToList();
            _list.AddHeading(Texts.Line("quests.group", ("status", Status(status)), ("count", group.Count)));
            foreach (var quest in group)
            {
                var row = new Button
                {
                    Text = $"{Texts.Shown(quest.Name)}  ·  {Stage(quest)}\n{Preview(Texts.Shown(quest.Proposal))}", Alignment = HorizontalAlignment.Left,
                    ToggleMode = true, ButtonGroup = choices, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                    CustomMinimumSize = UiSizes.Height(44),
                };
                row.AddThemeColorOverride(UiTheme.SelectionColor, playerColour);
                _rows.Add(row, quest);
                _list.AddChild(row);
                row.Pressed += () => Select(quest);
                row.FocusEntered += () => Select(quest);
            }
        }

        var selection = _rows.FirstOrDefault(r => r.Value.Site == _selected?.Site && r.Value.Stage == _selected.Stage);
        if (selection.Key is null)
        {
            selection = _rows.FirstOrDefault();
        }

        Select(selection.Value);
        selection.Key?.GrabFocus();
    }

    private void Select(QuestObjective? quest)
    {
        _selected = quest;
        foreach (var (row, item) in _rows)
        {
            row.SetPressedNoSignal(item == quest);
        }

        _details.ClearChildren(detach: true);
        _page.ScrollVertical = 0;
        _show.Visible = quest is not null;
        _location.Text = "";
        if (quest is null)
        {
            Line(Texts.Key("quests.empty"));
            return;
        }

        _details.AddChild(new Label { Text = quest.Name, ThemeTypeVariation = UiTheme.TitleLabel, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        Line($"{Status(quest.Status)}  ·  {Stage(quest)}", UiTheme.TextHeroName);
        Line(Texts.Shown(quest.Proposal));
        if (quest.Status == QuestStatus.Failed)
        {
            Line(Texts.Key("quests.failure"), UiTheme.TextRefusal);
        }

        _details.AddHeading(Texts.Key("quests.requirement"));
        Line(quest.Requirement);
        if (quest.Cost.Length > 0)
        {
            _details.AddHeading(Texts.Key("quests.cost"));
            Line(quest.Cost, UiTheme.TextUnaffordable);
        }

        _details.AddHeading(Texts.Key("quests.reward"));
        Line(quest.Reward.Length > 0 ? quest.Reward : Texts.Key("quests.none"), UiTheme.TextComplete);
        var position = quest.Destination(_session.State, _player);
        _show.Disabled = position is null;
        _show.Text = Texts.Key("adventure.show");
        _location.Text = position is { } p ? Texts.Line("adventure.location", ("x", p.X), ("y", p.Y),
            ("level", Texts.Line(p.Level == 0 ? "adventure.surface" : "adventure.underground"))) : Texts.Key("adventure.unavailable");
    }

    private void Jump()
    {
        if (_session.State.CurrentPlayer.Id == _player && _selected?.Destination(_session.State, _player) is { } position)
        {
            Hide();
            ShowRequested?.Invoke(position);
        }
    }

    private static string Preview(string proposal)
    {
        var line = proposal.ReplaceLineEndings(" ");
        return line.Length <= 34 ? line : line[..(char.IsHighSurrogate(line[33]) ? 33 : 34)] + "…";
    }

    private static string Stage(QuestObjective quest) =>
        Texts.Line("quests.stage", ("current", quest.Stage + 1), ("total", quest.Stages));

    private static string Status(QuestStatus status) => Texts.Line(status switch
    {
        QuestStatus.Active => "quests.active",
        QuestStatus.Completed => "quests.completed",
        _ => "quests.failed",
    });

    private void Line(string text, Color? color = null) =>
        _details.AddChild(new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = color ?? Colors.White });
}
