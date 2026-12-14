namespace EternalWars.Core.Data;

/// <summary>
/// Paths built from text a player did not write (ADR-526): a name read from a map, a campaign, a save, the ranking or a LAN peer names a file
/// only inside a folder the game chose. A name that is not a plain file name (a UNC or drive-rooted path, <c>..</c>, a slash of either kind, a
/// stream <c>a.json:x</c>, a device such as <c>CON</c>, a trailing dot or space Windows would drop) names nothing, so Windows never opens a
/// server's share (and sends the user's credential hash to it) or a file outside the folder.
/// </summary>
public static class SafePath
{
    /// <summary>The longest file name the game opens: the most most file systems take in one name.</summary>
    public const int MaxNameLength = 255;

    /// <summary>The names Windows takes for a device whatever the extension and the case (<c>nul.json</c> is <c>NUL</c> on older Windows).</summary>
    private static readonly HashSet<string> Devices = new(
        ["CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$", "CLOCK$",
         .. Enumerable.Range(0, 10).SelectMany(n => new[] { $"COM{n}", $"LPT{n}" }),
         .. new[] { "¹", "²", "³" }.SelectMany(n => new[] { $"COM{n}", $"LPT{n}" })],
        StringComparer.OrdinalIgnoreCase);

    /// <summary>The characters no file name the game opens holds, on any system: separators, the stream colon, wildcards and controls.</summary>
    private static readonly char[] Forbidden = ['/', '\\', ':', '*', '?', '"', '<', '>', '|', .. Enumerable.Range(0, 32).Select(c => (char)c)];

    /// <summary>Whether <paramref name="name"/> is a plain file name (<see cref="SafePath"/>): one that names a file in whatever folder it is put.</summary>
    public static bool IsFileName(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Length <= MaxNameLength
        && name.IndexOfAny(Forbidden) < 0
        && name is not ("." or "..")
        && !name.EndsWith('.') && !name.EndsWith(' ') && !name.StartsWith(' ')
        && !IsDevice(name);

    internal static bool IsDevice(string name) => Devices.Contains(name.Split('.')[0].TrimEnd());

    internal static string CleanName(string name) => new(name.Select(c => Forbidden.Contains(c) ? '_' : c).ToArray());

    /// <summary>The full path of the file <paramref name="name"/> in <paramref name="folder"/>; null when the name is not a plain file name.</summary>
    public static string? Child(string folder, string? name)
    {
        ArgumentNullException.ThrowIfNull(folder);
        if (!IsFileName(name))
        {
            return null;
        }

        var root = Path.GetFullPath(folder);
        var path = Path.GetFullPath(Path.Combine(root, name!));
        return string.Equals(Path.GetDirectoryName(path), Path.TrimEndingDirectorySeparator(root), StringComparison.Ordinal) ? path : null;
    }

    /// <summary>
    /// <paramref name="path"/> as the file of that name directly in one of <paramref name="folders"/> (the first it lies in, folders compared
    /// without regard to case or the kind of slash); null when it lies in none of them or its name is not a plain file name.
    /// </summary>
    public static string? In(string? path, IEnumerable<string> folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        if (string.IsNullOrWhiteSpace(path) || path.Contains('\0', StringComparison.Ordinal))
        {
            return null;
        }

        var name = Path.GetFileName(path);
        var parent = Path.GetDirectoryName(path);
        if (parent is null || !Path.IsPathFullyQualified(path) || !IsFileName(name))
        {
            return null;
        }

        var directory = Normal(parent);
        return folders.Where(f => string.Equals(Normal(f), directory, StringComparison.OrdinalIgnoreCase)).Select(f => Child(f, name)).FirstOrDefault(p => p is not null);
    }

    private static string Normal(string folder) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)).Replace('\\', '/');
}
