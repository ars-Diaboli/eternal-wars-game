using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;
using static EternalWars.Godot.UI.Editor.Template.TemplateEditorControls;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>
/// The selected connection in the template editor's inspector: its kind, guard value, passages and chance; a normal one's guard and a
/// border guard's keymaster colour; Remove. A change that alters which rows show (the kind, the guard) shows the inspector again through
/// <paramref name="showInspector"/>.
/// </summary>
internal sealed class ConnectionInspector(
    TemplateInspectorForm form, TemplateEditorSession session, TemplateGraphEdits edits, Action<string> say, Action showInspector)
{
    public void Show(int index)
    {
        var c = session.Template.Connections[index];
        form.Heading($"Connection {c.From} – {c.To}");
        form.Choice("Kind", Enum.GetValues<ConnectionKind>(), c.Kind, v =>
        {
            Connection(index, x => x with { Kind = v });
            showInspector();
        }, icon: k => KindIcon(k));
        if (c.Kind != ConnectionKind.Wide)
        {
            form.Spin("Guard value", c.GuardValue, 0, 100000, v => Connection(index, x => x with { GuardValue = v }), step: 100, tooltip: "Neutral army power (creature value × count); 0 = unguarded");
        }

        form.Spin("Passages", c.Passages, 1, TemplateValidator.MaxPassages, v => Connection(index, x => x with { Passages = v }));
        form.Spin("Chance %", c.Chance, 1, 100, v => Connection(index, x => x with { Chance = v }), tooltip: "How often the connection is made; one the zones need is always made");
        if (c.Kind == ConnectionKind.Normal)
        {
            ShowGuard(index, c);
        }

        Button(form.Box, "Remove connection (Del)", () => say(edits.Delete()));
    }

    /// <summary>A normal connection's guard (the template's when unset) and, for a border guard or gate, its keymaster's colour.</summary>
    private void ShowGuard(int index, TemplateConnection c)
    {
        var guards = new List<ConnectionGuard?> { null };
        guards.AddRange(Enum.GetValues<ConnectionGuard>().Select(g => (ConnectionGuard?)g));
        form.Choice("Guard", guards, c.Guard, v =>
        {
            Connection(index, x => x with { Guard = v });
            showInspector();
        }, v => v?.ToString() ?? $"template's ({session.Template.ConnectionGuard})", v => GuardIcon(v ?? session.Template.ConnectionGuard));
        if (session.Template.GuardOf(c) is ConnectionGuard.BorderGuard or ConnectionGuard.BorderGate)
        {
            var colours = new List<ObjectColour?> { null };
            colours.AddRange(Enum.GetValues<ObjectColour>().Select(o => (ObjectColour?)o));
            form.Choice("Keymaster colour", colours, c.Colour, v => Connection(index, x => x with { Colour = v }), v => v?.ToString() ?? "drawn from the seed");
        }
    }

    private void Connection(int index, Func<TemplateConnection, TemplateConnection> change)
    {
        if (index < session.Template.Connections.Count)
        {
            session.UpdateConnection(index, change(session.Template.Connections[index]));
        }
    }
}
