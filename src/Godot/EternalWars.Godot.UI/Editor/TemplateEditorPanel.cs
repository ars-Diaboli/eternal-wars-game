using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Generation;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Editor.Template;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// The template editor (ADR-070 RMG-10, ADR-117), like HotA's: the zone graph on the left (<see cref="TemplateGraphView"/>), on the right the
/// settings of the selected zone or connection, or of the template when nothing is selected, and under the graph the validator's issues, live,
/// and the template's undo history.
/// Every control applies at once through the <see cref="TemplateEditorSession"/>, one undo step each (EDIT-2, ADR-268); an undo, a redo or
/// another template shows every part again. The top row: the template's name (an asterisk over unsaved work), New, Open, a shipped template
/// (read-only), Save and Save as (the <see cref="TemplateFileService"/>, ADR-269), add zones, and Generate (size and seed, ADR-274), whose
/// map shows in the Preview tab beside the graph; the Seeds tab generates many seeds at that size. The app places it (the editor's Template tab, EDIT-3, ADR-250)
/// and shows a map once one is opened in the map editor. The panel composes its parts (ADR-455): the <see cref="TemplateTopRow"/>, the
/// <see cref="TemplateGraphTools"/> over the graph, the <see cref="TemplateViews"/> (graph, preview, seeds) and the <see cref="TemplateInspector"/>;
/// the edits of the graph's selection are <see cref="TemplateGraphEdits"/>, the presets' menus <see cref="ZonePresetMenus"/>.
/// </summary>
public partial class TemplateEditorPanel : PanelContainer
{
    private readonly TemplateGraphView _graph = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
    private readonly TemplateTopRow _top = new();
    private readonly TemplateGraphTools _tools = new();
    private readonly TemplateViews _views = new();
    private readonly TemplateInspector _inspector = new();
    private readonly ItemList _issues = new()
    {
        Name = "Issues", TooltipText = Texts.Key("template.editor.issues-tip"),
    };

    private readonly HistoryPanel _history = new() { Name = "History" };
    private readonly Label _message = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private TemplateEditorSession _session = null!;
    private TemplateGraphEdits _edits = null!;
    private RefreshScheduler _replaced = null!;

    public TemplateEditorSession Session => _session;

    public void Bind(TemplateEditorSession session, TemplateEditorHost host)
    {
        _session = session;
        _edits = new TemplateGraphEdits(session, _graph);
        var presets = new ZonePresetMenus(session, _graph, host.Presets, this, Say, () => _inspector.Rebuild());
        ThemeTypeVariation = UiTheme.PagePanel;

        var rows = new VBoxContainer();
        AddChild(rows);
        rows.AddChild(_top);
        _top.Bind(session, host, _edits, presets, _views.Generate, Say);

        var body = new HSplitContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        rows.AddChild(body);
        var left = new VSplitContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        body.AddChild(left);
        // The graph with its tools over it (ADR-270, for the selected zones), beside the preview and the batch's seeds (ADR-274).
        var graph = new VBoxContainer();
        left.AddChild(_views);
        _views.Bind(graph, session, host, _top.Request, Say, _top.ShowSeed);
        graph.AddChild(_tools);
        _tools.Bind(session, _graph, _edits, Say);
        graph.AddChild(_graph);
        // Under the graph: the live issues, and the template's undo history (EDIT-2: the bottom region's History is the map's).
        var under = new VBoxContainer();
        left.AddChild(under);
        var below = new TabContainer { CustomMinimumSize = UiSizes.Height(120), SizeFlagsVertical = SizeFlags.ExpandFill };
        under.AddChild(below);
        below.AddChild(_issues);
        below.SetTabTitle(0, Texts.Key("template.editor.issues"));
        below.WithTabIcon(0, UiIcon.Error);
        below.AddChild(_history);
        below.SetTabTitle(1, Texts.Key("template.editor.history"));
        below.WithTabIcon(1, UiIcon.History);
        _history.Bind(session, Texts.Key("editor.history.start-tip-template"));
        under.AddChild(_message);
        var scroll = new ScrollContainer { CustomMinimumSize = UiSizes.Width(450) }.KeepBarRoom();
        body.AddChild(scroll);
        scroll.AddChild(_inspector);
        _inspector.Bind(session, _graph, _edits, presets, Say, () => _replaced.Request(), _top.ShowSizes);

        _graph.Bind(session);
        _graph.SelectionChanged += _ =>
        {
            _inspector.Rebuild();
            _tools.ShowTools();
        };
        // An undo, a redo or another template: the inspector and the sizes show it once, at the end of the frame (the history may be moving
        // through several steps, and the change can come from a control of the inspector itself).
        _replaced = new RefreshScheduler(this, () =>
        {
            _inspector.Rebuild();
            _top.ShowSizes();
        });
        var details = new RefreshScheduler(this, () =>
        {
            ShowIssues(session.Issues);
            _tools.ShowTools();
            _views.ShowStale();
        });
        _graph.DragFinished += details.Request;
        this.SubscribeWhileInTree<TemplateChanged>(session.Events, e =>
        {
            _graph.Refresh();
            if (!session.IsStepOpen) details.Request();
            if (e.Replaced)
            {
                _replaced.Request();
            }
        });
        // The service and this panel both live as long as the editor: plain events.
        host.Files.Changed += _top.ShowTitle;
        host.Files.Opened += Opened;

        _top.ShowTitle();
        _top.ShowSizes();
        ShowIssues(session.Issues);
        _inspector.Rebuild();
        _tools.ShowTools();
    }

    private void Say(string message) => _message.Text = message;

    // The selection and the clipboard (ADR-271): the editor's Edit commands call these on the Template tab ---------------------------

    /// <summary>
    /// The zones last copied or cut, with the connections between them; kept while another template is opened (the panel lives as long as the
    /// editor), so zones go from one template to another.
    /// </summary>
    public TemplateFragment? Clipboard => _edits.Clipboard;

    /// <summary>Why Delete cannot run now; null when a zone or a connection is selected.</summary>
    public string? WhyNothingSelected() => _edits.WhyNothingSelected();

    /// <summary>Why Copy, Cut and Duplicate cannot run: they take zones.</summary>
    public string? WhyNoZones() => _edits.WhyNoZones();

    public void SelectAll() => _graph.SelectAll();

    public void Deselect() => _graph.Select(GraphSelection.None);

    /// <summary>The selected zones and the connections between them go to <see cref="Clipboard"/>; Cut also removes them. Returns what happened.</summary>
    public string Copy(bool cut) => _edits.Copy(cut);

    /// <summary>The clipboard's zones come in under the pointer (or in the middle of the view) with new ids, and are selected.</summary>
    public string Paste() => _edits.Paste();

    /// <summary>A copy of the selected zones beside them, selected.</summary>
    public string Duplicate() => _edits.Duplicate();

    /// <summary>Removes the selected zones (one step) or the selected connection.</summary>
    public string Delete() => _edits.Delete();

    /// <summary>Another template is in the editor: nothing selected, the graph centred.</summary>
    private void Opened()
    {
        _graph.Select(GraphSelection.None);
        _graph.Refresh(centre: true);
        _message.Text = "";
    }

    private void ShowIssues(IReadOnlyList<TemplateIssue> issues)
    {
        _issues.Clear();
        foreach (var issue in issues)
        {
            var index = _issues.AddItem($"{(issue.Severity == IssueSeverity.Error ? Texts.Line("template.editor.error")
                : Texts.Line("template.editor.warning"))}: {issue.Message}", ProblemsPanel.SeverityIcon(issue.Severity));
            _issues.SetItemCustomFgColor(index, issue.Severity == IssueSeverity.Error ? UiTheme.IssueError : UiTheme.IssueWarning);
        }

        if (issues.Count == 0)
        {
            _issues.AddItem(Texts.Line("template.editor.no-issues"));
        }
    }
}
