using Godot;

namespace EternalWars.Godot.UI.Books;

/// <summary>
/// The spell book's look (ADR-493): its inks and metals, and its painted pieces from spellbook-prompts.md in
/// <c>res://shared/textures/ui/spellbook/</c> (<c>ui_spellbook_&lt;id&gt;.png</c>). Each piece is null while its file is missing and the book
/// draws its own in code: the leather and the pages in the book's shader, the rest with shapes. The book is the same in high contrast: its dark
/// ink on light parchment already reads strongly.
/// </summary>
internal static class SpellBookArt
{
    private const string Folder = "res://shared/textures/ui/spellbook/";

    private static readonly Dictionary<string, Texture2D?> Loaded = [];

    /// <summary>Iron-gall ink: the names and headings.</summary>
    public static readonly Color Ink = new(0.22f, 0.13f, 0.07f);

    /// <summary>Faded ink: the small lines, the page numbers.</summary>
    public static readonly Color InkFaded = new(0.40f, 0.30f, 0.20f);

    /// <summary>Red ink (a rubric): a reason a spell cannot be cast, a refusal.</summary>
    public static readonly Color InkRed = new(0.58f, 0.12f, 0.07f);

    /// <summary>A name under the pointer: a deeper, warmer ink.</summary>
    public static readonly Color InkLit = new(0.45f, 0.13f, 0.04f);

    /// <summary>Gold leaf: the icons' rims, the plaque's lettering, the tabs' titles.</summary>
    public static readonly Color Gold = new(0.86f, 0.68f, 0.34f);

    public static readonly Color GoldDark = new(0.48f, 0.34f, 0.15f);

    /// <summary>The leather of the tabs and the plaque.</summary>
    public static readonly Color Leather = new(0.26f, 0.09f, 0.06f);

    public static readonly Color LeatherLight = new(0.42f, 0.17f, 0.10f);

    /// <summary>The back of a page, shown by a curled corner.</summary>
    public static readonly Color PageBack = new(0.86f, 0.77f, 0.58f);

    /// <summary>The wax of the seal that closes the book.</summary>
    public static readonly Color Wax = new(0.55f, 0.08f, 0.06f);

    /// <summary>The bookmark of every chapter of a volume together.</summary>
    public static readonly Color AllChapters = new(0.46f, 0.16f, 0.14f);

    /// <summary>The leather of the cover (the shader's ground; a painted leather replaces it).</summary>
    public static Texture2D? LeatherTexture => Get("leather");

    /// <summary>One page of parchment, the left; the right is it mirrored.</summary>
    public static Texture2D? Page => Get("page");

    /// <summary>The cover's top-left brass corner; the others are it mirrored.</summary>
    public static Texture2D? Corner => Get("corner");

    /// <summary>A bookmark's silk ribbon, pale, coloured by its chapter; its notched end at the right.</summary>
    public static Texture2D? Ribbon => Get("ribbon");

    /// <summary>The gilded ring a spell's picture sits in.</summary>
    public static Texture2D? Medallion => Get("medallion");

    /// <summary>The flourish under a page's heading.</summary>
    public static Texture2D? Flourish => Get("flourish");

    /// <summary>The wax seal that closes the book.</summary>
    public static Texture2D? Seal => Get("seal");

    /// <summary>The brass-framed leather plaque with the mana, stretched to its size.</summary>
    public static Texture2D? Plaque => Get("plaque");

    /// <summary>A page's lifted corner (the bottom right; the left is it mirrored).</summary>
    public static Texture2D? PageCurl => Get("page-curl");

    /// <summary>A volume's leather tab on the top edge (nine-slice).</summary>
    public static Texture2D? Tab => Get("tab");

    /// <summary>The gilded roundel a spell's rank II or III sits on, at its frame's corner.</summary>
    public static Texture2D? RankBadge => Get("rank");

    /// <summary>The mana crystal on the plaque.</summary>
    public static Texture2D? ManaCrystal => Get("mana");

    /// <summary>A label's look on the page: <paramref name="font"/> at <paramref name="size"/>, in <paramref name="colour"/>.</summary>
    public static Label Text(string text, Font? font, int size, Color colour, HorizontalAlignment alignment = HorizontalAlignment.Center)
    {
        var label = new Label { Text = text, HorizontalAlignment = alignment, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (font is not null)
        {
            label.AddThemeFontOverride("font", font);
        }

        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", colour);
        label.AddThemeConstantOverride("outline_size", 0);
        label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        return label;
    }

    private static Texture2D? Get(string id)
    {
        if (!Loaded.TryGetValue(id, out var texture))
        {
            var path = $"{Folder}ui_spellbook_{id}.png";
            texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            Loaded[id] = texture;
        }

        return texture;
    }
}
