using EternalWars.Core.Domain.Artifacts;
using EternalWars.Godot.Shared.Controls;
using Godot;
using EternalWars.Godot.Shared.Art;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// How an artifact place shows while an artifact is dragged or picked (ADR-407): it takes it (a bright ring and a mark), it dims, or it holds
/// the picked artifact itself (a thick white ring).
/// </summary>
public enum DropMark
{
    None,
    Takes,
    Dimmed,
    Picked,
}

/// <summary>
/// The look artifacts share on every screen (HXS-13, ADR-407): each rarity's colour (minor blue, major yellow, relic orange, a set's piece green,
/// <see cref="UiTheme"/>'s tokens), the icons once they are drawn, and the text buttons' tint until the tiles replace them.
/// </summary>
public static class ArtifactLook
{
    private static readonly Dictionary<(string, int), Texture2D?> Cache = [];

    /// <summary>The colour of <paramref name="rarity"/>.</summary>
    public static Color Colour(ArtifactRarity rarity) => rarity switch
    {
        ArtifactRarity.Major => UiTheme.RarityMajor,
        ArtifactRarity.Relic => UiTheme.RarityRelic,
        ArtifactRarity.SetPiece => UiTheme.RaritySetPiece,
        _ => UiTheme.RarityMinor,
    };

    /// <summary>The colour of <paramref name="artifact"/>'s rarity.</summary>
    public static Color Colour(ArtifactDefinition artifact) => Colour(ArtifactRarities.Of(artifact));

    /// <summary>The rarity's name in a tooltip: "Minor", "Major", "Relic", "Set piece".</summary>
    public static string Name(ArtifactRarity rarity) => rarity == ArtifactRarity.SetPiece ? "Set piece" : rarity.ToString();

    /// <summary>The artifact's drawn icon (<c>icon_artifact_&lt;id&gt;.png</c>) at <paramref name="size"/> pixels, or null while it has none.</summary>
    /// <remarks>A written scroll shows its blank scroll's icon.</remarks>
    public static Texture2D? Icon(ArtifactDefinition artifact, int size) =>
        Load(IconLibrary.Path($"icon_artifact_{ArtifactCatalog.BaseOf(artifact.Id).Value}"), size);

    /// <summary>The empty slot's glyph (<c>slot_head.png</c>, …), or null while it has none.</summary>
    public static Texture2D? SlotGlyph(ArtifactSlot slot, int size) => Load(IconLibrary.Path($"slot_{slot.ToString().ToLowerInvariant()}"), size);

    /// <summary>The placeholder's letters: the first letters of the name's first two words that count ("Helm of the Alabaster Unicorn": HA).</summary>
    public static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w is not ("of" or "the" or "a" or "an") && char.IsLetterOrDigit(w[0]))
            .Take(2)
            .Select(w => char.ToUpperInvariant(w[0]));
        var letters = string.Concat(words);
        return letters.Length > 0 ? letters : "?";
    }

    /// <summary>Writes the button's text in the artifact's rarity colour (the text artifact buttons until the tiles replace them).</summary>
    public static T Tint<T>(this T button, ArtifactDefinition artifact) where T : Button
    {
        var colour = Colour(artifact);
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
        {
            button.AddThemeColorOverride(state, colour);
        }

        return button;
    }

    private static Texture2D? Load(string? path, int size)
    {
        if (path is null)
        {
            return null;
        }

        if (!Cache.TryGetValue((path, size), out var texture))
        {
            texture = UiIcons.LoadScaled(path, size);
            Cache[(path, size)] = texture;
        }

        return texture;
    }
}

/// <summary>
/// A rarity's corner mark (HXS-13, ADR-407), so the colour is never the only cue: a dot for minor, a diamond for major, a star for a relic, three
/// leaves for a set's piece, in the rarity's colour outlined in black. Drawn in code until the marks are drawn as art.
/// </summary>
public partial class RarityMark : Control
{
    private ArtifactRarity? _rarity;

    public RarityMark()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = UiSizes.Square(14);
    }

    /// <summary>The rarity shown; null shows nothing.</summary>
    public ArtifactRarity? Rarity
    {
        get => _rarity;
        set
        {
            _rarity = value;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (_rarity is not { } rarity)
        {
            return;
        }

        var centre = Size / 2;
        var radius = Math.Min(Size.X, Size.Y) / 2 - 1.5f;
        var colour = ArtifactLook.Colour(rarity);
        foreach (var (grow, paint) in new[] { (1.5f, Colors.Black), (0f, colour) })
        {
            switch (rarity)
            {
                case ArtifactRarity.Minor:
                    DrawCircle(centre, radius * 0.6f + grow, paint);
                    break;
                case ArtifactRarity.Major:
                    DrawColoredPolygon(Shape(centre, radius + grow, 4, 1f, -MathF.PI / 2), paint);
                    break;
                case ArtifactRarity.Relic:
                    DrawColoredPolygon(Shape(centre, radius + grow, 5, 0.45f, -MathF.PI / 2), paint);
                    break;
                default:
                    for (var leaf = 0; leaf < 3; leaf++)
                    {
                        var angle = -MathF.PI / 2 + leaf * MathF.Tau / 3;
                        DrawCircle(centre + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius * 0.45f, radius * 0.42f + grow, paint);
                    }

                    break;
            }
        }
    }

    /// <summary>A regular shape of <paramref name="points"/> points; an inner radius of <paramref name="inner"/> × the outer makes a star.</summary>
    private static Vector2[] Shape(Vector2 centre, float radius, int points, float inner, float start)
    {
        var star = inner < 1f;
        var count = star ? points * 2 : points;
        var shape = new Vector2[count];
        for (var i = 0; i < count; i++)
        {
            var r = star && i % 2 == 1 ? radius * inner : radius;
            var angle = start + i * MathF.Tau / count;
            shape[i] = centre + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * r;
        }

        return shape;
    }
}

/// <summary>
/// An artifact in a slot's frame (ADR-407), on the paper doll, in the backpack and on the exchange screen: its icon, or until the icons are drawn its
/// initials, on a face washed in its rarity's colour, with a rim of that colour and the rarity's corner mark (HXS-13). An empty place shows its
/// slot's glyph (its name until the glyphs are drawn); a place an assembled relic blocks shows the relic dimmed. The tooltip names the artifact in
/// its rarity's colour, then the screen's details (what it gives, the compare line). While an artifact is moved the screen marks the places that
/// take it (<see cref="Mark"/>); a hover badge (<see cref="SetBadge"/>) gives it to the other hero. What a click, a drag or a drop does is the
/// screen's, as on the other slots.
/// </summary>
public partial class ArtifactTile : Button
{
    /// <summary>A tile's side on the hero screen.</summary>
    public const int DefaultSize = 56;

    private static readonly string[] States = ["normal", "hover", "pressed", "hover_pressed", "disabled", "focus"];

    /// <summary>The rims' boxes by colour and contrast (<see cref="Rim"/>).</summary>
    private static readonly Dictionary<(Color Colour, bool HighContrast), StyleBox> Rims = [];

    /// <summary>The drop rings by colour and width, shared by every tile (nothing edits a box once made).</summary>
    private static readonly Dictionary<(Color Colour, int Width), StyleBoxFlat> Rings = [];

    private readonly int _size;
    private readonly ColorRect _wash = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly TextureRect _picture = new()
    {
        MouseFilter = MouseFilterEnum.Ignore,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
    };

    private readonly Label _letters = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly RarityMark _mark = new();
    private readonly Panel _ring = new() { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
    private readonly Label _takes = new() { Text = "▼", Visible = false };
    private Control? _badge;
    private Color? _nameColour;

    /// <summary>The box every state's override is now, or null while the tile has none (the theme's slot frame).</summary>
    private StyleBox? _rim;

    /// <summary>The letters' size and colour now.</summary>
    private (int, Color) _lettersLook;

    /// <summary>The tooltip's lines after the artifact's name and rarity, not yet added (<see cref="AddDetails"/>), or null.</summary>
    private Func<string>? _details;

    /// <summary>The ring's box now (<see cref="Mark"/>), null before the first mark.</summary>
    private StyleBoxFlat? _ringShown;

    /// <param name="size">The tile's side in pixels.</param>
    public ArtifactTile(int size = DefaultSize)
    {
        _size = size;
        ThemeTypeVariation = UiTheme.SlotButton;
        CustomMinimumSize = new Vector2(size, size);
        ClipContents = true;
        FocusMode = FocusModeEnum.All;
        AddChild(_wash);
        _wash.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        SetInset(_wash, 3);
        AddChild(SlotOverlay.Place(_picture, LayoutPreset.FullRect, 6));
        SlotOverlay.Outline(_letters);
        if (UiFonts.BodyBold is { } bold)
        {
            _letters.AddThemeFontOverride("font", bold);
        }

        AddChild(SlotOverlay.Place(_letters, LayoutPreset.FullRect, 2));
        AddChild(SlotOverlay.Place(_mark, LayoutPreset.BottomLeft, 3));
        AddChild(_ring);
        _ring.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        SetInset(_ring, 1);
        _takes.AddThemeColorOverride("font_color", UiTheme.BorderBright);
        SlotOverlay.Outline(_takes);
        AddChild(SlotOverlay.Place(_takes, LayoutPreset.TopRight, 3));
        MouseEntered += () =>
        {
            AddDetails(); // before the status bar reads the tooltip
            ShowBadge(true);
        };
        FocusEntered += AddDetails;
        MouseExited += () => ShowBadge(false);
        Show(null, null);
    }

    /// <summary>The artifact shown, or null (an empty or blocked place).</summary>
    public ArtifactDefinition? Artifact { get; private set; }

    /// <summary>The relic that blocks this empty place, or null.</summary>
    public ArtifactDefinition? HeldBy { get; private set; }

    /// <summary>
    /// Shows <paramref name="artifact"/> in a place of kind <paramref name="slot"/> (null: a backpack cell); the lines <paramref name="details"/>
    /// gives follow its name in the tooltip, worked out the first time the tooltip is asked for (the pointer or the focus comes to the tile,
    /// ADR-544). An empty place blocked by an assembled relic shows <paramref name="heldBy"/> dimmed.
    /// </summary>
    public void Show(ArtifactDefinition? artifact, ArtifactSlot? slot, Func<string>? details = null, ArtifactDefinition? heldBy = null)
    {
        Artifact = artifact;
        HeldBy = artifact is null ? heldBy : null;
        var shown = artifact ?? HeldBy;
        var rarity = shown is null ? (ArtifactRarity?)null : ArtifactRarities.Of(shown);
        var colour = rarity is { } r ? ArtifactLook.Colour(r) : (Color?)null;
        Style(colour);
        _wash.Visible = colour is not null;
        _wash.Color = colour is { } c ? new Color(c, artifact is null ? 0.08f : 0.2f) : Colors.Transparent;
        _mark.Rarity = rarity;

        var picture = shown is not null ? ArtifactLook.Icon(shown, _size) : slot is { } kind ? ArtifactLook.SlotGlyph(kind, _size) : null;
        _picture.Texture = picture;
        _picture.Modulate = shown is null ? UiTheme.DimmedGlyph : artifact is null ? UiTheme.DimmedMissing : Colors.White;
        _letters.Visible = picture is null;
        _letters.Text = shown is not null ? ArtifactLook.Initials(shown.Name) : slot?.ToString() ?? "";
        var letters = (shown is not null ? Math.Max(12, _size * 2 / 5) : Math.Max(10, _size / 5),
            colour is { } tint ? new Color(tint, artifact is null ? 0.45f : 1f) : UiTheme.TextQuiet with { A = 0.6f });
        if (letters != _lettersLook)
        {
            _lettersLook = letters; // only a change restyles the letters
            _letters.AddThemeFontSizeOverride("font_size", letters.Item1);
            _letters.AddThemeColorOverride("font_color", letters.Item2);
        }

        _nameColour = colour;
        var place = slot?.ToString() ?? "Backpack";
        _details = artifact is not null ? details : null;
        TooltipText = artifact is not null ? $"{artifact.Name}\n{ArtifactLook.Name(rarity!.Value)}"
            : HeldBy is not null ? $"{HeldBy.Name}\n{place}: held by {HeldBy.Name}"
            : $"{place}: empty";
        SetMeta(AutoInput.LabelMeta, artifact?.Name ?? (HeldBy is null ? $"{place}: —" : $"{place}: (held by {HeldBy.Name})"));
        SetBadge(null);
    }

    /// <summary>
    /// The place's look while something is moved: <see cref="DropMark.Takes"/> rings it and marks it, <see cref="DropMark.Dimmed"/> dims it,
    /// <see cref="DropMark.Picked"/> rings the picked artifact's own place.
    /// </summary>
    public void Mark(DropMark mark)
    {
        _ring.Visible = mark is DropMark.Takes or DropMark.Picked;
        var ring = mark == DropMark.Picked ? Ring(Colors.White, 3) : Ring(UiTheme.BorderBright, 2);
        if (!ReferenceEquals(ring, _ringShown))
        {
            _ringShown = ring; // only a change restyles the ring
            _ring.AddThemeStyleboxOverride("panel", ring);
        }

        _takes.Visible = mark == DropMark.Takes;
        Modulate = mark == DropMark.Dimmed ? UiTheme.Dimmed : Colors.White;
    }

    /// <summary>
    /// The hover badge (ADR-407): <paramref name="arrow"/> in the top left corner while the pointer is over the tile; a click on it runs
    /// <paramref name="act"/> (true with Shift). Null takes it away.
    /// </summary>
    public void SetBadge(string? arrow, string tooltip = "", Action<bool>? act = null)
    {
        _badge?.QueueFree();
        _badge = null;
        if (arrow is null || act is null)
        {
            return;
        }

        var badge = SlotOverlay.Badge(arrow, tooltip, UiTheme.TextComplete);
        badge.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
            {
                badge.AcceptEvent();
                act(click.ShiftPressed);
            }
        };
        badge.MouseExited += () => ShowBadge(false);
        _badge = SlotOverlay.Place(badge, LayoutPreset.TopLeft, 3);
        _badge.Visible = SlotOverlay.Hovered(this);
        AddChild(_badge);
        Callable.From(() => ShowBadge(false)).CallDeferred(); // again once a tile shown before it joined the tree is in it
    }

    /// <summary>The tooltip, its details added if they are not yet.</summary>
    public override string _GetTooltip(Vector2 atPosition)
    {
        AddDetails();
        return TooltipText;
    }

    /// <summary>The tooltip with the artifact's name in its rarity's colour (HXS-13), the rest as it is.</summary>
    public override GodotObject _MakeCustomTooltip(string forText)
    {
        if (_nameColour is not { } colour || forText.Length == 0)
        {
            return null!; // Godot's own tooltip
        }

        var lines = forText.Split('\n', 2);
        var box = new VBoxContainer();
        var name = new Label { Text = lines[0], ThemeTypeVariation = "TooltipLabel" };
        name.AddThemeColorOverride("font_color", colour);
        if (UiFonts.BodyBold is { } bold)
        {
            name.AddThemeFontOverride("font", bold);
        }

        box.AddChild(name);
        if (lines.Length > 1)
        {
            box.AddChild(new Label { Text = lines[1], ThemeTypeVariation = "TooltipLabel" });
        }

        return box;
    }

    /// <summary>
    /// The rim in the rarity's colour (the flat box's border in high contrast), or the plain slot's frame when empty. The bevel frame follows
    /// the button's state itself (brighter under the pointer), so every state takes the same box.
    /// </summary>
    private void Style(Color? colour)
    {
        var box = colour is { } rim ? Rim(rim) : null;
        if (ReferenceEquals(box, _rim))
        {
            return; // every override is already this box: setting it again would restyle the tile and its frame for nothing
        }

        _rim = box;
        BeginBulkThemeOverride(); // one theme change for the six states
        foreach (var state in States)
        {
            if (box is not null)
            {
                AddThemeStyleboxOverride(state, box);
            }
            else
            {
                RemoveThemeStyleboxOverride(state);
            }
        }

        EndBulkThemeOverride();
    }

    /// <summary>
    /// The box of a rim in <paramref name="colour"/>, made once for every tile and state (ADR-544): nothing changes a box once it is given, so
    /// the tiles share it. The high contrast's flat box is another, kept apart.
    /// </summary>
    /// <summary>The ring of a place that takes what is moved (the theme's bright border) or of the picked artifact's own place (white).</summary>
    private static StyleBoxFlat Ring(Color colour, int width)
    {
        if (!Rings.TryGetValue((colour, width), out var ring))
        {
            ring = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = colour };
            ring.SetBorderWidthAll(width);
            Rings[(colour, width)] = ring;
        }

        return ring;
    }

    private static StyleBox Rim(Color colour)
    {
        var key = (colour, UiTheme.HighContrast);
        if (!Rims.TryGetValue(key, out var box))
        {
            box = UiFrames.Themed(BevelKind.Slot, 2, tint: colour, flat: UiTheme.Box(UiTheme.Face, colour, 2, 2));
            Rims[key] = box;
        }

        return box;
    }

    /// <summary>Adds the details' lines to the tooltip, once a <see cref="Show"/>.</summary>
    private void AddDetails()
    {
        if (_details is not { } details)
        {
            return;
        }

        _details = null;
        var lines = details();
        if (lines.Length > 0)
        {
            TooltipText += "\n" + lines;
        }
    }

    private void ShowBadge(bool entering)
    {
        if (_badge is { } badge && IsInstanceValid(badge))
        {
            badge.Visible = entering || SlotOverlay.Hovered(this);
        }
    }

    private static void SetInset(Control control, int inset)
    {
        control.OffsetLeft = control.OffsetTop = inset;
        control.OffsetRight = control.OffsetBottom = -inset;
    }
}
