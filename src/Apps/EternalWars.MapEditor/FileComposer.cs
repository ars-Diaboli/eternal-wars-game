using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Analysis;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Godot.Shared;
using EternalWars.Godot.UI;
using EternalWars.Godot.UI.Editor;
using EternalWars.Godot.UI.Editor.Shell;
using Godot;

namespace EternalWars.MapEditor;

/// <summary>
/// The editor's files (ADR-288): a new map (the wizard, a sample), Open, Save and Save as on the tab shown (the map's file, or the
/// template's on the Template tab, ADR-269), the template commands, the exports and Quit. The files themselves are the
/// <see cref="FileService"/>'s and the <see cref="TemplateFileService"/>'s.
/// </summary>
internal sealed class FileComposer(EditorParts parts, GenerateComposer generate)
{
    /// <summary>The sample maps offered: the shipped maps written in code, then the shipped map files (ADR-759), which tell about themselves.</summary>
    public static IReadOnlyList<SampleMap> Samples => AllSamples.Value;

    private static readonly Lazy<IReadOnlyList<SampleMap>> AllSamples = new(() =>
        [.. SampleMaps.All, .. BuiltInMaps.All.Select(m => new SampleMap(m.Name, m.Description, content => m.Create(content)))]);

    /// <summary>Reads what the sample maps are called off the main thread, before a menu asks for it.</summary>
    public static void PrepareSamples() => Task.Run(() => AllSamples.Value);

    public void Register()
    {
        var files = parts.Files;
        var templates = parts.TemplateFiles;
        parts.Command("file.new", Texts.Line("editor.file.new-map"), OpenWizard, shortcut: new(Key.N, Ctrl: true), icon: UiIcon.New);
        parts.Command("file.open", Texts.Line("editor.file.open"), () => parts.OnTab(templates.Open, () => files.Open()), UiIcon.Load, new(Key.O, Ctrl: true));
        parts.Command("file.save", Texts.Line("editor.file.save"), () => parts.OnTab(() => templates.Save(), () => files.Save()), UiIcon.Save,
            new(Key.S, Ctrl: true));
        parts.Command("file.save-as", Texts.Line("editor.file.save-as"), () => parts.OnTab(() => templates.SaveAs(), () => files.SaveAs()),
            shortcut: new(Key.S, Ctrl: true, Shift: true), icon: UiIcon.SaveAs);
        parts.Command("file.export-report", Texts.Line("editor.file.export-report"), ExportReport, UiIcon.ExportReport);
        parts.Command("file.export-picture", Texts.Line("editor.file.export-picture"), ExportPicture, onMap: true, icon: UiIcon.ExportPicture);
        parts.Command("file.quit", Texts.Line("editor.file.quit"), Quit, shortcut: new(Key.Q, Ctrl: true), icon: UiIcon.Quit);
        parts.Command("template.new", Texts.Line("editor.file.new-template"), () => OpenTemplate(templates.New), UiIcon.New);
        parts.Command("template.open", Texts.Line("editor.file.open-template"), () => OpenTemplate(templates.Open), UiIcon.Load);
        parts.Command("template.save", Texts.Line("editor.file.save-template"), () => templates.Save(), UiIcon.Save);
        parts.Command("template.save-as", Texts.Line("editor.file.save-template-as"), () => templates.SaveAs(), UiIcon.SaveAs);
    }

    /// <summary>The new-map wizard (ADR-259): it ends on a blank map or in the Generate tab, set to the chosen template.</summary>
    public void OpenWizard()
    {
        if (parts.IsBusy)
        {
            return;
        }

        var wizard = new NewMapWizard { Name = "NewMap" };
        parts.Overlays.AddChild(wizard);
        wizard.Bind(parts.Preferences.DefaultMapSize, generate.GeneratorTemplates(), request =>
        {
            if (request.Template is { } template)
            {
                parts.Workspace.ShowPage(EditorWorkspace.MapPage);
                parts.Generate.Preset(template, request.Size, request.Settings.Humans.Count, request.Settings.Humans);
                parts.Workspace.ShowTab(parts.Generate);
            }
            else
            {
                // The next steps for a first map (ADR-279): what the blank map lacks to be played.
                parts.Files.OpenNew(BlankScenario.Create(request.Settings, GameContent.All), () => parts.Say(
                    Texts.Line("editor.file.blank-map")));
            }
        });
    }

    /// <summary>A sample map (ADR-259) opened as a new, unsaved map, through the map format like a file: from the empty state or Help → Sample maps.</summary>
    public void OpenSample(SampleMap sample) =>
        parts.Files.OpenNew(MapConverter.ToGameState(MapConverter.ToDocument(sample.Create(GameContent.All)), GameContent.All));

    /// <summary>
    /// Closes the editor, after the questions over the template's unsaved work and then the map's. A template autosave not offered yet is
    /// offered first (quitting properly would forget it); nothing happens while a question or a dialog is open.
    /// </summary>
    public void Quit()
    {
        if (parts.IsBusy)
        {
            return;
        }

        if (parts.TemplateFiles.HasRestoreOffer)
        {
            parts.Workspace.ShowPage(parts.TemplatePage);
            parts.TemplateFiles.OfferRestore();
            return;
        }

        parts.TemplateFiles.WhenSafe(() => parts.Files.Quit(parts.TemplateFiles.EndSession));
    }

    /// <summary>
    /// A template command from the menus: the Template tab shows, then <paramref name="open"/> runs (it may ask over unsaved work). A template
    /// autosave waiting to be offered is offered instead; the command is chosen again after that question.
    /// </summary>
    public void OpenTemplate(Action open)
    {
        parts.Workspace.ShowPage(parts.TemplatePage);
        if (parts.TemplateFiles.IsBusy)
        {
            parts.Say(Texts.Line("editor.file.answer-question-first"));
            return;
        }

        open();
    }

    /// <summary>File → Export report (ADR-266): the problems of the map as it is now and its fairness numbers, as Markdown.</summary>
    private void ExportReport() => parts.Files.PickExport(Texts.Line("editor.file.export-report-title"), " report", ".md",
        Texts.Line("editor.file.markdown"), path =>
    {
        var state = parts.Editor.Scenario;
        string report;
        try
        {
            report = MapReport.Markdown(state, new MapAnalysis(state).Fairness(), ProblemsPanel.Validate(state));
        }
        catch (Exception e)
        {
            parts.Say(Texts.Line("editor.file.map-not-analysed", ("error", e.Message)));
            return;
        }

        try
        {
            File.WriteAllText(path, report);
            parts.Say(Texts.Line("editor.file.report-exported", ("file", path)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            parts.Say(Texts.Line("editor.file.report-not-exported", ("error", e.Message)));
        }
    });

    /// <summary>File → Export map picture (ADR-266): the level shown, top-down, as a PNG; the selection's marks and the captions are left out.</summary>
    private void ExportPicture() => parts.Files.PickExport(Texts.Line("editor.file.export-picture-title"), "", ".png",
        Texts.Line("editor.file.png-pictures"), path =>
    {
        var level = parts.Context.Level;
        parts.Workspace.SetExportingPicture(true);
        MapPicture.Take(parts.Root, parts.Editor.Scenario.Map, level, parts.World!, [parts.SelectionView], image =>
        {
            parts.Workspace.SetExportingPicture(false);
            if (image is null)
            {
                parts.Say(Texts.Line("editor.file.picture-not-drawn"));
                return;
            }

            var saved = image.SavePng(path);
            parts.Say(saved == Error.Ok
                ? Texts.Line("editor.file.picture-exported", ("width", image.GetWidth()), ("height", image.GetHeight()), ("level", level + 1), ("file", path))
                : Texts.Line("editor.file.picture-not-exported", ("error", saved)));
        });
    });
}
