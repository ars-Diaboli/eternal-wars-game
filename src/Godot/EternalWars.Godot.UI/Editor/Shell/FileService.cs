using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor.Shell;

/// <summary>
/// What the <see cref="FileService"/> needs of the app: <paramref name="Open"/> shows a scenario as the map being edited and returns its
/// editing session; <paramref name="Say"/> tells the user something; <paramref name="Errors"/> gives the errors the Problems panel's last check
/// found, or null while the map is being checked (the save's message names them; the map is not validated again for it, ADR-540).
/// </summary>
public sealed record FileServiceHost(Func<GameState, MapEditorSession> Open, Action<string> Say, Func<int?>? Errors = null);

/// <summary>
/// The map files as the <see cref="FileService"/> uses them; the app implements it with the map format (the UI library does not read
/// or write formats itself). Reading and writing throw <see cref="IOException"/>, <see cref="UnauthorizedAccessException"/>,
/// <see cref="FormatException"/> or <see cref="NotSupportedException"/> when they cannot be done.
/// </summary>
public interface IMapFiles : IDocumentFiles<GameState> { }

/// <summary>
/// The map editor's files (EDIT-1, ADR-250): which file the map is, Open, Save and Save as with a file dialog (Godot's
/// <see cref="FileDialog"/>, the system's own where there is one; it asks itself before a file is overwritten), the recent files (kept in
/// the <see cref="EditorSettingsFile"/>), the window's title with an asterisk over unsaved work, the question before unsaved work is left
/// (another map, closing the window), the autosave every <see cref="AutosaveMinutes"/> while there is unsaved work, and the offer to
/// restore the newest autosave after a session that did not close. The files themselves are the app's <see cref="IMapFiles"/>. Every map the editor shows goes through
/// here, so the service always knows the map's session.
/// </summary>
public partial class FileService : DocumentFileService<GameState>
{
    private const string Section = "files";
    private static string AppTitle => Texts.Line("editor.file.app-title");

    private FileServiceHost _host = null!;
    private IMapFiles _maps = null!;
    private MapEditorSession _editor = null!;
    private Node? _session;

    /// <summary>What <see cref="SaveState"/> says while the map has no unsaved work.</summary>
    private string _clean = "";

    /// <summary>For the status bar: "Not saved", "No changes", "Saved 12:05", or "Unsaved changes".</summary>
    public string SaveState => _editor.IsDirty ? Texts.Line("editor.file.unsaved") : _clean;

    /// <summary>
    /// With <paramref name="systemDialogs"/> the system's file dialog is used where Godot offers one (scripted runs use Godot's own,
    /// which they can see).
    /// </summary>
    public void Bind(FileServiceHost host, EditorSettingsFile settings, IMapFiles maps, bool systemDialogs)
    {
        _host = host;
        _maps = maps;
        BindFiles(maps, Section, settings, host.Say, systemDialogs);
    }

    /// <summary>
    /// The editor starts: shows <paramref name="state"/> (the file at <paramref name="path"/>, or a new map), then offers the newest
    /// autosave when the last session did not close.
    /// </summary>
    public void Start(GameState state, string? path)
    {
        string? autosave = null;
        try
        {
            autosave = _maps.BeginSession();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"No autosave session: {e.Message}");
        }

        // Not marked safe while the autosave waits for an answer: a second crash, or Later and a proper close, still finds it.
        Show(state, path, path is null ? Texts.Line("editor.file.not-saved") : Texts.Line("editor.file.no-changes"), markSafe: autosave is null);
        if (path is not null)
        {
            Remember(path);
        }

        if (autosave is null)
        {
            return;
        }

        var made = _maps.AutosaveTime(autosave);
        Ask(Texts.Line("editor.file.restore-title"), Texts.Line("editor.file.restore-question", ("time", $"{made:g}")),
            new(Texts.Line("editor.file.restore"), () =>
            {
                _maps.OfferAnswered();
                Restore(autosave);
            }),
            new(Texts.Line("editor.file.discard"), MarkSafe),
            new(Texts.Line("editor.file.later"))); // the last answer is Escape's: it leaves the autosave to the next start
    }

    /// <summary>A new map (blank or generated) replaces the one being edited, after the question over unsaved work; then <paramref name="opened"/> runs.</summary>
    public void OpenNew(GameState state, Action? opened = null) => WhenSafe(() =>
    {
        Show(state, null, Texts.Line("editor.file.not-saved"));
        opened?.Invoke();
    });

    /// <summary>Closes the editor, after the question over unsaved work; <paramref name="ending"/> runs just before it closes.</summary>
    public void Quit(Action? ending = null) => WhenSafe(() =>
    {
        try
        {
            _maps.EndSession();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not end the autosave session: {e.Message}");
        }

        ending?.Invoke();
        GetTree().Quit();
    });

    /// <summary>
    /// Writes the map as it is to <paramref name="path"/> (the folder made when missing) without making it the map's file: the map's file and
    /// its save state stay as they are (the Test's copy, ADR-267).
    /// </summary>
    public void SaveCopy(string path)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))!);
        _maps.Save(_editor.Scenario, path);
    }

    /// <summary>The file dialog; <paramref name="picked"/> gets the chosen path (a map file's, whatever was typed).</summary>
    protected override void Pick(bool save, Action<string> picked) => ShowDialog(
        save ? Texts.Line("editor.file.save-title") : Texts.Line("editor.file.open-title"), save,
            $"*{_maps.Extension};{Texts.Line("editor.file.maps-filter")}", save ? MapTitle + _maps.Extension : null,
        path => picked(save ? WithExtension(path) : path));

    /// <summary>
    /// File → Export (ADR-266): a save dialog for a file of another kind, named after the map plus <paramref name="suffix"/> and
    /// <paramref name="extension"/> (".md", ".png"), beside the map's file (else in the maps folder); <paramref name="picked"/> gets the
    /// chosen path, with the extension added when it was typed without it. The dialog asks before it overwrites a file.
    /// </summary>
    public void PickExport(string title, string suffix, string extension, string kind, Action<string> picked)
    {
        ArgumentNullException.ThrowIfNull(picked);
        ShowDialog(title, save: true, $"*{extension};{kind}", MapTitle + suffix + extension,
            path => picked(path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? path : path + extension));
    }

    /// <summary>The map's file's name without its extension, else a file name made from the map's name.</summary>
    private string MapTitle => Path is null ? EditorFileDialog.SafeName(_editor.Scenario.Map.Name) : FileTitle(Path);

    protected override GameState Document => _editor.Scenario;
    protected override bool Dirty => _editor.IsDirty;
    protected override void Loaded(GameState document, string path) => Show(document, path, Texts.Line("editor.file.no-changes"));

    protected override void MarkSaved()
    {
        _clean = Texts.Line("editor.file.saved-at", ("time", $"{DateTime.Now:HH:mm}"));
        _editor.MarkSaved();
    }

    protected override void ReportSaved(string path)
    {
        // The Problems panel's last check is of this map as saved (a save changes nothing). While a check runs its count is not known yet: the
        // message says so, and the status bar gives the count when the check lands.
        _host.Say(_host.Errors is not { } errorsOf ? Texts.Line("editor.file.saved", ("file", path)) : errorsOf() switch
        {
            null => Texts.Line("editor.file.saved-checking", ("file", path)),
            0 => Texts.Line("editor.file.saved", ("file", path)),
            { } errors => Texts.Plural("editor.file.saved-errors", errors, ("file", path)),
        });
        Notify();
    }

    private void Restore(string autosave)
    {
        try
        {
            var state = _maps.Load(autosave);
            Show(state, null, Texts.Line("editor.file.not-saved"), unsaved: true);
            _host.Say(Texts.Line("editor.file.restored", ("file", autosave)));
        }
        catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _host.Say(Texts.Line("editor.file.cannot-restore", ("file", autosave), ("error", e.Message)));
        }
    }

    /// <summary>
    /// Shows <paramref name="state"/> as the map being edited. <paramref name="unsaved"/>: the map is unsaved work as it is (a restored
    /// autosave); otherwise nothing unsaved is left behind, so older autosaves are no longer offered (unless <paramref name="markSafe"/> is
    /// false: one waits to be offered).
    /// </summary>
    private void Show(GameState state, string? path, string clean, bool unsaved = false, bool markSafe = true)
    {
        Path = path;
        _clean = clean;
        _session?.QueueFree();
        _editor = _host.Open(state);
        if (unsaved)
        {
            _editor.MarkUnsaved();
        }
        else if (markSafe)
        {
            MarkSafe();
        }

        // On a node of the session's own: this service stays in the tree and would keep every old session alive.
        _session = new Node { Name = "Session" };
        AddChild(_session);
        _session.SubscribeWhileInTree<UnsavedWorkChanged>(_editor.Events, _ => Notify());
        _session.SubscribeWhileInTree<UndoHistoryChanged>(_editor.Events, _ =>
        {
            NeedsAutosave = true;
            if (Path is null)
            {
                Notify(); // a map without a file is titled by its name, which an edit may have changed
            }
        });
        NeedsAutosave = unsaved;
        Notify();
    }

    private void Notify()
    {
        GetWindow().Title = $"{(_editor.IsDirty ? "*" : "")}{DisplayName} - {AppTitle}";
        NotifyChanged();
    }

    /// <summary>The map as the title and the questions name it: its file without the folder and the extension, or its own name.</summary>
    protected override string DisplayName =>
        Path is not null ? FileTitle(Path) : _editor.Scenario.Map.Name is { Length: > 0 } name ? name : Texts.Line("editor.file.untitled");

}
