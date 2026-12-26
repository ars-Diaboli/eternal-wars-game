using EternalWars.Godot.Shared.Events;
using EternalWars.Core.Data.Stamps;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.UI;
using EternalWars.Godot.UI.Editor;
using EternalWars.Godot.UI.Editor.Shell;
using EternalWars.Godot.UI.Editor.Tools;
using Godot;

namespace EternalWars.MapEditor;

/// <summary>
/// The Edit menu (ADR-288): Undo and Redo on the tab shown (ADR-268), the selection commands on the tab shown (ADR-271: the map's
/// selection and clipboard, or the template graph's zones), the stamps, and the browser's choice taken by the Object tool.
/// </summary>
internal sealed class EditComposer(EditorParts parts)
{
    /// <summary>The history the Undo and Redo commands work on: the template's on the Template tab, else the map's.</summary>
    private IUndoSession Undoable => parts.OnTemplateTab ? parts.Templates : parts.Editor;

    private MapEditorSession Editor => parts.Editor;

    private ToolPalette Tools => parts.Tools;

    public void Register()
    {
        parts.Command("edit.undo", Texts.Line("editor.edit.undo"), () => Undoable.Undo(), UiIcon.Undo, new(Key.Z, Ctrl: true),
            () => WhyNoHistory(Undoable.History.CanUndo, Texts.Key("editor.edit.nothing-to-undo")));
        parts.Command("edit.redo", Texts.Line("editor.edit.redo"), () => Undoable.Redo(), UiIcon.Redo, new(Key.Y, Ctrl: true),
            () => WhyNoHistory(Undoable.History.CanRedo, Texts.Key("editor.edit.nothing-to-redo")));
        parts.Command("edit.select-all", Texts.Line("editor.edit.select-all"), () => parts.OnTab(parts.TemplatePanel.SelectAll, () =>
            {
                Editor.Selecting.Set(Editor.Selecting.Everything(parts.Context.Level, parts.ToolContext.Filter));
                parts.Say(EditorToolContext.Describe(Editor.Selection));
            }), shortcut: new(Key.A, Ctrl: true), whyNot: () => parts.OnTemplateTab ? null : parts.OnMapTab(), icon: UiIcon.SelectAll);
        parts.Command("edit.deselect", Texts.Line("editor.edit.deselect"), () => parts.OnTab(parts.TemplatePanel.Deselect, Deselect), shortcut: new(Key.Escape),
            whyNot: () => parts.OnTemplateTab ? parts.TemplatePanel.WhyNothingSelected()
                : parts.OnMapTab() ?? (Editor.Selection.IsEmpty && Tools.Tool is SelectTool ? Texts.Line("editor.edit.nothing-selected") : null),
                    icon: UiIcon.Deselect);
        parts.Command("edit.cut", Texts.Line("editor.edit.cut"), () => parts.OnTab(() => parts.Say(parts.TemplatePanel.Copy(cut: true)),
            () => Copy(cut: true)), shortcut: new(Key.X, Ctrl: true),
            whyNot: () => parts.OnTemplateTab ? parts.TemplatePanel.WhyNoZones() : parts.OnMapTab() ?? NothingToCopy(), icon: UiIcon.Cut);
        parts.Command("edit.copy", Texts.Line("editor.edit.copy"), () => parts.OnTab(() => parts.Say(parts.TemplatePanel.Copy(cut: false)),
            () => Copy(cut: false)), shortcut: new(Key.C, Ctrl: true),
            whyNot: () => parts.OnTemplateTab ? parts.TemplatePanel.WhyNoZones() : parts.OnMapTab() ?? NothingToCopy(), icon: UiIcon.Copy);
        parts.Command("edit.paste", Texts.Line("editor.edit.paste"), () => parts.OnTab(() => parts.Say(parts.TemplatePanel.Paste()),
            () => Paste(duplicate: false)), shortcut: new(Key.V, Ctrl: true),
            whyNot: () => parts.OnTemplateTab ? (parts.TemplatePanel.Clipboard is null ? Texts.Line("editor.edit.nothing-copied") : null)
                : parts.OnMapTab() ?? (parts.Clipboard.Fragment is null ? Texts.Line("editor.edit.nothing-copied") : null), icon: UiIcon.Paste);
        parts.Command("edit.duplicate", Texts.Line("editor.edit.duplicate"),
            () => parts.OnTab(() => parts.Say(parts.TemplatePanel.Duplicate()), () => Paste(duplicate: true)), shortcut: new(Key.D, Ctrl: true),
            whyNot: () => parts.OnTemplateTab ? parts.TemplatePanel.WhyNoZones() : parts.OnMapTab() ?? NothingToCopy(), icon: UiIcon.Duplicate);
        parts.Command("edit.delete", Texts.Line("editor.edit.delete"), () => parts.OnTab(() => parts.Say(parts.TemplatePanel.Delete()),
            () => parts.Say(Texts.Plural("editor.edit.deleted", Editor.Selecting.Delete()))),
            shortcut: new(Key.Delete),
            whyNot: () => parts.OnTemplateTab ? parts.TemplatePanel.WhyNothingSelected()
                : parts.OnMapTab() ?? (Editor.Selection.HasThings ? null : Texts.Line("editor.edit.no-thing-selected")),
            icon: UiIcon.Delete);
        parts.Command("edit.save-stamp", Texts.Line("editor.edit.save-selection-stamp"), SaveStamp, whyNot: NothingToCopy, onMap: true, icon: UiIcon.ToolStamp);
        parts.Command("edit.rotate", Texts.Line("editor.edit.rotate"), () => Turn(mirror: false), shortcut: new(Key.R, Ctrl: true), whyNot: NoScenery,
            onMap: true, icon: UiIcon.Rotate);
        parts.Command("edit.mirror", Texts.Line("editor.edit.mirror"), () => Turn(mirror: true), shortcut: new(Key.M, Ctrl: true), whyNot: NoScenery,
            onMap: true, icon: UiIcon.Mirror);
    }

    /// <summary>Why Rotate and Mirror cannot run: only scenery turns, and none is selected.</summary>
    public string? NoScenery() =>
        Editor.Selection.Objects.Any(id => Editor.Scenario.FindObject(id) is Scenery) ? null : Texts.Line("editor.edit.no-scenery-selected");

    /// <summary>Keep the Object tool's choice across maps, resolving it in the new map's catalog.</summary>
    public BrowserCatalog BindBrowser(ObjectBrowser browser, EditorSettingsFile settings)
    {
        var choice = parts.Choice;
        var catalog = new BrowserCatalog(Editor.Catalog, Editor.Scenario.Creatures, Editor.Scenario.Artifacts);
        choice.Rebase(catalog.Find(choice.Entry?.Id ?? BuiltInMapObjects.TreasureChest));
        browser.Bind(catalog, choice, settings, () => StampFolder.Names(EditorFolders.Stamps), name => PasteStamp(name, null), Landscapes(), EditorFolders.Thumbnails);
        browser.WhileInTree(() => choice.Changed += UseChoice, () => choice.Changed -= UseChoice);
        return catalog;
    }

    /// <summary>Shipped landscapes have a separate identity. A personal stamp with the same name stays available.</summary>
    private IReadOnlyList<LandscapeChoice> Landscapes() =>
    [
        .. BuiltInStamps.All.Select(stamp => new LandscapeChoice(
            stamp.Key, Texts.Shown(stamp.Document.Name), stamp.Document.Width, stamp.Document.Height, stamp.Terrains,
            string.Join(", ", stamp.Sites(Editor.Scenario.ObjectCatalog).Select(Texts.Shown)), () => PasteStamp(stamp.Document.Name, stamp.Document))),
    ];

    /// <summary>Resolve the objects against the open scenario each time. The Paste tool keeps the clipboard intact.</summary>
    private void PasteStamp(string name, StampDocument? landscape)
    {
        MapFragment fragment;
        try
        {
            fragment = landscape is null
                ? StampFolder.Load(EditorFolders.Stamps, name, Editor.Scenario)
                : StampSerializer.ToFragment(landscape, Editor.Scenario);
        }
        catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException)
        {
            parts.Say(Texts.Line("editor.edit.stamp-unread", ("stamp", name), ("error", e.Message)));
            return;
        }

        var tool = Tools.Tools.OfType<PasteTool>().First();
        if (Tools.Tool != tool)
        {
            Tools.Use(Tools.Tools.OfType<SelectTool>().First()); // the tool in use lets go; the Paste tool is told its fragment before it comes in
        }

        tool.UseFragment(fragment);
        Tools.Use(tool);
        tool.Hover(parts.Context.Pointed);
        parts.Say(Texts.Line("editor.edit.stamp-placing", ("stamp", name)));
    }

    /// <summary>Something was chosen in the browser: the Object tool comes in and shows it.</summary>
    private void UseChoice()
    {
        var tool = Tools.Tools.OfType<ObjectTool>().First();
        Tools.Use(tool);
        Tools.RefreshOptions();
        tool.Hover(parts.Context.Pointed);
        tool.Refresh();
        if (parts.Choice.Entry is { } entry)
        {
            parts.Say(Texts.Line("editor.edit.object-placing", ("object", entry.Name)));
        }
    }

    /// <summary>Why Undo or Redo cannot run: the line of <paramref name="what"/>.</summary>
    private static string? WhyNoHistory(bool can, string what) => can ? null : Texts.Line(what);

    /// <summary>Why Copy, Cut and Duplicate cannot run: a fragment holds tiles and objects, and none is selected.</summary>
    private string? NothingToCopy() =>
        Editor.Selection.Tiles.Count + Editor.Selection.Objects.Count > 0 ? null : Texts.Line("editor.edit.nothing-to-copy");

    /// <summary>Rotate or Mirror: the selected scenery turns a quarter turn clockwise, or is mirrored left to right.</summary>
    private void Turn(bool mirror)
    {
        var pieces = Editor.Selection.Objects.Count(id => Editor.Scenario.FindObject(id) is Scenery);
        parts.Say((mirror ? Editor.Selecting.Mirror() : Editor.Selecting.Rotate()) switch
        {
            EditResult.Ok => Texts.Plural(mirror ? Texts.Key("editor.edit.mirrored-pieces") : Texts.Key("editor.edit.rotated-pieces"), pieces),
            EditResult.Overlaps => Texts.Line("editor.edit.no-room-over"),
            EditResult.OutOfBounds => Texts.Line("editor.edit.no-room-off-map"),
            var refused => Texts.Line("common.refused", ("reason", refused)),
        });
    }

    /// <summary>Copy or Cut: the selection goes to the clipboard as a fragment.</summary>
    private void Copy(bool cut)
    {
        if ((cut ? Editor.Fragments.Cut() : Editor.Fragments.Copy()) is not { } fragment)
        {
            return;
        }

        parts.Clipboard.Fragment = fragment;
        parts.Commands.NotifyStateChanged();
        Tools.Tool.Refresh();
        parts.Say(Texts.Line(cut && fragment.Objects.Count > 0 ? Texts.Key("editor.edit.cut-done")
            : Texts.Key("editor.edit.copy-done"), ("tiles", Texts.Plural("editor.tiles", fragment.Tiles.Count)),
                ("objects", Texts.Plural("editor.objects", fragment.Objects.Count)),
                    ("paste", parts.Commands["edit.paste"].Shortcut is { } paste ? paste.Text : Texts.Line("editor.edit.paste"))));
    }

    /// <summary>Paste or Duplicate: the Paste tool takes the clipboard or a copy of the selection, and every click puts it on the map.</summary>
    private void Paste(bool duplicate)
    {
        var tool = Tools.Tools.OfType<PasteTool>().First();
        Tools.Use(tool); // first: leaving the tool that was in use lets go of what it was doing
        if (duplicate)
        {
            tool.UseSelection();
        }
        else
        {
            tool.UseClipboard();
        }

        tool.Hover(parts.Context.Pointed); // the ghost shows at once, where the pointer is
        parts.Say(Texts.Line("editor.edit.placing"));
    }

    /// <summary>
    /// Escape, "drop the selection or the tool" (ADR-290): first what the tool is in the middle of (a gate picked, a route started), then
    /// pasting back to the Select tool, then the selection, and with nothing selected the tool, back to Select.
    /// </summary>
    private void Deselect()
    {
        var select = Tools.Tools.OfType<SelectTool>().First();
        if (Tools.Tool.IsBusy)
        {
            Tools.Tool.Abort();
        }
        else if (Tools.Tool is PasteTool || Editor.Selection.IsEmpty)
        {
            Tools.Pick(select);
        }
        else
        {
            Editor.Selecting.Clear();
        }
    }

    /// <summary>"Save selection as stamp": asks for a name, then writes the selection's copy to the stamps folder.</summary>
    private void SaveStamp()
    {
        if (parts.IsBusy || Editor.Fragments.Copy() is not { } fragment)
        {
            return;
        }

        var folder = EditorFolders.Stamps;
        var box = new NameBox { Name = "StampName" };
        parts.Overlays.AddChild(box);
        var taken = StampFolder.Names(folder).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var free = Enumerable.Range(1, taken.Count + 1).Select(n => Texts.Line("editor.edit.stamp-name", ("number", n))).First(n => !taken.Contains(n));
        box.Bind(Texts.Line("editor.edit.save-selection-stamp"), free, name =>
        {
            try
            {
                var replaced = File.Exists(StampFolder.PathOf(folder, name));
                var path = StampFolder.Save(folder, name, fragment);
                parts.Say(Texts.Line(replaced ? Texts.Key("editor.edit.stamp-replaced") : Texts.Key("editor.edit.stamp-saved"), ("stamp", Path.GetFileName(path))));
                parts.Browser.RefreshStamps();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                parts.Say(Texts.Line("editor.edit.stamp-not-saved", ("error", e.Message)));
            }
        });
    }
}
