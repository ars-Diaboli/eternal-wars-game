using EternalWars.Core.Domain.Game;
using EternalWars.Core.Generation;
using EternalWars.Godot.UI.Editor.Shell;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// What the app does for the template editor: the template's files (<see cref="TemplateFileService"/>), the content tables maps are generated
/// with, opening a generated map (template, size, seed, map) in the map editor as a new map, and the user's zone presets (ADR-273; none kept
/// when left out).
/// </summary>
public sealed record TemplateEditorHost(
    TemplateFileService Files, ContentCatalogs Content, Action<MapTemplate, int, ulong, EditorMap> Open, IZonePresetFiles? Presets = null);

/// <summary>The user's zone presets (ADR-273), kept by the app (the editor's <c>user://template-presets/</c>).</summary>
public interface IZonePresetFiles
{
    /// <summary>The presets kept, by name; a file that cannot be read is left out.</summary>
    IReadOnlyList<ZonePreset> Load();

    /// <summary>Whether a preset of that name is kept (Save would replace it).</summary>
    bool Exists(string name);

    /// <summary>Keeps the preset, over one of the same name. Throws <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> when it cannot.</summary>
    void Save(ZonePreset preset);

    /// <summary>Forgets the preset of that name; false when there is none.</summary>
    bool Delete(string name);
}
