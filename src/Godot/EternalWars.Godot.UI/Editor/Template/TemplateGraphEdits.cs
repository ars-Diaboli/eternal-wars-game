using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Generation;
using static EternalWars.Godot.UI.Editor.Template.TemplateEditorControls;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>
/// What the template editor does to the graph's selected zones (ADR-270, ADR-271, ADR-272): add, align, spread, mirror, copy, cut, paste,
/// duplicate and delete, each through the <see cref="TemplateEditorSession"/> (one undo step), the graph's drag ended first. The panel's
/// Edit commands, the tools over the graph and the inspector all call these; most return what happened for the message line.
/// </summary>
internal sealed class TemplateGraphEdits(TemplateEditorSession session, TemplateGraphView graph)
{
    /// <summary>
    /// The zones last copied or cut, with the connections between them; kept while another template is opened (the panel lives as long as the
    /// editor), so zones go from one template to another.
    /// </summary>
    public TemplateFragment? Clipboard { get; private set; }

    /// <summary>Why Delete cannot run now; null when a zone or a connection is selected.</summary>
    public string? WhyNothingSelected() =>
        graph.Selection.Zones.Count > 0 || graph.Selection.Connection is not null ? null : Texts.Line("template.edit.nothing-selected");

    /// <summary>Why Copy, Cut and Duplicate cannot run: they take zones.</summary>
    public string? WhyNoZones() => graph.Selection.Zones.Count > 0 ? null : Texts.Line("template.edit.no-zone");

    /// <summary>A zone of <paramref name="type"/> on a free spot, selected; why not when every player slot has a start zone already.</summary>
    public string? Add(ZoneType type)
    {
        var (x, y) = graph.FreeSpot();
        if (session.AddZone(type, x, y) is { } id)
        {
            graph.Select(GraphSelection.Of(id));
            return null;
        }

        return Texts.Line("template.edit.no-slot");
    }

    /// <summary>The selected zones get their images (ADR-272), which join the selection. Returns what happened.</summary>
    public string Mirror(IReadOnlyList<string> ids)
    {
        graph.EndDrag();
        if (session.MirrorRefusal(ids) is { } refusal)
        {
            return refusal;
        }

        var images = session.MakeMirror(ids)!;
        graph.Select(GraphSelection.Of([.. ids, .. images]));
        return Texts.Line("template.edit.mirrored", ("zones", Zones(ids.Count)), ("images", string.Join(", ", images)));
    }

    /// <summary>The zone's mirror cycle is unlinked: its zones are edited apart from now on.</summary>
    public string BreakMirror(string id)
    {
        graph.EndDrag();
        return session.BreakMirror(id) ? Texts.Line("template.edit.mirror-broken", ("zone", id)) : Texts.Line("template.edit.no-mirror", ("zone", id));
    }

    public void Align(GraphLine line)
    {
        graph.EndDrag();
        session.AlignZones(graph.Selection.Zones, line, graph.Grid);
    }

    public void Spread(GraphLine line)
    {
        graph.EndDrag();
        session.SpreadZones(graph.Selection.Zones, line);
    }

    /// <summary>The selected zones and the connections between them go to <see cref="Clipboard"/>; Cut also removes them. Returns what happened.</summary>
    public string Copy(bool cut)
    {
        graph.EndDrag();
        if (session.Copy(graph.Selection.Zones) is not { } fragment)
        {
            return Texts.Line("template.edit.no-zone");
        }

        Clipboard = fragment;
        if (cut)
        {
            session.RemoveZones(fragment.Zones.Select(z => z.Id));
            graph.Select(GraphSelection.None);
        }

        return Texts.Line(cut ? Texts.Key("template.edit.cut") : Texts.Key("template.edit.copied"), ("zones", Zones(fragment.Zones.Count)),
            ("connections", Texts.Plural("template.connections", fragment.Connections.Count)));
    }

    /// <summary>The clipboard's zones come in under the pointer (or in the middle of the view) with new ids, and are selected.</summary>
    public string Paste()
    {
        graph.EndDrag();
        if (Clipboard is not { } fragment)
        {
            return Texts.Line("editor.edit.nothing-copied");
        }

        var (x, y) = graph.PasteSpot(fragment);
        return Placed(session.Paste(fragment, x, y), fragment, Texts.Key("template.edit.pasted"));
    }

    /// <summary>A copy of the selected zones beside them, selected.</summary>
    public string Duplicate()
    {
        graph.EndDrag();
        if (session.Copy(graph.Selection.Zones) is not { } fragment)
        {
            return Texts.Line("template.edit.no-zone");
        }

        return Placed(session.Duplicate(fragment.Zones.Select(z => z.Id), 1, 1.5), fragment,
            Texts.Key("template.edit.duplicated")); // below and right, clear of the cards
    }

    /// <summary>Selects the zones just placed; <paramref name="done"/> is the key of the line that says so.</summary>
    private string Placed(IReadOnlyList<string>? ids, TemplateFragment fragment, string done)
    {
        if (ids is null)
        {
            return Texts.Plural("template.edit.no-room", fragment.StartZones);
        }

        graph.Select(GraphSelection.Of(ids));
        return Texts.Line(done, ("zones", Zones(ids.Count)));
    }

    /// <summary>Removes the selected zones (one step) or the selected connection.</summary>
    public string Delete()
    {
        graph.EndDrag(); // a removal is a step of its own, not part of a drag
        var selection = graph.Selection;
        graph.Select(GraphSelection.None);
        if (selection.Connection is { } index && session.Disconnect(index))
        {
            return Texts.Line("template.edit.connection-removed");
        }

        var removed = session.RemoveZones(selection.Zones);
        return removed == 0 ? Texts.Line("editor.edit.nothing-selected") : Texts.Line("template.edit.removed", ("zones", Zones(removed)));
    }
}
