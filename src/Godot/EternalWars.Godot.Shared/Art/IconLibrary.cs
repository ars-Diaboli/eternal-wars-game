using System.Globalization;
using EternalWars.Core.Domain.Settings;
using Godot;

namespace EternalWars.Godot.Shared.Art;

/// <summary>
/// Finds a UI icon's file by its name (ADR-421): the icons live in <c>res://shared/textures/ui/icons/&lt;scope&gt;/&lt;look&gt;/&lt;area&gt;/</c>
/// (<see cref="IconPlaces"/>), the cursors in <c>res://shared/textures/ui/cursors/&lt;look&gt;/</c>. An icon drawn both ways is taken in the
/// look of <see cref="Icons"/> (a cursor in that of <see cref="Cursors"/>), or in the other look while that one is still missing. Apps set the
/// two styles from the interface settings; changing one raises <see cref="StyleChanged"/>, so the icon loaders drop the pictures they keep.
/// </summary>
public static class IconLibrary
{
    public const string Root = "res://shared/textures/ui/icons/";
    public const string CursorRoot = "res://shared/textures/ui/cursors/";

    private static readonly Dictionary<(string Root, string Name, IconStyle Style), string> Found = [];
    private static IconStyle _icons;
    private static IconStyle _cursors;

    /// <summary>Raised when <see cref="Icons"/> or <see cref="Cursors"/> changes.</summary>
    public static event Action? StyleChanged;

    /// <summary>The icon finish, including beige for command icons (aluminium by default).</summary>
    public static IconStyle Icons
    {
        get => _icons;
        set => Change(ref _icons, value);
    }

    /// <summary>The look of the cursors (aluminium by default).</summary>
    public static IconStyle Cursors
    {
        get => _cursors;
        set => Change(ref _cursors, value);
    }

    /// <summary>The <c>res://</c> path of the icon named <paramref name="name"/> (its file name without <c>.png</c>), or null if no icon has it.</summary>
    public static string? Path(string name) => Path(name, _icons);

    /// <summary>The unshielded figure used on town and adventure banners (ADR-211).</summary>
    public static Texture2D? Charge(string? townType) =>
        townType is not null && Path($"charge_{townType}") is { } path && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;

    /// <summary>
    /// The <c>res://</c> path of the icon named <paramref name="name"/> in <paramref name="style"/>, whatever the setting (the hero screen's war machines
    /// in colour, ADR-461), or in the other look while that one is missing; null if no icon has the name.
    /// </summary>
    public static string? Path(string name, IconStyle style) =>
        IconPlaces.All.TryGetValue(name, out var place) ? Pick(Root, place, name, style) : null;

    /// <summary>The <c>res://</c> path of the cursor image named <paramref name="name"/> (<c>cursor_adv_move</c>) in the cursors' look.</summary>
    public static string CursorPath(string name) => Pick(CursorRoot, "{0}", name, _cursors);

    /// <summary>Beige commands use the aluminium source art. Fixed artwork retains its own folder.</summary>
    public static string Folder(IconStyle style) => style == IconStyle.Coloured ? "colour" : "alu";

    private static string Pick(string root, string place, string name, IconStyle style)
    {
        if (!place.Contains("{0}", StringComparison.Ordinal))
        {
            return $"{root}{place}/{name}.png";
        }

        if (Found.TryGetValue((root, name, style), out var path))
        {
            return path;
        }

        var wanted = File(root, place, name, style);
        path = ResourceLoader.Exists(wanted) ? wanted : File(root, place, name, style == IconStyle.Coloured ? IconStyle.Aluminium : IconStyle.Coloured);
        Found[(root, name, style)] = path;
        return path;
    }

    private static string File(string root, string place, string name, IconStyle style) =>
        $"{root}{string.Format(CultureInfo.InvariantCulture, place, Folder(style))}/{name}.png";

    private static void Change(ref IconStyle field, IconStyle value)
    {
        if (field == value)
        {
            return;
        }

        field = value;
        StyleChanged?.Invoke();
    }
}
