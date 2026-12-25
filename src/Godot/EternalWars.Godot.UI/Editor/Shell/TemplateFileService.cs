using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Generation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor.Shell;

/// <summary>
/// The template files as the <see cref="TemplateFileService"/> uses them; the app implements it with the template format (the UI library does
/// not read or write formats itself). Reading and writing throw <see cref="IOException"/>, <see cref="UnauthorizedAccessException"/>,
/// <see cref="FormatException"/> or <see cref="NotSupportedException"/> when they cannot be done.
/// </summary>
public interface ITemplateFiles : IDocumentFiles<MapTemplate>
{
    /// <summary>The templates the game ships: opened read-only, saved as a copy.</summary>
    IReadOnlyList<MapTemplate> Shipped { get; }
}

/// <summary>
/// The template editor's files (ADR-250), as the <see cref="FileService"/> does them for maps: which file the template is,
/// New, Open, Save and Save as with the file dialog, the recent files (kept in the <see cref="EditorSettingsFile"/>), the unsaved marker
/// (<see cref="Title"/>), the question before unsaved work is left (another template, closing the editor), the autosave every
/// <see cref="AutosaveMinutes"/> while there is unsaved work, and the offer to restore the newest autosave after a session that did not
/// close (<see cref="OfferRestore"/>: at start when the map asks nothing, else when the Template tab first shows; quitting first offers it too). A shipped template opens read-only: it has no file, and Save
/// asks where to save a copy. Every template the editor shows goes through here; the session (<see cref="TemplateEditorSession"/>) is one
/// for the editor's life.
/// </summary>
public partial class TemplateFileService : DocumentFileService<MapTemplate>
{
    private const string Section = "template-files";
    private TemplateEditorSession _session = null!;
    private ITemplateFiles _files = null!;
    private Action<string> _say = null!;

    /// <summary>The autosave the last session left, to offer once (<see cref="OfferRestore"/>).</summary>
    private string? _recoverable;

    /// <summary>The template is a shipped one: Save makes a copy in the user's folder.</summary>
    public bool IsShipped { get; private set; }

    /// <summary>The templates the game ships (<see cref="OpenShipped"/>).</summary>
    public IReadOnlyList<MapTemplate> Shipped => _files.Shipped;

    /// <summary>The template as the tab and the editor name it: its file without the extension, or its own name; an asterisk over unsaved work.</summary>
    public string Title => $"{(_session.IsDirty ? "*" : "")}{DisplayName}{(IsShipped ? " " + Texts.Line("editor.template-file.shipped") : "")}";


    /// <summary>Another template was put in the editor (new, opened, restored): the views start on it afresh.</summary>
    public event Action? Opened;

    /// <summary>
    /// Starts the editor's template session on <paramref name="session"/>'s template (a new one). With <paramref name="systemDialogs"/> the
    /// system's file dialog is used where Godot offers one.
    /// </summary>
    public void Bind(TemplateEditorSession session, ITemplateFiles files, EditorSettingsFile settings, Action<string> say, bool systemDialogs)
    {
        _session = session;
        _files = files;
        _say = say;
        BindFiles(files, Section, settings, say, systemDialogs);
        this.SubscribeWhileInTree<UnsavedWorkChanged>(session.Events, _ => NotifyChanged());
        this.SubscribeWhileInTree<UndoHistoryChanged>(session.Events, _ =>
        {
            NeedsAutosave = true;
            if (Path is null)
            {
                NotifyChanged(); // a template without a file is titled by its name, which a step may have changed
            }
        });
        try
        {
            _recoverable = files.BeginSession();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"No template autosave session: {e.Message}");
        }

        // Not marked safe while an autosave waits to be offered: a second crash before the offer still finds it.
        Show(session.Template, null, shipped: false, markSafe: _recoverable is null);
    }

    /// <summary>A template autosave from a session that did not close waits to be offered (<see cref="OfferRestore"/>).</summary>
    public bool HasRestoreOffer => _recoverable is not null;

    /// <summary>When the last session left an autosave: asks once whether to restore it (the Template tab shows it the first time).</summary>
    public void OfferRestore()
    {
        if (_recoverable is not { } autosave || IsBusy)
        {
            return;
        }

        _recoverable = null;
        WhenSafe(() => Ask(Texts.Line("editor.template-file.restore-title"),
            Texts.Line("editor.template-file.restore-question", ("time", $"{_files.AutosaveTime(autosave):g}")),
            new(Texts.Line("editor.file.restore"), () =>
            {
                _files.OfferAnswered();
                Restore(autosave);
            }),
            new(Texts.Line("editor.file.discard"), MarkSafe),
            new(Texts.Line("editor.file.later")))); // the last answer is Escape's: it leaves the autosave to the next start
    }

    /// <summary>A new template (<see cref="TemplateEditorSession.Blank"/>), after the question over unsaved work.</summary>
    public void New() => WhenSafe(() =>
    {
        Show(TemplateEditorSession.Blank(), null, shipped: false);
        _say(Texts.Line("editor.template-file.new"));
    });

    /// <summary>Opens a shipped template read-only, after the question over unsaved work.</summary>
    public void OpenShipped(MapTemplate template) => WhenSafe(() =>
    {
        Show(template, null, shipped: true);
        _say(Texts.Line("editor.template-file.opened-shipped", ("template", template.Name)));
    });

    /// <summary>The editor closes properly: the next start offers no template autosave.</summary>
    public void EndSession()
    {
        try
        {
            _files.EndSession();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not end the template autosave session: {e.Message}");
        }
    }

    protected override void Pick(bool save, Action<string> picked)
    {
        var file = save ? (Path is null ? EditorFileDialog.SafeName(_session.Template.Name) : FileTitle(Path)) + _files.Extension : null;
        ShowDialog(save ? Texts.Line("editor.template-file.save-title")
            : Texts.Line("editor.template-file.open-title"), save, $"*{_files.Extension};{Texts.Line("editor.template-file.filter")}", file,
            path => picked(save ? WithExtension(path) : path));
    }

    protected override MapTemplate Document => _session.Template;
    protected override bool Dirty => _session.IsDirty;
    protected override void FinishStep() => _session.EndStep();
    protected override void Loaded(MapTemplate document, string path) => Show(document, path, shipped: false);

    protected override void MarkSaved()
    {
        IsShipped = false;
        _session.MarkSaved();
    }

    protected override void ReportSaved(string path)
    {
        var errors = _session.Issues.Count(i => i.Severity == IssueSeverity.Error);
        _say(errors == 0 ? Texts.Line("editor.file.saved", ("file", path)) : Texts.Plural("editor.template-file.saved-errors", errors, ("file", path)));
    }

    private void Restore(string autosave)
    {
        try
        {
            Show(_files.Load(autosave), null, shipped: false, unsaved: true);
            _say(Texts.Line("editor.template-file.restored", ("file", autosave)));
        }
        catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _say(Texts.Line("editor.file.cannot-restore", ("file", autosave), ("error", e.Message)));
        }
    }

    /// <summary>
    /// Shows <paramref name="template"/> as the one being edited, its zones placed in the graph. <paramref name="unsaved"/>: it is unsaved work as
    /// it is (a restored autosave); otherwise nothing unsaved is left behind, so older autosaves are no longer offered.
    /// </summary>
    private void Show(MapTemplate template, string? path, bool shipped, bool unsaved = false, bool markSafe = true)
    {
        Path = path;
        IsShipped = shipped;
        _session.Load(template, arrange: true);
        if (unsaved)
        {
            _session.MarkUnsaved();
        }
        else if (markSafe)
        {
            MarkSafe();
        }

        NeedsAutosave = unsaved;
        Opened?.Invoke();
        NotifyChanged();
    }

    /// <summary>The template as the questions name it: its file without the folder and the extension, or its own name.</summary>
    protected override string DisplayName =>
        Path is not null ? FileTitle(Path) : _session.Template.Name is { Length: > 0 } name ? name : Texts.Line("editor.file.untitled");

}
