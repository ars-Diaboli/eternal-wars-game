using EternalWars.Core.Generation;
using Godot;
using static EternalWars.Godot.UI.Editor.Template.TemplateEditorControls;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>
/// The tools over the template graph (ADR-270, ADR-272), for the selected zones: snap to grid, align in a row or a column, spread across or
/// down, mirror, and arrange the whole graph. <see cref="ShowTools"/> enables what the selection allows.
/// </summary>
internal sealed partial class TemplateGraphTools : HFlowContainer
{
    private readonly CheckBox _snap = new()
    {
        Text = "Snap to grid", ButtonPressed = true, TooltipText = "Dragged zones and aligned rows land on a grid of half a graph unit",
    };

    private TemplateEditorSession _session = null!;
    private TemplateGraphView _graph = null!;
    private Button _alignRow = null!;
    private Button _alignColumn = null!;
    private Button _spreadRow = null!;
    private Button _spreadColumn = null!;
    private Button _mirror = null!;

    /// <summary>Builds the tools for <paramref name="graph"/>; <paramref name="say"/> takes what Mirror did.</summary>
    public void Bind(TemplateEditorSession session, TemplateGraphView graph, TemplateGraphEdits edits, Action<string> say)
    {
        (_session, _graph) = (session, graph);
        _snap.Toggled += on => graph.SnapToGrid = on;
        AddChild(_snap);
        AddChild(new VSeparator());
        _alignRow = ToolButton(this, "Align in a row", "The selected zones at one height", () => edits.Align(GraphLine.Row));
        _alignColumn = ToolButton(this, "Align in a column", "The selected zones one above the other", () => edits.Align(GraphLine.Column));
        _spreadRow = ToolButton(this, "Spread across", "The selected zones evenly from left to right, the outer two staying", () => edits.Spread(GraphLine.Row));
        _spreadColumn = ToolButton(this, "Spread down", "The selected zones evenly from top to bottom, the outer two staying", () => edits.Spread(GraphLine.Column));
        _mirror = ToolButton(this, "Mirror", "", () => say(edits.Mirror(graph.Selection.Zones)));
        _mirror.WithIcon(UiIcon.MirrorVertical, keepText: true);
        AddChild(new VSeparator());
        Button(this, "Arrange", () =>
        {
            graph.EndDrag();
            session.ArrangeGraph(all: true);
        }, UiIcon.Arrange);
    }

    /// <summary>Align takes two selected zones, Spread three, Mirror zones not mirrored yet in a template with a symmetry.</summary>
    public void ShowTools()
    {
        var count = _graph.Selection.Zones.Count;
        _alignRow.Disabled = _alignColumn.Disabled = count < 2;
        _spreadRow.Disabled = _spreadColumn.Disabled = count < 3;
        var refusal = _session.MirrorRefusal(_graph.Selection.Zones);
        _mirror.Disabled = refusal is not null;
        _mirror.TooltipText = refusal ?? $"Add the selected zones' images under the template's symmetry ({_session.Template.Symmetry}); an edit of one carries to its images";
    }
}
