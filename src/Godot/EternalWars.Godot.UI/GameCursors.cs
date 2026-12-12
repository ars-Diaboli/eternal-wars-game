using EternalWars.Core.Domain.Cursors;
using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.UI;

/// <summary>
/// Shows the mouse cursor the core chose (<see cref="GameCursor"/>, ADR-204) over the adventure map and the battlefield. Each cursor's image is
/// <c>res://shared/textures/ui/cursors/&lt;look&gt;/cursor_&lt;group&gt;_&lt;id&gt;.png</c> in the cursors' look (<see cref="IconLibrary.Cursors"/>, ADR-421;
/// docs/content/prompts/cursor-prompts.md), scaled to <see cref="Size"/>
/// pixels with its hotspot from the prompts' table; while an image is missing the nearest system cursor stands in (an arrow, a hand, a cross,
/// the forbidden sign, the busy one). Controls keep their own cursor (the arrow, with <c>cursor_ui_pointer</c> once it exists), so the HUD
/// never shows a sword. The map's cursor goes into one spare system shape (<see cref="Slot"/>), made the viewport's default. A route of two days
/// or more draws its days on a badge at the cursor's bottom right (<see cref="DaysBadge"/>), and a battle's shot that loses damage the share it
/// keeps (1/2, 7/8; ADR-553), each through <see cref="CursorBadge"/>, the image widened to the right so the hotspot stays. <see cref="Changed"/>
/// tells a <see cref="CursorMirror"/> the image shown (the smoke runs' pictures, which hold no system cursor).
/// </summary>
public static class GameCursors
{
    /// <summary>An action cursor's size on screen (the map's and the battlefield's), in pixels.</summary>
    public const int Size = 43;

    /// <summary>The pointer's, the hourglass's and the blocked sign's size on screen, in pixels: half the art's 64.</summary>
    public const int PlainSize = 32;

    /// <summary>The system shape whose image the map's cursor takes: one the game uses nowhere else.</summary>
    private const Input.CursorShape Slot = Input.CursorShape.Help;

    /// <summary>How far a badge reaches back over the cursor's image, in pixels: it sits by the horse's hooves, clear of the hotspot.</summary>
    private const int BadgeOverlap = 8;

    private static readonly Color BadgePlate = new(0.09f, 0.09f, 0.10f, 0.92f);
    private static readonly Color BadgeRim = new(0.70f, 0.71f, 0.74f);
    private static readonly Color BadgeDigit = new(0.94f, 0.94f, 0.96f);

    private static readonly Dictionary<GameCursor, (Texture2D Image, Vector2 Hotspot)?> Cache = [];
    private static readonly Dictionary<(GameCursor Cursor, string Text), (Texture2D Image, Vector2 Hotspot)?> Badged = [];
    private static CursorChoice? _shown;
    private static bool _arrowSet;

    static GameCursors() => IconLibrary.StyleChanged += Restyle;

    /// <summary>The image the pointer shows now with its hotspot; null while a system cursor stands in.</summary>
    public static (Texture2D Image, Vector2 Hotspot)? Current { get; private set; }

    /// <summary>Raised when <see cref="Current"/> changes.</summary>
    public static event Action? Changed;

    /// <summary>Shows <paramref name="cursor"/> where no control is under the pointer (the map, the battlefield).</summary>
    public static void Show(GameCursor cursor) => Show(new CursorChoice(cursor));

    /// <summary>
    /// Shows <paramref name="choice"/>'s cursor where no control is under the pointer, with its badge: the days from the second on (ADR-204), a
    /// shot's factor below one (ADR-553).
    /// </summary>
    public static void Show(CursorChoice choice)
    {
        var cursor = choice.Cursor;
        if (!_arrowSet)
        {
            // The arrow over every control, and on the map with nothing to do, is the pointer image once it exists.
            _arrowSet = true;
            if (Image(GameCursor.Pointer) is { } pointer)
            {
                Input.SetCustomMouseCursor(pointer.Image, Input.CursorShape.Arrow, pointer.Hotspot);
            }

            if (Image(GameCursor.Busy) is { } busy)
            {
                Input.SetCustomMouseCursor(busy.Image, Input.CursorShape.Busy, busy.Hotspot);
            }
        }

        if (_shown == choice)
        {
            return;
        }

        _shown = choice;
        if (cursor is GameCursor.Pointer or GameCursor.Busy)
        {
            Input.SetDefaultCursorShape(cursor == GameCursor.Busy ? Input.CursorShape.Busy : Input.CursorShape.Arrow);
            Shown(Image(cursor));
            return;
        }

        var shown = CursorBadge.Text(choice) is { } text ? WithBadge(cursor, text) : Image(cursor);
        if (shown is { } image)
        {
            Input.SetCustomMouseCursor(image.Image, Slot, image.Hotspot);
        }

        Input.SetDefaultCursorShape(shown is null ? Fallback(cursor) : Slot);
        Shown(shown);
    }

    private static void Shown((Texture2D Image, Vector2 Hotspot)? image)
    {
        Current = image;
        Changed?.Invoke();
    }

    /// <summary>
    /// Gives the system cursors back and drops the images. The app calls it when it quits: the engine's input keeps the images it was given
    /// and would otherwise free them after the renderer is gone (leaked textures at exit).
    /// </summary>
    public static void Release()
    {
        foreach (var shape in new[] { Input.CursorShape.Arrow, Input.CursorShape.Busy, Slot })
        {
            Input.SetCustomMouseCursor(null, shape);
        }

        Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
        foreach (var image in Cache.Values.Concat(Badged.Values))
        {
            image?.Image.Dispose();
        }

        Cache.Clear();
        Badged.Clear();
        _shown = null;
        _arrowSet = false;
        Shown(null);
    }

    /// <summary>Drops the images and shows the cursor again, in the look just chosen.</summary>
    private static void Restyle()
    {
        var shown = _shown;
        Release();
        if (shown is { } choice)
        {
            Show(choice);
        }
    }

    /// <summary>The cursor's image file name (without the folder and extension) and its hotspot in eighths of the image.</summary>
    public static (string File, int X, int Y) Definition(GameCursor cursor) => cursor switch
    {
        GameCursor.Pointer => ("cursor_ui_pointer", 0, 0),
        GameCursor.Busy => ("cursor_ui_busy", 4, 4),
        GameCursor.Blocked => ("cursor_ui_blocked", 4, 4),
        GameCursor.Move => ("cursor_adv_move", 4, 7),
        GameCursor.Visit => ("cursor_adv_visit", 4, 7),
        GameCursor.Attack => ("cursor_adv_attack", 4, 4),
        GameCursor.Exchange => ("cursor_adv_exchange", 4, 4),
        GameCursor.EnterTown => ("cursor_adv_enter-town", 4, 7),
        GameCursor.AdventureSpell => ("cursor_adv_spell", 4, 4),
        GameCursor.SelectHero => ("cursor_adv_select-hero", 4, 4),
        GameCursor.SelectTown => ("cursor_adv_select-town", 4, 4),
        GameCursor.MeleeFromNorth => ("cursor_bat_melee_from-n", 4, 7),
        GameCursor.MeleeFromNorthEast => ("cursor_bat_melee_from-ne", 1, 7),
        GameCursor.MeleeFromEast => ("cursor_bat_melee_from-e", 1, 4),
        GameCursor.MeleeFromSouthEast => ("cursor_bat_melee_from-se", 1, 1),
        GameCursor.MeleeFromSouth => ("cursor_bat_melee_from-s", 4, 1),
        GameCursor.MeleeFromSouthWest => ("cursor_bat_melee_from-sw", 7, 1),
        GameCursor.MeleeFromWest => ("cursor_bat_melee_from-w", 7, 4),
        GameCursor.MeleeFromNorthWest => ("cursor_bat_melee_from-nw", 7, 7),
        GameCursor.Shoot => ("cursor_bat_shoot", 0, 0),
        GameCursor.ShootWeak => ("cursor_bat_shoot-weak", 0, 0),
        GameCursor.Spell => ("cursor_bat_spell", 0, 0),
        GameCursor.SpellArea => ("cursor_bat_spell-area", 4, 4),
        GameCursor.Siege => ("cursor_bat_siege", 4, 4),
        GameCursor.Walk => ("cursor_bat_walk", 4, 7),
        GameCursor.Fly => ("cursor_bat_fly", 4, 4),
        _ => ("cursor_bat_teleport", 4, 4),
    };

    /// <summary>The system cursor standing in for a missing image.</summary>
    private static Input.CursorShape Fallback(GameCursor cursor) => cursor switch
    {
        GameCursor.Blocked => Input.CursorShape.Forbidden,
        GameCursor.Move or GameCursor.Visit or GameCursor.Exchange or GameCursor.EnterTown or GameCursor.SelectHero or GameCursor.SelectTown
            or GameCursor.Walk or GameCursor.Fly or GameCursor.Teleport => Input.CursorShape.PointingHand,
        _ => Input.CursorShape.Cross,
    };

    /// <summary>
    /// <paramref name="cursor"/>'s image with the badge of <paramref name="text"/> at its bottom right (<see cref="CursorBadge.Layout"/>), widened to
    /// the right by the badge; the same hotspot. Null while the image is missing (the system cursor then shows no badge).
    /// </summary>
    private static (Texture2D Image, Vector2 Hotspot)? WithBadge(GameCursor cursor, string text)
    {
        var key = (cursor, text);
        if (Badged.TryGetValue(key, out var cached))
        {
            return cached;
        }

        (Texture2D, Vector2)? found = null;
        if (Image(cursor) is { } plain)
        {
            var source = plain.Image.GetImage();
            source.Convert(global::Godot.Image.Format.Rgba8);
            var badge = CursorBadge.Layout(text);
            int badgeHeight = badge.GetLength(0), badgeWidth = badge.GetLength(1);
            var left = source.GetWidth() - BadgeOverlap;
            var top = Math.Max(0, source.GetHeight() - badgeHeight);
            var canvas = global::Godot.Image.CreateEmpty(Math.Max(source.GetWidth(), left + badgeWidth),
                Math.Max(source.GetHeight(), badgeHeight), false, global::Godot.Image.Format.Rgba8);
            canvas.BlitRect(source, new Rect2I(0, 0, source.GetWidth(), source.GetHeight()), Vector2I.Zero);
            for (var y = 0; y < badgeHeight; y++)
            {
                for (var x = 0; x < badgeWidth; x++)
                {
                    if (badge[y, x] is var pixel && pixel != BadgePixel.Clear)
                    {
                        var colour = pixel switch { BadgePixel.Plate => BadgePlate, BadgePixel.Rim => BadgeRim, _ => BadgeDigit };
                        canvas.SetPixel(left + x, top + y, canvas.GetPixel(left + x, top + y).Blend(colour));
                    }
                }
            }

            found = (ImageTexture.CreateFromImage(canvas), plain.Hotspot);
        }

        Badged[key] = found;
        return found;
    }

    private static (Texture2D Image, Vector2 Hotspot)? Image(GameCursor cursor)
    {
        if (Cache.TryGetValue(cursor, out var cached))
        {
            return cached;
        }

        var (file, x, y) = Definition(cursor);
        var size = cursor is GameCursor.Pointer or GameCursor.Busy or GameCursor.Blocked ? PlainSize : Size;
        var image = UiIcons.LoadScaled(IconLibrary.CursorPath(file), size);
        (Texture2D, Vector2)? found = image is null ? null : (image, new Vector2(Math.Min(x * size / 8, size - 1), Math.Min(y * size / 8, size - 1)));
        Cache[cursor] = found;
        return found;
    }
}
