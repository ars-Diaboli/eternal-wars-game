using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Generation;
using EternalWars.Godot.UI.Editor.Shell;
using Godot;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>
/// Zone presets (ADR-273) in the template editor: the drop-down menus listing them (built in, then the user's), adding a zone from one,
/// giving a zone one's settings, keeping a zone's settings as one of the user's (asked for a name over <paramref name="owner"/>) and
/// forgetting one. Each says what happened through <paramref name="say"/>.
/// </summary>
internal sealed class ZonePresetMenus(
    TemplateEditorSession session, TemplateGraphView graph, IZonePresetFiles? files, Node owner, Action<string> say, Action showInspector)
{
    /// <summary>Whether the user's presets are kept (Save as preset and Delete preset are offered).</summary>
    public bool KeepsUserPresets => files is not null;

    /// <summary>The built-in presets, then the user's.</summary>
    private IReadOnlyList<ZonePreset> Presets() => [.. ZonePresets.BuiltIn, .. UserPresets()];

    private IReadOnlyList<ZonePreset> UserPresets() => files?.Load() ?? [];

    /// <summary>A drop-down button listing the presets (only the user's with <paramref name="userOnly"/>), read anew each time it opens.</summary>
    public MenuButton Menu(string text, string tooltip, Action<ZonePreset> picked, bool userOnly)
    {
        var menu = new MenuButton { Text = text, TooltipText = tooltip, Flat = false };
        var shown = new List<ZonePreset>();
        menu.AboutToPopup += () =>
        {
            var popup = menu.GetPopup();
            popup.Clear();
            shown.Clear();
            shown.AddRange(userOnly ? UserPresets() : Presets());
            for (var i = 0; i < shown.Count; i++)
            {
                if (i > 0 && shown[i].BuiltIn != shown[i - 1].BuiltIn)
                {
                    popup.AddSeparator();
                }

                popup.AddItem(shown[i].BuiltIn ? shown[i].Name : Texts.Line("template.preset.yours", ("preset", shown[i].Name)), i);
            }

            if (shown.Count == 0)
            {
                popup.AddItem(Texts.Line("template.preset.none-yet"), int.MaxValue); // not -1: Godot numbers that by index
                popup.SetItemDisabled(0, true);
            }
        };
        menu.GetPopup().IdPressed += id =>
        {
            if (id >= 0 && id < shown.Count)
            {
                picked(shown[(int)id]);
            }
        };
        return menu;
    }

    /// <summary>A zone with the preset's settings on a free spot, selected.</summary>
    public void Add(ZonePreset preset)
    {
        graph.EndDrag();
        var (x, y) = graph.FreeSpot();
        if (session.AddZone(preset, x, y) is { } id)
        {
            graph.Select(GraphSelection.Of(id));
            say(Texts.Line("template.preset.added", ("zone", id), ("preset", preset.Name)));
        }
        else
        {
            say(Texts.Line("template.edit.no-slot"));
        }
    }

    /// <summary>The zone gets the preset's settings; the inspector shows them.</summary>
    public void Apply(string id, ZonePreset preset)
    {
        graph.EndDrag();
        say(session.ApplyPreset(id, preset)
            ? Texts.Line("template.preset.applied", ("zone", id), ("preset", preset.Name))
            : Texts.Line("template.preset.no-room", ("preset", preset.Name), ("zone", id)));
        showInspector();
    }

    /// <summary>Asks for a name and keeps the zone's settings as a preset of the user's.</summary>
    public void SaveAs(string id)
    {
        if (files is not { } kept || session.Template.Zone(id) is not { } zone)
        {
            return;
        }

        var box = new NameBox { Name = "PresetName" };
        owner.AddChild(box);
        var taken = UserPresets().Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var proposal = Enumerable.Range(1, taken.Count + 1).Select(n => Texts.Line("template.preset.default-name", ("number", n))).First(n => !taken.Contains(n));
        box.Bind(Texts.Line("template.preset.save-title", ("zone", id)), proposal, name =>
        {
            try
            {
                var replaced = kept.Exists(name);
                kept.Save(ZonePresets.Of(name, zone));
                say(Texts.Line(replaced ? Texts.Key("template.preset.replaced") : Texts.Key("template.preset.saved"), ("preset", name)));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                say(Texts.Line("template.preset.not-saved", ("error", e.Message)));
            }
        });
    }

    /// <summary>Forgets one of the user's presets.</summary>
    public void Delete(ZonePreset preset)
    {
        try
        {
            say(files?.Delete(preset.Name) == true ? Texts.Line("template.preset.deleted", ("preset", preset.Name))
                : Texts.Line("template.preset.not-there", ("preset", preset.Name)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            say(Texts.Line("template.preset.not-deleted", ("error", e.Message)));
        }
    }
}
