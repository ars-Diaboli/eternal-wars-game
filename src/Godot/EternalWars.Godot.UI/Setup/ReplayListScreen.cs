using EternalWars.Godot.UI.Hud;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// "Watch a replay" in the main menu (ADR-101, ADR-164, ADR-679): two tabs, Replays (<c>user://replays</c>) and Saves (the save folder, autosaves too),
/// newest first. Details shows the selected record's full header. Watch (or a double click) asks the app to
/// open a compatible file in the replay viewer. Back (or Escape, which the app maps) returns.
/// </summary>
public partial class ReplayListScreen : PanelContainer
{
    private readonly TabContainer _tabs = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
    private readonly RecordPreview _preview = new();
    private readonly Label _message = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Button _watch = new() { Text = Texts.Key("replay.list.watch"), Disabled = true };
    private readonly Button _delete = new Button { Text = Texts.Key("replay.list.delete"), Disabled = true }.WithIcon(UiIcon.Trash, keepText: true);
    private readonly Button _back = new Button { Text = Texts.Key("replay.list.back") }.WithIcon(UiIcon.ArrowLeft, keepText: true);
    private readonly List<Page> _pages = [];

    private sealed record Page(RecordList List, List<SaveItem> Items, string Empty);

    /// <summary>The player asked to watch this file.</summary>
    public event Action<string>? WatchRequested;

    /// <summary>The player confirmed deleting this saved replay or game.</summary>
    public event Action<SaveItem>? DeleteRequested;

    public event Action? BackRequested;

    public ReplayListScreen()
    {
        this.UseMenuPanel();
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(rows);
        rows.AddChild(new Label { Text = Texts.Key("replay.list.title"), ThemeTypeVariation = UiTheme.TitleLabel, HorizontalAlignment = HorizontalAlignment.Center });
        // The list takes any space the preview leaves free without moving the actions.
        var browser = new VBoxContainer { CustomMinimumSize = UiSizes.Size(816, 388) };
        rows.AddChild(browser);
        browser.AddChild(_tabs);
        browser.AddChild(_preview);
        rows.AddChild(_message);
        rows.AddChild(Hud.Screens.ButtonRow(_preview.Details, _watch, _delete, _back));
        _back.Pressed += () => BackRequested?.Invoke();
        _watch.Pressed += RequestWatch;
        _delete.Pressed += RequestDelete;
        _tabs.TabChanged += _ => UpdateSelection();
        _back.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Fills the two tabs; an empty one says so.</summary>
    public void Bind(IReadOnlyList<SaveItem> replays, IReadOnlyList<SaveItem> saves)
    {
        AddPage("replay.list.tab.replays", replays, "replay.list.empty.replays");
        AddPage("replay.list.tab.saves", saves, "replay.list.empty.saves");
        UpdateSelection();
    }

    public void SetMessage(string text) => _message.Text = text;

    /// <summary>Removes a successfully deleted row and keeps the remaining selection on that tab.</summary>
    public void RemoveDeleted(string path)
    {
        foreach (var page in _pages)
        {
            var selected = page.List.Selected;
            var index = page.Items.FindIndex(item => item.Path == path);
            if (index < 0)
            {
                continue;
            }

            page.Items.RemoveAt(index);
            var restore = selected?.Path == path && page.Items.Count > 0 ? page.Items[Math.Min(index, page.Items.Count - 1)] : selected;
            page.List.Bind(page.Items, page.Empty, restore?.Path);
        }

        UpdateSelection();
    }

    private void AddPage(string titleKey, IReadOnlyList<SaveItem> items, string emptyKey)
    {
        var title = Texts.Key(titleKey);
        var page = new Page(new RecordList(), [.. items], Texts.Key(emptyKey));
        page.List.Bind(page.Items, page.Empty);
        page.List.ItemSelected += UpdateSelection;
        page.List.ItemActivated += RequestWatch;
        _pages.Add(page);
        _tabs.AddChild(page.List);
        _tabs.SetTabTitle(_tabs.GetTabCount() - 1, title);
    }

    private SaveItem? Selected => (_tabs.GetCurrentTabControl() as RecordList)?.Selected;

    private void UpdateSelection()
    {
        var selected = Selected;
        _message.Text = string.Empty;
        _watch.Disabled = selected is null || !selected.Loadable;
        _delete.Disabled = selected is null || !selected.Deletable;
        _preview.ShowSelection(_tabs.GetCurrentTabControl() as RecordList);
    }

    private void RequestWatch()
    {
        if (Selected is { Loadable: true } item)
        {
            SetMessage(Texts.Key("replay.list.checking"));
            WatchRequested?.Invoke(item.Path);
        }
    }

    private void RequestDelete()
    {
        if (Selected is not { Deletable: true } item)
        {
            return;
        }

        ConfirmDialog.Open(_delete, Texts.Key("replay.list.delete"),
            ConfirmDialog.Lines(Texts.Line("save.delete", ("name", item.Title)), item.Preview),
            Texts.Key("replay.list.delete-confirm"), () => DeleteRequested?.Invoke(item), cancelFirst: true);
    }
}
