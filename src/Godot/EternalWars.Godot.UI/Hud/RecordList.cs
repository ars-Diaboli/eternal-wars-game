using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>A save or replay, including the complete preview for clipped cells and confirmation prompts (ADR-679).</summary>
public sealed record SaveItem(
    string Path, string Label, string? Name, bool Loadable, string Preview, bool Deletable,
    string Title, string Map, string Player, string Day, string Time, string Compatibility)
{
    public string Selection => $"{Title}   ·   {Preview}";
}

/// <summary>One compact, keyboard-selectable row per file in either browser. Invalid files still have a preview.</summary>
public partial class RecordList : Tree
{
    private IReadOnlyList<SaveItem> _items = [];

    public SaveItem? Selected => GetSelected() is { } row && row.GetIndex() < _items.Count ? _items[row.GetIndex()] : null;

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
