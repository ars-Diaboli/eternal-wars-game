using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Hud;

internal enum ReportTableSortKind
{
    Text,
    Number,
    Automatic,
}

internal sealed record ReportTableColumn(
    string Title,
    int Width,
    ReportTableSortKind Sort = ReportTableSortKind.Text,
    HorizontalAlignment Alignment = HorizontalAlignment.Left);

internal sealed record ReportTableCell(
    string Text,
    long? Number = null,
    string? TextSort = null,
    bool Unknown = false,
    Func<bool, InfoSheet?>? Info = null,
    Action? Jump = null);

internal sealed record ReportTableRow(IReadOnlyList<ReportTableCell> Cells, bool Pinned = false);

/// <summary>A headed, scrollable report grid. Pressing a heading sorts by it; pressing it again reverses the order.</summary>
internal sealed partial class SortableReportTable : VBoxContainer
{
    private readonly ScrollContainer _scroll;
    private readonly GridContainer _grid = new();
    private readonly Dictionary<Control, Func<bool, InfoSheet?>> _info = [];
    private IReadOnlyList<ReportTableColumn> _columns = [];
    private IReadOnlyList<ReportTableRow> _rows = [];
    private IReadOnlyList<ReportTableRow> _pinnedRows = [];
    private int _sortColumn;
    private bool _descending;

    public SortableReportTable(Vector2 minimumSize)
    {
        _scroll = new ScrollContainer
        {
            CustomMinimumSize = minimumSize,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        }.KeepBarRoom(horizontal: true);
        _grid.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_scroll);
        _scroll.AddChild(_grid);
        _scroll.GuiInput += OpenInfo;
    }

    public void Display(
        IReadOnlyList<ReportTableColumn> columns,
        IReadOnlyList<ReportTableRow> rows,
        IReadOnlyList<ReportTableRow>? pinnedRows = null)
    {
        _columns = columns;
        _rows = rows;
        _pinnedRows = pinnedRows ?? [];
        _sortColumn = 0;
        _descending = false;
        Render();
    }

    public void Clear()
    {
        _info.Clear();
        _grid.ClearChildren();
        _columns = [];
        _rows = [];
        _pinnedRows = [];
        _sortColumn = 0;
        _descending = false;
        _grid.Columns = 1;
    }

    private void Render()
    {
        _info.Clear();
        _grid.ClearChildren();
        _grid.Columns = _columns.Count;
        for (var index = 0; index < _columns.Count; index++)
        {
            var columnIndex = index;
            var column = _columns[index];
            var active = columnIndex == _sortColumn;
            var direction = _descending ? "↓" : "↑";
            var title = Tr(column.Title);
            var button = new Button
            {
                Text = active ? $"{title} {direction}" : column.Title,
                CustomMinimumSize = UiSizes.Width(column.Width),
                FocusMode = Control.FocusModeEnum.None,
                TooltipText = Texts.Line("report.sort", ("column", title), ("direction", Texts.Line(_descending && active ? "report.sort.descending" : "report.sort.ascending"))),
            };
            button.Pressed += () => SortBy(columnIndex);
            _grid.AddChild(button);
        }

        foreach (var (row, _) in OrderedRows())
        {
            AddRow(row);
        }

        foreach (var row in _pinnedRows)
        {
            AddRow(row);
        }
    }

    private IEnumerable<(ReportTableRow Row, int Index)> OrderedRows()
    {
        var ordered = _rows.Select((row, index) => (Row: row, Index: index)).ToList();
        ordered.Sort((left, right) =>
        {
            var a = left.Row.Cells[_sortColumn];
            var b = right.Row.Cells[_sortColumn];
            var comparison = Compare(a, b, _columns[_sortColumn]);
            return comparison == 0 ? left.Index.CompareTo(right.Index) : comparison;
        });
        return ordered;
    }

    private void SortBy(int column)
    {
        if (_sortColumn == column)
        {
            _descending = !_descending;
        }
        else
        {
            _sortColumn = column;
            _descending = false;
        }

        Render();
    }

    private int Compare(ReportTableCell left, ReportTableCell right, ReportTableColumn column)
    {
        if (left.Unknown || right.Unknown)
        {
            return left.Unknown == right.Unknown ? 0 : left.Unknown ? 1 : -1;
        }

        var comparison = column.Sort switch
        {
            ReportTableSortKind.Number => (left.Number ?? long.MinValue).CompareTo(right.Number ?? long.MinValue),
            ReportTableSortKind.Automatic when left.Number is { } a && right.Number is { } b => a.CompareTo(b),
            _ => StringComparer.OrdinalIgnoreCase.Compare(left.TextSort ?? left.Text, right.TextSort ?? right.Text),
        };
        return _descending ? -comparison : comparison;
    }

    private void AddRow(ReportTableRow row)
    {
        for (var index = 0; index < _columns.Count; index++)
        {
            var column = _columns[index];
            var cell = row.Cells[index];
            if (cell.Jump is { } jump)
            {
                var button = new Button
                {
                    Text = cell.Text, CustomMinimumSize = UiSizes.Width(column.Width),
                    TooltipText = Texts.Key("adventure.show"), AutowrapMode = TextServer.AutowrapMode.WordSmart,
                }.WithIcon(UiIcon.Map, keepText: true);
                button.Pressed += jump;
                _grid.AddChild(button);
                continue;
            }

            var label = new Label
            {
                Text = cell.Text,
                CustomMinimumSize = UiSizes.Size(column.Width, 28),
                HorizontalAlignment = column.Alignment,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                ClipText = true,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            if (row.Pinned)
            {
                label.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.3f));
            }

            if (cell.Info is { } info)
            {
                label.WithFocusInfo(info);
                _info[label] = info;
            }

            _grid.AddChild(label);
        }
    }

    private void OpenInfo(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } || InfoWindow.Current is not { } window)
        {
            return;
        }

        var pointer = _scroll.GetGlobalMousePosition();
        foreach (var (control, sheet) in _info)
        {
            if (control.IsVisibleInTree() && control.GetGlobalRect().HasPoint(pointer) && sheet(window.Detailed) is { } info)
            {
                window.OpenBeside(info, control);
                _scroll.AcceptEvent();
                return;
            }
        }
    }
}
