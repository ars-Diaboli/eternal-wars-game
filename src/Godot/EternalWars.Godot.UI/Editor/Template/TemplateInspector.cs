using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Generation;
using Godot;
using static EternalWars.Godot.UI.Editor.Template.TemplateEditorControls;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>
/// The template editor's inspector, beside the graph: the selected zone's settings (<see cref="ZoneInspector"/>), what can be done with
/// several selected zones (ADR-271), the selected connection's (<see cref="ConnectionInspector"/>), or the template's own when nothing is
/// selected (<see cref="TemplateSettingsInspector"/>). <see cref="Show"/> builds it anew for the graph's selection.
/// </summary>
internal sealed partial class TemplateInspector : VBoxContainer
{
    private TemplateEditorSession _session = null!;
    private TemplateGraphView _graph = null!;
    private TemplateGraphEdits _edits = null!;
    private Action<string> _say = null!;
    private TemplateInspectorForm _form = null!;
    private TemplateSettingsInspector _template = null!;
    private ZoneInspector _zone = null!;
    private ConnectionInspector _connection = null!;

    public TemplateInspector()
    {
        CustomMinimumSize = UiSizes.Width(430);
    }

    /// <summary>
    /// Edits <paramref name="session"/>'s template for <paramref name="graph"/>'s selection; <paramref name="say"/> takes what happened,
    /// <paramref name="refresh"/> asks for the inspector and the top row's sizes to show again at the end of the frame, and
    /// <paramref name="showSizes"/> refills the sizes at once.
    /// </summary>
    public void Bind(
        TemplateEditorSession session, TemplateGraphView graph, TemplateGraphEdits edits, ZonePresetMenus presets, Action<string> say, Action refresh,
        Action showSizes)
    {
        (_session, _graph, _edits, _say) = (session, graph, edits, say);
        _form = new TemplateInspectorForm(this);
        _template = new TemplateSettingsInspector(_form, session, refresh, showSizes);
        _zone = new ZoneInspector(_form, session, graph, edits, presets, say, Rebuild);
        _connection = new ConnectionInspector(_form, session, edits, say, Rebuild);
    }

    /// <summary>Builds the inspector anew for the graph's selection; a field losing the focus as the old rows go does not apply its text.</summary>
    public void Rebuild()
    {
        _form.Clear();
        if (_graph.Selection.Zone is { } zone && _session.Template.Zone(zone) is not null)
        {
            _zone.Show(zone);
        }
        else if (_graph.Selection.Zones.Count > 1)
        {
            ShowZones(_graph.Selection.Zones);
        }
        else if (_graph.Selection.Connection is { } connection && connection < _session.Template.Connections.Count)
        {
            _connection.Show(connection);
        }
        else
        {
            _template.Show();
        }
    }

    /// <summary>Several zones selected (ADR-271): which, and what can be done with all of them.</summary>
    private void ShowZones(IReadOnlyList<string> ids)
    {
        _form.Heading(Texts.Plural("template.inspector.zones-selected", ids.Count));
        AddChild(new Label { Text = string.Join(", ", ids), AutowrapMode = TextServer.AutowrapMode.WordSmart });
        var inner = _session.Copy(ids)?.Connections.Count ?? 0;
        AddChild(new Label { Text = Texts.Plural("template.inspector.connections", inner) });
        var align = new HBoxContainer();
        AddChild(align);
        Button(align, Texts.Line("template.graph.align-row"), () => _edits.Align(GraphLine.Row));
        Button(align, Texts.Line("template.graph.align-column"), () => _edits.Align(GraphLine.Column));
        if (ids.Count >= 3)
        {
            Button(align, Texts.Line("template.graph.spread-row"), () => _edits.Spread(GraphLine.Row));
            Button(align, Texts.Line("template.graph.spread-column"), () => _edits.Spread(GraphLine.Column));
        }

        var edit = new HBoxContainer();
        AddChild(edit);
        Button(edit, Texts.Line("template.inspector.copy"), () => _say(_edits.Copy(cut: false)), UiIcon.Copy);
        Button(edit, Texts.Line("template.inspector.duplicate"), () => _say(_edits.Duplicate()), UiIcon.Duplicate);
        Button(edit, Texts.Line("template.inspector.remove"), () => _say(_edits.Delete()), UiIcon.Delete);
        var refusal = _session.MirrorRefusal(ids);
        var mirror = new Button { Text = Texts.Key("template.inspector.mirror"), Disabled = refusal is not null, TooltipText = refusal ?? "" };
        mirror.Pressed += () => _say(_edits.Mirror(ids));
        AddChild(mirror);
    }
}
