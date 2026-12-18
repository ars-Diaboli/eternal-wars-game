using Godot;

namespace EternalWars.Godot.UI.Editor.Shell;

/// <summary>
/// The editor's own settings file (EDIT-1, ADR-250), in the user data folder: the workspace's layout and the recent files. One object
/// holds the file for everything that keeps something in it; every change is written at once.
/// </summary>
public sealed class EditorSettingsFile
{
    public const string FileName = "editor-settings.cfg";

    private readonly ConfigFile _file = new();
    private readonly string? _path;
    private readonly Action<string, string> _write;

    /// <summary>Reads <paramref name="path"/>; null: the defaults, and nothing is kept.</summary>
    public EditorSettingsFile(string? path, Action<string, string> write)
    {
        _write = write;
        _path = path;
        if (path is not null && File.Exists(path) && _file.Load(path) != Error.Ok)
        {
            GD.PushWarning($"Could not read {path}: the editor's default settings are used.");
            _file.Clear();
        }
    }

    public Variant Get(string section, string key, Variant fallback) => _file.GetValue(section, key, fallback);

    public void Set(string section, string key, Variant value)
    {
        if (_file.HasSectionKey(section, key) && _file.GetValue(section, key).Equals(value))
        {
            return;
        }

        _file.SetValue(section, key, value);
        Save();
    }

    /// <summary>The keys <paramref name="section"/> holds; none when it is not there.</summary>
    public IReadOnlyList<string> Keys(string section) => _file.HasSection(section) ? _file.GetSectionKeys(section) : [];

    /// <summary><paramref name="section"/> holds <paramref name="values"/> and nothing else (none: the section goes).</summary>
    public void Replace(string section, IReadOnlyDictionary<string, Variant> values)
    {
        if (_file.HasSection(section))
        {
            _file.EraseSection(section);
        }

        foreach (var (key, value) in values)
        {
            _file.SetValue(section, key, value);
        }

        Save();
    }

    private void Save()
    {
        if (_path is null)
        {
            return;
        }

        try
        {
            _write(_path, _file.EncodeToText());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not keep the editor's settings in {_path}.");
        }
    }
}
