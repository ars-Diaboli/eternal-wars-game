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
        graph.Selection.Zones.Count > 0 || graph.Selection.Connection is not null ? null : "No zone and no connection is selected";

    /// <summary>Why Copy, Cut and Duplicate cannot run: they take zones.</summary>
    public string? WhyNoZones() => graph.Selection.Zones.Count > 0 ? null : "No zone is selected";

    /// <summary>A zone of <paramref name="type"/> on a free spot, selected; why not when every player slot has a start zone already.</summary>
    public string? Add(ZoneType type)
    {
        var (x, y) = graph.FreeSpot();
        if (session.AddZone(type, x, y) is { } id)
        {
            graph.Select(GraphSelection.Of(id));
            return null;
        }

        return "Every player slot (8) has a start zone already.";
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
        return $"Mirrored {Zones(ids.Count)} as {string.Join(", ", images)}; an edit of one carries to its images";
    }

    /// <summary>The zone's mirror cycle is unlinked: its zones are edited apart from now on.</summary>
    public string BreakMirror(string id)
    {
        graph.EndDrag();
        return session.BreakMirror(id) ? $"The mirror of {id} is broken: its zones are edited apart" : $"Zone {id} has no mirror";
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
            return "No zone is selected";
        }

        Clipboard = fragment;
        if (cut)
        {
            session.RemoveZones(fragment.Zones.Select(z => z.Id));
            graph.Select(GraphSelection.None);
        }

        return $"{(cut ? "Cut" : "Copied")} {Zones(fragment.Zones.Count)} and {fragment.Connections.Count} connection(s) between them; Ctrl+V pastes";
    }

    /// <summary>The clipboard's zones come in under the pointer (or in the middle of the view) with new ids, and are selected.</summary>
    public string Paste()
    {
        graph.EndDrag();
        if (Clipboard is not { } fragment)
        {
            return "Nothing was copied";
        }

        var (x, y) = graph.PasteSpot(fragment);
        return Placed(session.Paste(fragment, x, y), fragment, "Pasted");
    }

    /// <summary>A copy of the selected zones beside them, selected.</summary>
    public string Duplicate()
    {
        graph.EndDrag();
        if (session.Copy(graph.Selection.Zones) is not { } fragment)
        {
            return "No zone is selected";
        }

        return Placed(session.Duplicate(fragment.Zones.Select(z => z.Id), 1, 1.5), fragment, "Duplicated"); // below and right, clear of the cards
    }

    private string Placed(IReadOnlyList<string>? ids, TemplateFragment fragment, string verb)
    {
        if (ids is null)
        {
            return $"No room: {fragment.StartZones} start zone(s) need a free player slot each, of 8";
        }

        graph.Select(GraphSelection.Of(ids));
        return $"{verb} {Zones(ids.Count)}";
    }

    /// <summary>Removes the selected zones (one step) or the selected connection.</summary>
    public string Delete()
    {
        graph.EndDrag(); // a removal is a step of its own, not part of a drag
        var selection = graph.Selection;
        graph.Select(GraphSelection.None);
        if (selection.Connection is { } index && session.Disconnect(index))
        {
            return "Removed the connection";
        }

        var removed = session.RemoveZones(selection.Zones);
        return removed == 0 ? "Nothing is selected" : $"Removed {Zones(removed)}";
    }
}
