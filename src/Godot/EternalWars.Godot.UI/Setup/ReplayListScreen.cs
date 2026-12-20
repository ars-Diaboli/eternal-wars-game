using EternalWars.Godot.UI.Hud;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// "Watch a replay" in the main menu (ADR-101, ADR-164, ADR-679): two tabs, Replays (<c>user://replays</c>) and Saves (the save folder, autosaves too),
/// newest first. The selected record's map, player, day, time and header compatibility are previewed; Watch (or a double click) asks the app to
/// open a compatible file in the replay viewer. Back (or Escape, which the app maps) returns.
/// </summary>
public partial class ReplayListScreen : PanelContainer
{
    // Reserve both preview lines so selecting a row keeps the list and actions in place.
    private readonly TabContainer _tabs = new() { CustomMinimumSize = UiSizes.Size(816, 332) };
    private readonly Label _preview = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Height(48) };
    private readonly Label _message = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Button _watch = new() { Text = Texts.Key("replay.list.watch"), Disabled = true };
    private readonly Button _delete = new() { Text = Texts.Key("replay.list.delete"), Disabled = true };
    private readonly Button _back = new Button { Text = Texts.Key("replay.list.back") }.WithIcon(UiIcon.ArrowLeft, keepText: true);
    private readonly List<Page> _pages = [];

    private sealed record Page(ItemList List, List<SaveItem> Items, string Empty);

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
        rows.AddChild(new Label { Text = Texts.Key("replay.list.title"), HorizontalAlignment = HorizontalAlignment.Center });
        rows.AddChild(_tabs);
        rows.AddChild(_preview);
        rows.AddChild(_message);
        rows.AddChild(Hud.Screens.ButtonRow(_watch, _delete, _back));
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
            var selectedIndex = page.List.GetSelectedItems().FirstOrDefault(-1);
            var selectedPath = selectedIndex >= 0 && selectedIndex < page.Items.Count ? page.Items[selectedIndex].Path : null;
            if (page.Items.RemoveAll(item => item.Path == path) == 0)
            {
                continue;
            }

            Fill(page);
            var restore = selectedPath == path
                ? Math.Min(selectedIndex, page.Items.Count - 1)
                : page.Items.Select((item, index) => (item, index)).Where(value => value.item.Path == selectedPath).Select(value => value.index).FirstOrDefault(-1);
            if (restore >= 0)
            {
                page.List.Select(restore);
            }
        }

        UpdateSelection();
    }

    private void AddPage(string titleKey, IReadOnlyList<SaveItem> items, string emptyKey)
    {
        var title = Texts.Key(titleKey);
        var page = new Page(new ItemList { Name = title, SizeFlagsVertical = SizeFlags.ExpandFill }, [.. items], Texts.Key(emptyKey));
        Fill(page);
        page.List.ItemSelected += _ => UpdateSelection();
        page.List.ItemActivated += _ => RequestWatch();
        _tabs.AddChild(page.List);
        _tabs.SetTabTitle(_tabs.GetTabCount() - 1, title);
        _pages.Add(page);
    }

    private static void Fill(Page page)
    {
        page.List.Clear();
        foreach (var item in page.Items)
        {
            page.List.AddItem(item.Label);
        }

        if (page.Items.Count == 0)
        {
            page.List.AddItem(page.Empty);
            page.List.SetItemDisabled(0, true);
        }
    }

    private (Page Page, SaveItem? Item)? CurrentSelection()
    {
        if (_tabs.CurrentTab < 0 || _tabs.CurrentTab >= _pages.Count)
        {
            return null;
        }

        var page = _pages[_tabs.CurrentTab];
        var selected = page.List.GetSelectedItems();
        return (page, selected.Length > 0 && selected[0] < page.Items.Count ? page.Items[selected[0]] : null);
    }

    private void UpdateSelection()
    {
        var selected = CurrentSelection()?.Item;
        _watch.Disabled = selected is null || !selected.Loadable;
        _delete.Disabled = selected is null || !selected.Deletable;
        _preview.Text = selected?.Preview ?? Texts.Key("save.preview.select");
    }

    private void RequestWatch()
    {
        if (CurrentSelection()?.Item is { Loadable: true } item)
        {
            SetMessage(Texts.Key("replay.list.checking"));
            WatchRequested?.Invoke(item.Path);
        }
    }

    private void RequestDelete()
    {
        if (CurrentSelection()?.Item is not { Deletable: true } item)
        {
            return;
        }

        ConfirmDialog.Open(_delete, Texts.Key("replay.list.delete"),
            ConfirmDialog.Lines(Texts.Line("save.delete", ("name", item.Name ?? item.Label)), item.Preview),
            Texts.Key("replay.list.delete-confirm"), () => DeleteRequested?.Invoke(item), cancelFirst: true);
    }
}
