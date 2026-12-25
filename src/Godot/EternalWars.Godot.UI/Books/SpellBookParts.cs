using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Books;

/// <summary>A button that draws itself: no theme box in any state, the pointing hand over it, its label for the scripted input and the status bar.</summary>
internal abstract partial class BookButton : Button
{
    private static StyleBoxEmpty? _noBox;

    protected BookButton(string label, string tip)
    {
        foreach (var state in new[] { "normal", "hover", "pressed", "disabled", "focus", "hover_pressed" })
        {
            AddThemeStyleboxOverride(state, NoBox);
        }

        SetMeta(AutoInput.LabelMeta, label);
        TooltipText = tip;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
        FocusEntered += QueueRedraw;
        FocusExited += QueueRedraw;
        ButtonDown += QueueRedraw;
        ButtonUp += QueueRedraw;
    }

    /// <summary>Under the pointer or holding the focus.</summary>
    protected bool Lit => !Disabled && (IsHovered() || HasFocus());

    /// <summary>The one empty box every state of every book button shows, made once (ADR-546).</summary>
    private static StyleBoxEmpty NoBox => _noBox ??= new StyleBoxEmpty();
}

/// <summary>
/// One spell on a page: its picture in a gilded frame, its rank II or III on a gilded badge at the frame's lower right corner, its plain name
/// in ink and a line with its level, rank and mana. An unavailable spell is dimmed and marked; its reason is on the other page. Under the
/// pointer the picture glows in its chapter's colour and the name darkens. Hovering, focusing or right-clicking inspects it; a left click picks it.
/// </summary>
internal sealed partial class SpellCell : BookButton
{
    public static readonly Vector2 CellSize = new(224, 176);

    private const float Frame = 111;

    /// <summary>How far the painted medallion reaches past the frame: its opening (74 % of it) still shows the picture to within 2 px of its edge.</summary>
    private const float MedallionRim = 12;
    private static readonly Vector2 FrameAt = new((224 - Frame) / 2, 4);

    // The frame's shadow and its gilded rim (dark on a greyed cell), drawn by every cell: made once (ADR-546).
    private static StyleBoxFlat? _shadow, _rim, _rimDisabled;

    private readonly SpellBookEntry _entry;
    private readonly Color _glow;
    private readonly Texture2D? _emblem;
    private readonly Label _name;
    private readonly Label _detail;

    public event Action<SpellBookEntry>? Inspected;

    public SpellCell(SpellBookEntry entry, Color glow, Texture2D? emblem) : base(entry.Label, entry.Refusal is { } why ? $"{entry.Tip}\n{why}" : entry.Tip)
    {
        _entry = entry;
        _glow = entry.Glow ?? glow;
        _emblem = entry.Emblem ?? emblem;
        Size = CellSize;
        _name = SpellBookArt.Text(entry.Name, UiFonts.Heading, UiFonts.EmphasisSize, SpellBookArt.Ink);
        _name.Position = new Vector2(0, FrameAt.Y + Frame + (SpellBookArt.Medallion is null ? 6 : MedallionRim + 2)); // below the medallion
        _name.Size = new Vector2(CellSize.X, 26);
        _name.ClipText = true;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        AddChild(_name);
        _detail = SpellBookArt.Text(entry.Detail, UiFonts.Body, UiFonts.CompactBodySize, SpellBookArt.InkFaded);
        _detail.Position = new Vector2(8, _name.Position.Y + 26);
        _detail.Size = new Vector2(CellSize.X - 16, 20);
        _detail.ClipText = true;
        _detail.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        AddChild(_detail);

        Pressed += Pick;
        MouseEntered += Restyle;
        MouseExited += Restyle;
        FocusEntered += Restyle;
        FocusExited += Restyle;
        MouseEntered += Inspect;
        FocusEntered += Inspect;
        GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
            {
                Inspect();
                AcceptEvent();
            }
        };
    }

    private bool Unavailable => _entry.Refusal is not null;

    private void Inspect() => Inspected?.Invoke(_entry);

    private void Pick()
    {
        if (Unavailable || _entry.Picked is null)
        {
            Inspect();
        }
        else
        {
            _entry.Picked();
        }
    }

    private void Restyle() => _name.AddThemeColorOverride("font_color", Lit ? SpellBookArt.InkLit : SpellBookArt.Ink);

    public override void _Draw()
    {
        var frame = new Rect2(FrameAt + (IsPressed() ? new Vector2(0, 1) : Vector2.Zero), new Vector2(Frame, Frame));
        var centre = frame.GetCenter();
        if (Lit)
        {
            // A soft glow of the chapter's colour behind the picture, as if the ink lit up.
            for (var i = 8; i >= 1; i--)
            {
                var colour = new Color(_glow, 0.035f * (9 - i));
                DrawCircle(centre, (Frame * 0.42f) + (i * 5), colour);
            }
        }

        // The frame's shadow on the page, the picture up to the gilded rim, the rim over its edge (its rounded corners hide the picture's).
        Shadow.Draw(GetCanvasItem(), new Rect2(frame.Position + new Vector2(2, 4), frame.Size));
        var picture = frame.Grow(-3);
        var tint = Unavailable ? new Color(0.62f, 0.56f, 0.5f) : Colors.White;
        if (_entry.Icon is { } icon)
        {
            DrawTextureRect(icon, picture, false, tint);
        }
        else
        {
            // No picture yet: the school's emblem, gilded, on a ground of its colour.
            DrawRect(picture, _glow.Darkened(0.55f));
            if (_emblem is not null)
            {
                DrawTextureRect(_emblem, picture.Grow(-9), false, new Color(SpellBookArt.Gold.Lightened(0.2f), Unavailable ? 0.45f : 0.9f));
            }
        }

        (Unavailable ? RimDisabled : Rim).Draw(GetCanvasItem(), frame);

        // A highlight on the rim's upper edge, as on a raised gilt frame.
        DrawLine(frame.Position + new Vector2(9, 1.5f), frame.Position + new Vector2(Frame - 9, 1.5f), new Color(1f, 0.92f, 0.7f, Unavailable ? 0.2f : 0.55f), 1.2f);
        if (SpellBookArt.Medallion is { } medallion)
        {
            DrawTextureRect(medallion, frame.Grow(MedallionRim), false, tint);
        }

        if (_entry.Rank > 1)
        {
            RankBadge(frame.End - new Vector2(7, 7), _entry.Rank, Unavailable);
        }

        if (Unavailable)
        {
            var marker = frame.Position + new Vector2(Frame - 7, 8);
            DrawCircle(marker, 13, SpellBookArt.InkRed);
            var font = UiFonts.Heading ?? ThemeDB.FallbackFont;
            DrawString(font, marker + new Vector2(0, 6), "!", HorizontalAlignment.Center, 20, 17, Colors.White);
        }
    }

    private static StyleBoxFlat Shadow => _shadow ??= Rounded(new StyleBoxFlat { BgColor = new Color(0.25f, 0.15f, 0.06f, 0.35f) }, 10, 0);

    private static StyleBoxFlat Rim => _rim ??= Gilded(SpellBookArt.Gold);

    private static StyleBoxFlat RimDisabled => _rimDisabled ??= Gilded(SpellBookArt.GoldDark);

    private static StyleBoxFlat Gilded(Color gold) => Rounded(new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = gold, DrawCenter = false }, 9, 3);

    private static StyleBoxFlat Rounded(StyleBoxFlat box, int radius, int border)
    {
        box.SetCornerRadiusAll(radius);
        box.SetBorderWidthAll(border);
        return box;
    }

    /// <summary>A rank's badge (rank III brighter).</summary>
    private void RankBadge(Vector2 centre, int rank, bool disabled) =>
        DrawRankBadge(this, centre, rank, disabled, rank >= 3 ? SpellBookArt.Gold.Lightened(0.25f) : SpellBookArt.Gold);

    /// <summary>The spell book's ranks' badge, also a skill's level (ADR-502): its gilded roundel (a leather middle) with the numeral in <paramref name="gold"/>.</summary>
    internal static void DrawRankBadge(CanvasItem canvas, Vector2 centre, int rank, bool disabled, Color gold, float radius = 17)
    {
        var dim = disabled ? 0.55f : 1f;
        if (SpellBookArt.RankBadge is { } art)
        {
            var side = new Vector2(radius + (5 * radius / 17), radius + (5 * radius / 17));
            canvas.DrawTextureRect(art, new Rect2(centre - side, side * 2), false, new Color(dim, dim, dim));
        }
        else
        {
            canvas.DrawCircle(centre + new Vector2(1, 2), radius, new Color(0.2f, 0.1f, 0.04f, 0.45f));
            canvas.DrawCircle(centre, radius, SpellBookArt.GoldDark);
            canvas.DrawCircle(centre, radius - 1.5f, SpellBookArt.Gold.Darkened(disabled ? 0.35f : 0f));
            canvas.DrawCircle(centre, radius - 4f, SpellBookArt.Leather);
            canvas.DrawArc(centre, radius - 1f, Mathf.Pi * 1.1f, Mathf.Pi * 1.75f, 12, new Color(1f, 0.93f, 0.72f, 0.7f * dim), 1.2f);
        }

        var font = UiFonts.Heading ?? ThemeDB.FallbackFont;
        var size = Math.Max(9, (int)(UiFonts.CaptionSize * radius / 17));
        var baseline = centre.Y + ((font.GetAscent(size) - font.GetDescent(size)) / 2);
        canvas.DrawString(font, new Vector2(centre.X - radius, baseline), HeroSpellBook.Numeral(rank), HorizontalAlignment.Center, radius * 2, size,
            gold.Darkened(disabled ? 0.35f : 0f));
    }
}

/// <summary>
/// A chapter's bookmark: a silk ribbon in the chapter's colour lying over the right edge of the book, its end notched, the chapter's emblem on
/// it. The open chapter's reaches further out and is brighter.
/// </summary>
internal sealed partial class Bookmark : BookButton
{
    public static readonly Vector2 RibbonSize = new(96, 54);

    private readonly Color _colour;
    private readonly Texture2D? _emblem;

    public Bookmark(string title, Color colour, Texture2D? emblem) : base(title, title)
    {
        _colour = colour;
        _emblem = emblem;
        Size = RibbonSize;
        FocusMode = FocusModeEnum.None;
    }

    /// <summary>This chapter is open.</summary>
    public bool Open
    {
        get => _open;
        set
        {
            _open = value;
            QueueRedraw();
        }
    }

    private bool _open;

    /// <summary>The chapter has nothing under the open tab: the ribbon's silk greys and its emblem dims.</summary>
    public bool Faded { get; init; }

    public override void _Draw()
    {
        var reach = Open ? RibbonSize.X : Lit ? RibbonSize.X - 8 : RibbonSize.X - 16;
        var h = RibbonSize.Y;
        var silk = Faded ? _colour.Lerp(new Color(0.42f, 0.38f, 0.35f), 0.65f) : _colour;
        var colour = Open ? silk.Lightened(0.08f) : Lit ? silk : silk.Darkened(0.22f);
        var shade = colour.Darkened(0.45f);
        // Its shadow on the book, then the ribbon with a notched end, lighter along the top as silk catches the light.
        DrawColoredPolygon(Ribbon(reach, h, new Vector2(2, 4)), new Color(0, 0, 0, 0.35f));
        var points = Ribbon(reach, h, Vector2.Zero);
        DrawPolygon(points, [colour.Lightened(0.18f), colour.Lightened(0.18f), colour, shade, shade]);
        // Gold stitching along both edges.
        for (var x = 6f; x < reach - 20; x += 9)
        {
            DrawLine(new Vector2(x, 5), new Vector2(x + 5, 5), new Color(SpellBookArt.Gold, 0.8f), 1.2f);
            DrawLine(new Vector2(x, h - 5), new Vector2(x + 5, h - 5), new Color(SpellBookArt.Gold, 0.6f), 1.2f);
        }

        if (SpellBookArt.Ribbon is { } ribbon)
        {
            DrawTextureRect(ribbon, new Rect2(0, 0, reach, h), false, colour);
        }

        if (_emblem is not null)
        {
            var side = h - 16;
            var ink = Open || Lit ? Colors.White : new Color(0.8f, 0.78f, 0.74f);
            DrawTextureRect(_emblem, new Rect2(reach - side - 22, 8, side, side), false, Faded ? new Color(ink, 0.4f) : ink);
        }
    }

    private static Vector2[] Ribbon(float reach, float h, Vector2 at) =>
    [
        at,
        at + new Vector2(reach, 0),
        at + new Vector2(reach - 14, h / 2),
        at + new Vector2(reach, h),
        at + new Vector2(0, h),
    ];
}

/// <summary>A page's lifted corner at the bottom of the book's outer edge: a click turns the page; it lifts further under the pointer.</summary>
internal sealed partial class PageCurl : BookButton
{
    public static readonly Vector2 CurlSize = new(72, 72);

    private readonly bool _left;

    public PageCurl(bool left) : base(left ? Texts.Key("book.spell-book.previous-page") : Texts.Key("book.spell-book.next-page"), left
        ? Texts.Key("book.spell-book.previous-tip") : Texts.Key("book.spell-book.next-tip"))
    {
        _left = left;
        Size = CurlSize;
        FocusMode = FocusModeEnum.None;
    }

    public override void _Draw()
    {
        var lift = Lit ? 46f : 34f;
        var s = CurlSize.X;
        // In the right curl's frame: the page's corner is at (s, s); mirrored for the left.
        Vector2 At(float x, float y) => _left ? new Vector2(s - x, y) : new Vector2(x, y);
        if (SpellBookArt.PageCurl is { } art)
        {
            var rect = new Rect2(At(s - lift - 6, s - lift - 6), new Vector2(lift + 6, lift + 6));
            DrawTextureRect(art, _left ? new Rect2(rect.Position + new Vector2(rect.Size.X, 0), new Vector2(-rect.Size.X, rect.Size.Y)) : rect, false);
            return;
        }

        // The corner lifted off: what lies under it (the next page, in shadow), then the folded-back flap and its shadow.
        DrawColoredPolygon([At(s, s), At(s, s - lift), At(s - lift, s)], new Color(0.55f, 0.43f, 0.28f));
        DrawColoredPolygon([At(s, s - lift), At(s - lift, s), At(s - lift - 3, s - lift + 6)], new Color(0, 0, 0, 0.18f));
        var fold = At(s - lift, s - lift);
        DrawPolygon(
            [At(s, s - lift), At(s - lift, s), fold],
            [SpellBookArt.PageBack.Darkened(0.12f), SpellBookArt.PageBack.Darkened(0.12f), SpellBookArt.PageBack.Lightened(0.12f)]);
        DrawLine(At(s, s - lift), At(s - lift, s), new Color(0.45f, 0.33f, 0.2f, 0.7f), 1.2f);
    }
}

/// <summary>The red wax seal at the cover's top right corner that closes the book.</summary>
internal sealed partial class BookSeal : BookButton
{
    public static readonly Vector2 SealSize = new(68, 68);

    public BookSeal() : base(Texts.Key("book.spell-book.close-book"), Texts.Key("book.spell-book.close-tip"))
    {
        Size = SealSize;
        FocusMode = FocusModeEnum.None;
    }

    public override void _Draw()
    {
        var centre = SealSize / 2;
        if (SpellBookArt.Seal is { } art)
        {
            DrawTextureRect(art, new Rect2(Vector2.Zero, SealSize), false, Lit ? new Color(1.15f, 1.1f, 1.1f) : Colors.White);
            return;
        }

        var wax = Lit ? SpellBookArt.Wax.Lightened(0.12f) : SpellBookArt.Wax;
        // A blob of wax with an uneven edge, its shadow, a pressed ring and a cross in the middle.
        var blob = new Vector2[28];
        for (var i = 0; i < blob.Length; i++)
        {
            var angle = i * Mathf.Tau / blob.Length;
            var radius = 28 + (2.4f * Mathf.Sin(i * 2.7f)) + (1.6f * Mathf.Cos(i * 4.1f));
            blob[i] = centre + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }

        DrawColoredPolygon([.. blob.Select(p => p + new Vector2(2, 4))], new Color(0, 0, 0, 0.4f));
        DrawColoredPolygon(blob, wax.Darkened(0.25f));
        DrawCircle(centre - new Vector2(2, 2), 24, wax);
        DrawCircle(centre - new Vector2(6, 7), 9, new Color(wax.Lightened(0.35f), 0.5f));
        DrawArc(centre, 18, 0, Mathf.Tau, 40, wax.Darkened(0.4f), 2.5f, true);
        DrawArc(centre + new Vector2(0, 1), 18, 0, Mathf.Tau, 40, new Color(wax.Lightened(0.3f), 0.4f), 1f, true);
        var cross = wax.Darkened(0.5f);
        DrawLine(centre + new Vector2(-7, -7), centre + new Vector2(7, 7), cross, 3.5f, true);
        DrawLine(centre + new Vector2(7, -7), centre + new Vector2(-7, 7), cross, 3.5f, true);
    }
}

/// <summary>A flourish of ink under a page's heading: a line fading at both ends round a small diamond.</summary>
internal sealed partial class Flourish : Control
{
    public static readonly Vector2 FlourishSize = new(280, 18);

    public Flourish()
    {
        Size = FlourishSize;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        if (SpellBookArt.Flourish is { } art)
        {
            DrawTextureRect(art, new Rect2(Vector2.Zero, FlourishSize), false, SpellBookArt.Ink);
            return;
        }

        var middle = FlourishSize / 2;
        const int Steps = 24;
        for (var i = 0; i < Steps; i++)
        {
            var t = (float)i / Steps;
            var alpha = 0.85f * Mathf.Sin(t * Mathf.Pi * 0.5f + 0.05f);
            var inner = 14 + ((1 - t) * (middle.X - 18));
            var outer = 14 + ((1 - ((i + 1f) / Steps)) * (middle.X - 18));
            var colour = new Color(SpellBookArt.Ink, alpha);
            DrawLine(new Vector2(middle.X - inner, middle.Y), new Vector2(middle.X - outer, middle.Y), colour, 1.4f, true);
            DrawLine(new Vector2(middle.X + inner, middle.Y), new Vector2(middle.X + outer, middle.Y), colour, 1.4f, true);
        }

        DrawColoredPolygon([middle + new Vector2(0, -6), middle + new Vector2(8, 0), middle + new Vector2(0, 6), middle + new Vector2(-8, 0)], SpellBookArt.Ink);
        DrawColoredPolygon([middle + new Vector2(0, -2.5f), middle + new Vector2(3.5f, 0), middle + new Vector2(0, 2.5f), middle + new Vector2(-3.5f, 0)], SpellBookArt.PageBack);
        DrawCircle(middle + new Vector2(-16, 0), 1.8f, SpellBookArt.Ink);
        DrawCircle(middle + new Vector2(16, 0), 1.8f, SpellBookArt.Ink);
    }
}

/// <summary>The brass-framed leather plaque at the foot of the book: the mana crystal and the mana there is now; the tooltip says more.</summary>
internal sealed partial class ManaPlaque : Control
{
    public static readonly Vector2 PlaqueSize = new(168, 52);

    private static StyleBoxFlat? _plate;

    private readonly Label _text = SpellBookArt.Text("", UiFonts.Heading, UiFonts.EmphasisSize, SpellBookArt.Gold);

    public ManaPlaque()
    {
        Size = PlaqueSize;
        MouseFilter = MouseFilterEnum.Stop;
        _text.Position = new Vector2(62, 0);
        _text.Size = new Vector2(PlaqueSize.X - 84, PlaqueSize.Y);
        _text.VerticalAlignment = VerticalAlignment.Center;
        AddChild(_text);
    }

    public void Show(string mana, string? note)
    {
        _text.Text = mana;
        TooltipText = note is null ? Texts.Line("book.spell-book.mana-line", ("mana", mana))
            : Texts.Line("book.spell-book.mana-note", ("mana", mana), ("note", note));
    }

    public override void _Draw()
    {
        var rect = new Rect2(Vector2.Zero, PlaqueSize);
        if (SpellBookArt.Plaque is { } art)
        {
            DrawTextureRectRegion(art, rect, new Rect2(Vector2.Zero, art.GetSize()));
        }
        else
        {
            Plate.Draw(GetCanvasItem(), rect);
            DrawRect(rect.Grow(-6), new Color(SpellBookArt.Gold, 0.45f), false, 1f);
            foreach (var x in new[] { 12f, PlaqueSize.X - 12 })
            {
                DrawCircle(new Vector2(x, PlaqueSize.Y / 2), 3.5f, SpellBookArt.Gold.Darkened(0.2f));
                DrawCircle(new Vector2(x - 1, (PlaqueSize.Y / 2) - 1), 1.4f, SpellBookArt.Gold.Lightened(0.4f));
            }
        }

        var crystal = new Rect2(24, 9, 34, 34);
        if (SpellBookArt.ManaCrystal is { } gem)
        {
            DrawTextureRect(gem, crystal, false);
        }
        else if (HeroIcons.Stat(HeroStatIcon.Mana, 34, IconStyle.Coloured) is { } mana) // coloured whatever the icons' look: the book is painted
        {
            DrawTextureRect(mana, crystal, false);
        }
        else
        {
            var c = crystal.GetCenter();
            DrawColoredPolygon([c + new Vector2(0, -15), c + new Vector2(10, 0), c + new Vector2(0, 15), c + new Vector2(-10, 0)], new Color(0.25f, 0.45f, 0.95f));
            DrawColoredPolygon([c + new Vector2(0, -15), c + new Vector2(10, 0), c + new Vector2(0, 0)], new Color(0.6f, 0.75f, 1f));
        }
    }

    /// <summary>The leather plate drawn where the painted plaque is missing, made once (ADR-546).</summary>
    private static StyleBoxFlat Plate
    {
        get
        {
            if (_plate is null)
            {
                _plate = new StyleBoxFlat
                {
                    BgColor = SpellBookArt.Leather,
                    BorderColor = SpellBookArt.GoldDark,
                    ShadowColor = new Color(0, 0, 0, 0.5f),
                    ShadowSize = 8,
                    ShadowOffset = new Vector2(0, 3),
                };
                _plate.SetCornerRadiusAll(10);
                _plate.SetBorderWidthAll(3);
            }

            return _plate;
        }
    }
}
