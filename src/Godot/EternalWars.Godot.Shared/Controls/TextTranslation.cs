using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Controls;

/// <summary>
/// The bridge from the text tables (<see cref="Texts"/>, ADR-496) to Godot's <see cref="TranslationServer"/>: one <see cref="Translation"/>
/// whose messages are the keys and the chosen language's lines, so a control given a key (<c>Texts.Key("menu.new-game")</c>) as its text,
/// tooltip, tab title, item or placeholder shows the line, and redraws when the language changes. The engine's locale stays <c>en</c>; the
/// language is ours (the pseudo-language included), and text that is no key passes through untouched. A designer's tables
/// (<c>--texts=&lt;folder&gt;</c>, a <c>&lt;language&gt;.csv</c> each) are put over the built-in ones.
/// </summary>
public static class TextTranslation
{
    private static Translation? _current;
    private static bool _overridesRead;

    /// <summary>Another language is in use.</summary>
    private static event Action? Changed;

    /// <summary>
    /// Uses <paramref name="language"/> (English when it has no table): for <see cref="Texts"/> and the controls; the open screens' keyed
    /// texts redraw at once (lines already made with <see cref="Texts.Line"/> change when their screen is next shown, or at once where
    /// <see cref="Rewritten"/> or <see cref="WhenLanguageChanges"/> sees to it).
    /// </summary>
    public static void Use(string language, SceneTree? tree = null)
    {
        ReadOverrides();
        var catalog = Texts.Catalog;
        Texts.Language = catalog.Languages.Contains(language, StringComparer.OrdinalIgnoreCase) ? language : TextCatalog.English;
        var translation = new Translation { Locale = TextCatalog.English };
        foreach (var key in catalog.Table(TextCatalog.English).Keys)
        {
            translation.AddMessage(key, catalog.Line(Texts.Language, key, null, []));
        }

        if (_current is not null)
        {
            TranslationServer.RemoveTranslation(_current);
        }

        TranslationServer.AddTranslation(translation);
        TranslationServer.SetLocale(TextCatalog.English);
        _current = translation;
        tree?.Root.PropagateNotification((int)Node.NotificationTranslationChanged);
        Changed?.Invoke();
    }

    /// <summary>
    /// Writes a text of <paramref name="node"/> that is more than one key ("Wait [W]") with <paramref name="write"/>: now, and while the node is
    /// in the tree again whenever the language changes. For a control that stays while screens come and go; the engine does the same for a text
    /// that is a key and nothing else.
    /// </summary>
    public static T Rewritten<T>(this T node, Action<T> write) where T : Node
    {
        ArgumentNullException.ThrowIfNull(write);
        void Write() => write(node);
        Write();
        node.WhileInTree(
            () =>
            {
                Write(); // the language may have changed while it was out of the tree
                Changed += Write;
            },
            () => Changed -= Write);
        return node;
    }

    /// <summary>
    /// Runs <paramref name="act"/> whenever the language changes, while <paramref name="node"/> is in the tree: for a view that stays on screen and
    /// has lines that are not all keys. A window's lines change when it is opened again.
    /// </summary>
    public static void WhenLanguageChanges(this Node node, Action act) => node.WhileInTree(() => Changed += act, () => Changed -= act);

    /// <summary>The languages to offer: their tags and own names ("English", "Deutsch"), the pseudo-language last.</summary>
    public static IReadOnlyList<(string Language, string Name)> Offered =>
    [
        .. Texts.Catalog.Languages.Select(l => (l, l == TextCatalog.Pseudo ? Texts.Line("language.pseudo") : Texts.NameOf(l))),
    ];

    private static void ReadOverrides()
    {
        if (_overridesRead || LaunchArguments.TextsPath is not { } folder)
        {
            _overridesRead = true;
            return;
        }

        _overridesRead = true;
        try
        {
            var tables = Directory.GetFiles(folder, "*.csv")
                .Select(path => TextTable.Parse(File.ReadAllText(path), Path.GetFileNameWithoutExtension(path)))
                .ToList();
            Texts.Catalog = TextCatalog.BuiltIn.With(tables);
            GD.Print($"Texts: {string.Join(", ", tables.Select(t => $"{t.Language} ({t.Count} lines)"))} from {folder}");
        }
        catch (Exception e) when (e is IOException or FormatException or UnauthorizedAccessException)
        {
            GD.PushError($"Texts from {folder}: {e.Message}; the built-in tables are used.");
        }
    }
}
