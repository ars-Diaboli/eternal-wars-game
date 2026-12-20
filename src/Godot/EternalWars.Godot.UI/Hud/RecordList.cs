using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>A save or replay, including the complete preview for clipped cells and confirmation prompts (ADR-679).</summary>
public sealed record SaveItem(
    string Path, string Label, string? Name, bool Loadable, string Preview, bool Deletable,
    string Title, string Map, string Player, string Day, string Time, string Compatibility, bool InBattle, bool NeedsReview)
{
    public string Selection => $"{Title}   ·   {Preview}";
}

/// <summary>One compact, keyboard-selectable row per file in either browser. Invalid files still have a preview.</summary>
public partial class RecordList : Tree
{
    private IReadOnlyList<SaveItem> _items = [];

    public SaveItem? Selected => GetSelected() is { } row && row.GetIndex() < _items.Count ? _items[row.GetIndex()] : null;

    /// <summary>Repeat only values the player cannot read in the selected row.</summary>
    public IEnumerable<string> ClippedValues()
    {
        if (GetSelected() is not { } row)
        {
            yield break;
        }

        var font = GetThemeFont("font");
        var size = GetThemeFontSize("font_size");
        var padding = GetThemeConstant("h_separation");
        for (var column = 0; column < Columns; column++)
        {
            var value = row.GetText(column);
            if (font.GetStringSize(value, fontSize: size).X + padding > GetColumnWidth(column))
            {
                yield return $"{Tr(GetColumnTitle(column))}  {value}";
            }
        }
    }

    public RecordList()
    {
        HideRoot = true;
        HideFolding = true;
        SelectMode = SelectModeEnum.Row;
        ColumnTitlesVisible = true;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        string[] titles = [Texts.Key("records.name"), Texts.Key("records.map"), Texts.Key("records.player"),
            Texts.Key("records.day"), Texts.Key("records.time"), Texts.Key("records.compatibility")];
        int[] widths = [138, 122, 82, 166, 134, 120];
        Columns = titles.Length;
        for (var i = 0; i < Columns; i++)
        {
            SetColumnTitle(i, titles[i]);
            SetColumnTitleAlignment(i, HorizontalAlignment.Left);
            SetColumnClipContent(i, true);
            SetColumnExpand(i, true);
            SetColumnCustomMinimumWidth(i, widths[i]);
        }
    }

    public void Bind(IReadOnlyList<SaveItem> items, string? empty = null, string? selectPath = null)
    {
        _items = items;
        Clear();
        var root = CreateItem();
        foreach (var item in items)
        {
            var row = CreateItem(root);
            string[] cells = [item.Title, item.Map, item.Player, item.Day, item.Time, item.Compatibility];
            for (var i = 0; i < cells.Length; i++)
            {
                row.SetText(i, cells[i]);
                row.SetTooltipText(i, cells[i]);
            }

            row.SetCustomColor(Columns - 1, item.Loadable ? UiTheme.TextQuiet : UiTheme.TextCaution);
            if (item.Path == selectPath)
            {
                row.Select(0);
            }
        }

        if (items.Count == 0 && empty is not null)
        {
            var row = CreateItem(root);
            row.SetExpandRight(0, true);
            row.SetText(0, empty);
            for (var i = 0; i < Columns; i++)
            {
                row.SetSelectable(i, false);
            }
        }
    }
}

/// <summary>Extra information below either browser. Details expands the full header on demand (ADR-699).</summary>
public partial class RecordPreview : Label
{
    private string _summary = "";
    private string _selection = "";

    public Button Details { get; } = new Button { Text = Texts.Key("records.details"), ToggleMode = true }
        .WithIcon(UiIcon.Inspector, UiIcons.StatusBarSize);

    public RecordPreview()
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Details.Toggled += ShowDetails;
    }

    public void ShowSelection(RecordList? list)
    {
        var item = list?.Selected;
        Details.Disabled = item is null;
        _selection = item?.Selection ?? "";
        _summary = item is null ? Texts.Key("save.preview.select") : string.Join("   ·   ", list!.ClippedValues());
        if (item?.InBattle == true)
        {
            _summary = string.IsNullOrEmpty(_summary) ? Texts.Line("save.preview.battle") : $"{Texts.Line("save.preview.battle")}   ·   {_summary}";
        }

        Details.SetPressedNoSignal(item?.NeedsReview == true);
        ShowDetails(Details.ButtonPressed);
    }

    private void ShowDetails(bool expanded)
    {
        Text = expanded ? _selection : _summary;
        Visible = Text.Length > 0;
    }
}
