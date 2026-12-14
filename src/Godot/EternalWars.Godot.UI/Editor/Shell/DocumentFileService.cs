using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Editor.Shell;

/// <summary>Format adapter. Autosave snapshots on the main thread and returns a background writer.</summary>
public interface IDocumentFiles<T>
{
    /// <summary>A document file's extension, with its dot.</summary>
    string Extension { get; }

    /// <summary>Where the file dialogs start.</summary>
    string Folder { get; }

    T Load(string path);

    void Save(T document, string path);

    /// <summary>Starts the editor's session; returns the autosave to offer when the last session did not close, else null.</summary>
    string? BeginSession();

    /// <summary>Nothing unsaved is left behind from before now: autosaves made until now are not offered any more.</summary>
    void MarkSafe();

    /// <summary>The autosave offered at the start was restored: a proper close no longer keeps the offer.</summary>
    void OfferAnswered();

    /// <summary>The editor closes properly.</summary>
    void EndSession();

    /// <summary>Copies <paramref name="document"/> now; the work returned writes the copy as an autosave and may run on a task.</summary>
    Action Autosave(T document);

    /// <summary>When the autosave at <paramref name="path"/> was made, in local time.</summary>
    DateTime AutosaveTime(string path);
}

/// <summary>Shared file lifecycle for the map and template editors. The host owns session transitions.</summary>
public abstract partial class DocumentFileService<T> : Node
{
    private IDocumentFiles<T> _files = null!;
    private string _section = null!;
    private Action<string> _say = null!;
    private const string RecentKey = "recent";
    private readonly CanvasLayer _layer = new() { Name = "Questions", Layer = 50 };
    private readonly global::Godot.Timer _autosave = new() { Name = "Autosave", WaitTime = 120, Autostart = true };
    private EditorSettingsFile _settings = null!;
    private bool _systemDialogs;
    private FileDialog? _dialog;

    protected abstract T Document { get; }
    protected abstract bool Dirty { get; }
    protected abstract string DisplayName { get; }
    protected abstract void Pick(bool save, Action<string> picked);
    protected abstract void Loaded(T document, string path);
    protected abstract void MarkSaved();
    protected abstract void ReportSaved(string path);
    protected virtual void FinishStep() { }

    protected bool NeedsAutosave { get; set; }
    public string? Path { get; protected set; }
    /// <summary>The recent files, the newest first.</summary>
    public IReadOnlyList<string> Recent { get; private set; } = [];

    /// <summary>The minutes between two autosaves (the user's preference). Setting it starts the wait anew.</summary>
    public int AutosaveMinutes
    {
        get => (int)Math.Round(_autosave.WaitTime / 60);
        set
        {
            if (value == AutosaveMinutes)
            {
                return;
            }

            _autosave.WaitTime = value * 60.0;
            if (_autosave.IsInsideTree())
            {
                _autosave.Start();
            }
        }
    }

    /// <summary>A question or a file dialog is open: the editor takes no other input.</summary>
    public bool IsBusy => _layer.GetChildCount() > 0 || _dialog is not null;

    /// <summary>The document's file, its save state or the recent files changed.</summary>
    public event Action? Changed;

    protected void NotifyChanged() => Changed?.Invoke();

    protected void BindFiles(IDocumentFiles<T> files, string section, EditorSettingsFile settings, Action<string> say, bool systemDialogs)
    {
        _files = files;
        _section = section;
        _say = say;
        _settings = settings;
        _systemDialogs = systemDialogs;
        Recent = [.. settings.Get(_section, RecentKey, Array.Empty<string>()).AsStringArray()];
        AddChild(_layer);
        AddChild(_autosave);
        _autosave.Timeout += Autosave;
    }

    public void Open() => WhenSafe(() => Pick(save: false, Load));

    /// <summary>Opens a file by its path (a recent one), after the question over unsaved work.</summary>
    public void Open(string path) => WhenSafe(() => Load(path));

    /// <summary>Save: to the document's file; a document without one asks for it (<see cref="SaveAs"/>). <paramref name="then"/> runs once it is saved.</summary>
    public void Save(Action? then = null)
    {
        if (Path is null)
        {
            SaveAs(then);
        }
        else if (Write(Path))
        {
            then?.Invoke();
        }
    }

    /// <summary>Save as: the file dialog, which asks before it overwrites a file; the document is that file from then on.</summary>
    public void SaveAs(Action? then = null) => Pick(save: true, path =>
    {
        if (Write(path))
        {
            then?.Invoke();
        }
    });

    public void WhenSafe(Action then)
    {
        ArgumentNullException.ThrowIfNull(then);
        if (IsBusy)
        {
            return; // one question at a time
        }

        FinishStep(); // a drag still open is unsaved work too
        if (!Dirty)
        {
            then();
            return;
        }

        Ask(Texts.Line("document.unsaved"), Texts.Line("document.changes", ("name", DisplayName)),
            new(Texts.Line("document.save"), () => Save(then)),
            new(Texts.Line("document.discard"), then),
            new(Texts.Line("document.cancel")));
    }

    protected void Ask(string title, string text, params QuestionAnswer[] answers)
    {
        var box = new QuestionBox { Name = "Question" };
        _layer.AddChild(box);
        box.Bind(title, text, answers);
    }

    protected void ShowDialog(string title, bool save, string filter, string? file, Action<string> picked)
    {
        if (IsBusy)
        {
            return;
        }

        var folder = Path is null ? _files.Folder : System.IO.Path.GetDirectoryName(Path)!;
        _dialog = EditorFileDialog.Open(this, title, save, filter, file, folder, _files.Folder, _systemDialogs, picked, () => _dialog = null);
    }

    private void Load(string path)
    {
        T state;
        try
        {
            state = _files.Load(path);
        }
        catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            if (!File.Exists(path))
            {
                SetRecent(RecentFiles.Without(Recent, path));
                Changed?.Invoke();
            }

            _say(Texts.Line("document.open-failed", ("path", path), ("error", e.Message)));
            return;
        }

        Loaded(state, path);
        Remember(path);
        _say(Texts.Line("document.opened", ("path", path)));
    }

    private bool Write(string path)
    {
        try
        {
            _files.Save(Document, path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or NotSupportedException)
        {
            _say(Texts.Line("document.save-failed", ("path", path), ("error", e.Message)));
            return false;
        }

        Path = path;
        MarkSaved();
        MarkSafe();
        Remember(path);
        ReportSaved(path);
        return true;
    }

    private void Autosave()
    {
        if (!Dirty || !NeedsAutosave)
        {
            return;
        }

        Action write;
        try
        {
            write = _files.Autosave(Document);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or NotSupportedException)
        {
            _say(Texts.Line("document.autosave-failed", ("error", e.Message)));
            return;
        }

        NeedsAutosave = false;
        var now = DateTime.Now;
        Task.Run(() =>
        {
            string? failure = null;
            try
            {
                write();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or NotSupportedException)
            {
                failure = e.Message;
            }

            Callable.From(() =>
            {
                if (IsInstanceValid(this))
                {
                    _say(failure is null
                        ? Texts.Line("document.autosaved", ("time", $"{now:HH:mm}"))
                        : Texts.Line("document.autosave-failed", ("error", failure)));
                }
            }).CallDeferred();
        });
    }

    protected void MarkSafe()
    {
        try
        {
            _files.MarkSafe();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not write the autosave session marker: {e.Message}");
        }
    }

    protected void Remember(string path)
    {
        SetRecent(RecentFiles.With(Recent, System.IO.Path.GetFullPath(path)));
        Changed?.Invoke();
    }

    private void SetRecent(IReadOnlyList<string> recent)
    {
        Recent = recent;
        _settings.Set(_section, RecentKey, recent.ToArray());
    }

    protected string FileTitle(string path)
    {
        var name = System.IO.Path.GetFileName(path);
        return name.EndsWith(_files.Extension, StringComparison.OrdinalIgnoreCase) ? name[..^_files.Extension.Length] : name;
    }

    /// <summary>A document file's path with the document extension once (<see cref="RecentFiles.WithExtension"/>).</summary>
    protected string WithExtension(string path) => RecentFiles.SavePath(path, _files.Extension, File.Exists);
}
