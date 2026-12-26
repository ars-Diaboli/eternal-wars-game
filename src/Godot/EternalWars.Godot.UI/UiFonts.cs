using Godot;

namespace EternalWars.Godot.UI;

/// <summary>The two font pairings the town screen plan's step 1 proposes (ADR-294): a heading face and a body face, both under the OFL.</summary>
public enum FontPairing
{
    /// <summary>Cinzel headings (Roman capitals, a carved look) over Alegreya Sans (a humanist sans with calligraphic roots).</summary>
    CinzelAlegreya,

    /// <summary>Marcellus SC headings (flared small capitals) over Fira Sans (a plain, very legible sans).</summary>
    MarcellusFira,
}

/// <summary>
/// The game's fonts (ADR-294) in <c>res://shared/fonts/</c> (CREDITS.md there): <see cref="UiTheme"/> sets the body face as the default font and
/// the heading face on the heading and title labels (<see cref="UiTheme.HeadingLabel"/>, <see cref="UiTheme.TitleLabel"/>). Body text is at
/// least <see cref="BodySize"/> pixels at 1080p. A missing file leaves Godot's own font, so a clone without the fonts still runs. The map editor
/// keeps Godot's font in its compact variant (ADR-250): a tool's dense panels. The sizes below are the one scale every font size in the UI
/// comes from (ADR-459), from the editor's small print to the main menu's title; a test keeps literal sizes out of the panels.
/// </summary>
public static class UiFonts
{
    /// <summary>The editor's small print: the side bars' captions, the template graph's connection labels and zone lines.</summary>
    public const int TinySize = 11;

    /// <summary>A small figure or caption: a stack's count on the hero hover card, a seed's line, the template graph's hint, the 2D board's labels.</summary>
    public const int SmallSize = 12;

    /// <summary>A zone card's title in the template graph.</summary>
    public const int CaptionSize = 13;

    /// <summary>The compact variant's body text (the map editor, ADR-250; Godot's own is 16).</summary>
    public const int CompactBodySize = 14;

    /// <summary>The body text's size: no game text is smaller at 1080p.</summary>
    public const int BodySize = 16;

    /// <summary>A name on the battle's plates: a side's hero, the stack under the pointer.</summary>
    public const int PlateNameSize = 17;

    /// <summary>A name or figure that stands out on a card or bar: a hero's or object's name, a stack's count, the round, the turn clock.</summary>
    public const int EmphasisSize = 18;

    /// <summary>Resource totals, hiring prices and quick recruitment counts.</summary>
    public const int AmountSize = 19;

    /// <summary>A small window's title (information, combat settings, the battle's spell book) and the turn banner's text.</summary>
    public const int PanelTitleSize = 20;

    /// <summary>A symbol on a button: the exchange screen's arrows.</summary>
    public const int ButtonGlyphSize = 20;

    /// <summary>A section's heading in a window, and the title of a smaller window (auto-combat, pause, the hero screen's name).</summary>
    public const int HeadingSize = 22;

    /// <summary>A building tile's state mark.</summary>
    public const int TileMarkSize = 24;

    /// <summary>
    /// A window's or a screen's title, and every heading of a screen's size (ADR-470): the new-game screen's, the battle result's, the chosen item's
    /// name shown large beside a list (a campaign's).
    /// </summary>
    public const int TitleSize = 26;

    /// <summary>The title of the game's end (victory or defeat).</summary>
    public const int ResultTitleSize = 32;

    /// <summary>The game's name on the main menu.</summary>
    public const int MenuTitleSize = 40;

    /// <summary>The cross over a hall tile closed for good.</summary>
    public const int TileCrossSize = 96;

    private const string Folder = "res://shared/fonts/";

    /// <summary>The pairing in use; the game's <c>--fonts=b</c> shows the second one for the owner's choice.</summary>
    public static FontPairing Pairing { get; set; } = FontPairing.CinzelAlegreya;

    /// <summary>The body face of <see cref="Pairing"/>, or null when its file is missing.</summary>
    public static Font? Body => Load(Pairing == FontPairing.CinzelAlegreya ? "AlegreyaSans-Regular.ttf" : "FiraSans-Regular.ttf");

    /// <summary>The body face's bold, for a figure that must stand out (a stack's count).</summary>
    public static Font? BodyBold => Load(BoldFile);

    private static string BoldFile => Pairing == FontPairing.CinzelAlegreya ? "AlegreyaSans-Bold.ttf" : "FiraSans-SemiBold.ttf";

    /// <summary>
    /// The heading face of <see cref="Pairing"/> (Cinzel at a semibold weight), or null when its file is missing. Neither heading face has Cyrillic
    /// letters: those come from the body face's bold (ADR-773).
    /// </summary>
    public static Font? Heading
    {
        get
        {
            if (Pairing == FontPairing.MarcellusFira)
            {
                return Load("MarcellusSC-Regular.ttf", BoldFile);
            }

            if (Load("Cinzel-Variable.ttf", BoldFile) is not { } cinzel)
            {
                return null;
            }

            var weight = TextServerManager.GetPrimaryInterface().NameToTag("wght");
            return new FontVariation { BaseFont = cinzel, VariationOpentype = new global::Godot.Collections.Dictionary { { weight, 600 } } };
        }
    }

    private static readonly Dictionary<string, Font?> Cache = [];

    /// <summary>The face of <paramref name="file"/>; a letter it lacks comes from <paramref name="next"/>, where that is given.</summary>
    private static Font? Load(string file, string? next = null)
    {
        if (Cache.TryGetValue(file, out var cached))
        {
            return cached;
        }

        var path = Folder + file;
        var font = ResourceLoader.Exists(path) ? GD.Load<FontFile>(path) : null;
        if (font is not null)
        {
            // Symbols the faces lack (✓ ✗ ⚠ ◄ ►) come from Godot's own font, then the system's.
            font.Fallbacks = next is not null && Load(next) is { } other ? [other, ThemeDB.FallbackFont] : [ThemeDB.FallbackFont];
        }

        Cache[file] = font;
        return font;
    }
}
