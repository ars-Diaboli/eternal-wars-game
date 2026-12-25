using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.UI.Editor;
using EternalWars.Godot.UI.Editor.Shell;
using EternalWars.Godot.UI.Editor.Tools;

namespace EternalWars.MapEditor;

/// <summary>
/// The menu bar and the toolbar (ADR-288), built from the command registry, with the lists the menus fill when they open (the recent
/// files, the bookmarks, the overlays, the shipped templates, the sample maps); and the commands that pick each tool.
/// </summary>
internal sealed class MenuComposer(EditorParts parts, FileComposer files)
{
    /// <summary>The command that picks <paramref name="tool"/>.</summary>
    public static string ToolCommand(IEditorTool tool) => $"tool.{tool.Id}";

    /// <summary>A command for each tool: its key, on while the tool is in use.</summary>
    public void RegisterTools()
    {
        var tools = parts.Tools;
        foreach (var tool in tools.Tools)
        {
            parts.Commands.Register(new EditorCommand(ToolCommand(tool), tool.Name, () => tools.Pick(tool))
            {
                Icon = tool.Icon, Shortcut = tool.Shortcut is { } key ? new CommandShortcut(key) : null, WhyNot = parts.OnMapTab, IsOn = () => tools.Tool == tool, IsChoice = true,
            });
        }
    }

    public void Bind(MenuBarView menuBar, ToolbarView toolbar)
    {
        var commands = parts.Commands;
        var fileService = parts.Files;
        var templateFiles = parts.TemplateFiles;
        menuBar.Bind(commands,
        [
            new(Texts.Line("editor.menu.file"), ["file.new", null, "file.open", ">" + Texts.Line("editor.menu.open-recent"), null, "file.save",
                "file.save-as", null, "file.export-report", "file.export-picture", null, "file.quit"])
            {
                Lists =
                [
                    new(Texts.Line("editor.menu.open-recent"), () => [.. fileService.Recent.Select(path => (path,
                        (Action)(() => fileService.Open(path))))], Texts.Line("editor.menu.no-recent")),
                ],
            },
            new(Texts.Line("editor.menu.edit"), ["edit.undo", "edit.redo", null, "edit.cut", "edit.copy", "edit.paste", "edit.duplicate",
                "edit.delete", "edit.save-stamp", null, "edit.rotate", "edit.mirror", null, "edit.select-all", "edit.deselect", "edit.find", null,
                    "edit.preferences"]),
            new(Texts.Line("editor.menu.view"), ["view.palette", null, "view.map-tab", "templates.editor", null, "view.level", "view.ghost-level",
                "view.grid", "view.clutter", null, "view.top-down",
                "view.focus", "view.whole-map", "view.go-to", ">" + Texts.Line("editor.menu.bookmarks"),
                    ">" + Texts.Line("editor.menu.store-bookmark"), null, ">" + Texts.Line("editor.menu.overlay"), null, "view.left", "view.bottom",
                        "view.right", "view.panels", null, "view.inspector", "view.layers", "view.overlays", "view.fairness", "view.problems",
                            "view.history", "view.output"])
            {
                Lists =
                [
                    new(Texts.Line("editor.menu.bookmarks"), () => parts.OnMapTab() is not null ? []
                        : [.. parts.Bookmarks.Stored.Select(n => (parts.KeyHint(Texts.Line("editor.menu.bookmark", ("number", n)),
                            $"view.bookmark-{n}"), (Action)(() => commands.Run($"view.bookmark-{n}"))))],
                        Texts.Line("editor.menu.no-bookmarks")),
                    new(Texts.Line("editor.menu.store-bookmark"), () => parts.OnMapTab() is not null ? []
                        : [.. Enumerable.Range(CameraBookmarks.First, CameraBookmarks.Last - CameraBookmarks.First + 1)
                        .Select(n => (parts.KeyHint(Texts.Line("editor.menu.bookmark", ("number", n)), $"view.store-bookmark-{n}"),
                            (Action)(() => commands.Run($"view.store-bookmark-{n}"))))],
                        Texts.Line("editor.only-map-tab")),
                    new(Texts.Line("editor.menu.overlay"), () => [.. OverlaysPanel.Names.Select(o => (o.Text,
                        (Action)(() => parts.OverlayPanel.Choose(o.Kind))))], Texts.Line("editor.menu.no-overlay")),
                ],
            },
            new(Texts.Line("editor.menu.map"), ["map.settings", "map.general", "map.players", "map.conditions", "map.bans", "map.week-events",
                "map.rumours", "map.texts", null, "map.events", null, "map.resize", "map.crop", null, "view.problems", "view.fairness"]),
            new(Texts.Line("editor.menu.tools"), [.. parts.Tools.Tools.Select(ToolCommand)]),
            new(Texts.Line("editor.menu.templates"), ["templates.editor", null, "template.new", "template.open",
                ">" + Texts.Line("editor.menu.recent-templates"), ">" + Texts.Line("editor.menu.shipped-templates"), null, "template.save", "template.save-as"])
            {
                Lists =
                [
                    new(Texts.Line("editor.menu.recent-templates"), () => [.. templateFiles.Recent.Select(path => (path,
                        (Action)(() => files.OpenTemplate(() => templateFiles.Open(path)))))],
                        Texts.Line("editor.menu.no-recent-templates")),
                    new(Texts.Line("editor.menu.shipped-templates"), () => [.. templateFiles.Shipped.Select(t => (t.Name,
                        (Action)(() => files.OpenTemplate(() => templateFiles.OpenShipped(t)))))], Texts.Line("editor.menu.none")),
                ],
            },
            new(Texts.Line("editor.menu.test"), ["test.play"]),
            new(Texts.Line("editor.menu.help"), ["help.help", null, ">" + Texts.Line("editor.menu.sample-maps")])
            {
                Lists = [new(Texts.Line("editor.menu.sample-maps"), () => [.. FileComposer.Samples.Select(m => (m.Name,
                    (Action)(() => files.OpenSample(m))))], Texts.Line("editor.menu.none"))],
            },
        ]);
        toolbar.Bind(commands,
        [
            "file.new", "templates.editor", "file.open", "file.save", null,
            "edit.undo", "edit.redo", null, "view.level", "view.grid", null, "view.left", "view.bottom", "view.right", null, "test.play",
        ]);
    }
}
