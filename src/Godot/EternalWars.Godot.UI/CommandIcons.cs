using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.UI;

/// <summary>Original action silhouettes, drawn at each button's size and cached by <see cref="UiIcons"/>.</summary>
internal static class CommandIcons
{
    private static readonly Dictionary<(UiIcon, int, string), Texture2D> Directions = [];

    static CommandIcons() => IconLibrary.StyleChanged += Directions.Clear;

    internal static Texture2D? Get(UiIcon icon, int size) => Shape(icon)?.Render(size);

    internal static Texture2D? Facing(UiIcon icon, int size, string direction)
    {
        var key = (icon, size, direction);
        if (Directions.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var original = UiIcons.Get(icon, size);
        if (original is null || direction is not ("↑" or "↓" or "←"))
        {
            return original;
        }

        using var image = original.GetImage();
        if (direction == "←")
        {
            image.FlipX();
        }
        else
        {
            image.Rotate90(direction == "↑" ? ClockDirection.Counterclockwise : ClockDirection.Clockwise);
        }

        return Directions[key] = ImageTexture.CreateFromImage(image);
    }

    /// <summary>
    /// The older aluminium paintings have no separate detail layer. Use their brightest relief for the
    /// second metal, keeping the engraved shadows and alpha. Runs once per cached command and size.
    /// </summary>
    internal static void Finish(Image image)
    {
        if (IconLibrary.Icons == IconStyle.Coloured)
        {
            return;
        }

        var inverse = IconLibrary.Icons == IconStyle.Beige;
        image.Convert(Image.Format.Rgba8);
        var pixels = image.GetData();
        for (var i = 0; i < pixels.Length; i += 4)
        {
            if (pixels[i + 3] == 0)
            {
                continue;
            }

            var light = (pixels[i] + 2 * pixels[i + 1] + pixels[i + 2]) / 4f;
            var detail = Mathf.SmoothStep(190, 235, light);
            var tone = Colors.White.Lerp(UiTheme.Accent, inverse ? 1 - detail : detail);
            pixels[i] = (byte)Mathf.RoundToInt(light * tone.R);
            pixels[i + 1] = (byte)Mathf.RoundToInt(light * tone.G);
            pixels[i + 2] = (byte)Mathf.RoundToInt(light * tone.B);
        }

        image.SetData(image.GetWidth(), image.GetHeight(), false, Image.Format.Rgba8, pixels);
    }

    private static IconShape? Shape(UiIcon icon) => icon switch
    {
        UiIcon.Wait => new(
            "M11 5H53V12H11ZM11 52H53V59H11ZM15 14H49Q48 24 37 32Q48 40 49 50H15Q16 40 27 32Q16 24 15 14ZM21 18Q22 24 32 29Q42 24 43 18ZM21 46H43Q41 40 32 35Q23 40 21 46Z",
            "M21 20H43L32 29ZM20 47L32 38L44 47Z"),
        UiIcon.Retreat => new(
            "M32 6H57V58H32V51H50V13H32Z",
            "M4 32L25 11V25H43V39H25V53Z"),
        UiIcon.Surrender => new(
            "M7 11A5 5 0 1 1 13 11V59H7ZM59 46A14 14 0 1 1 31 46A14 14 0 1 1 59 46Z",
            "M55 46A10 10 0 1 1 35 46A10 10 0 1 1 55 46ZM45 40L49 46L45 52L41 46Z",
            "M13 11Q23 4 35 10T57 9V30Q47 35 35 30T13 32ZM27 10L31 11V27L27 26Z"),
        UiIcon.Quests => new(
            "M16 5H51Q60 5 59 17H48V44Q48 57 39 57H10Q2 57 3 45H11V12Q11 5 16 5ZM17 14V18H40V14ZM17 23V27H35V23ZM17 32V36H28V32ZM9 48Q9 54 16 52H32L30 48Z",
            "M39 47L34 60L43 57L47 62L51 48ZM57 39A12 12 0 1 1 33 39A12 12 0 1 1 57 39ZM38 39L44 45L53 34L50 32L43 39L40 36Z"),
        UiIcon.NextTurn => new(
            "M8 11A5 5 0 1 1 14 11V58H8ZM16 10Q25 4 35 9T56 8L48 20L56 30Q46 35 35 30T16 31Z",
            "M23 42H42V34L61 46L42 59V51H23Z"),
        UiIcon.NextDay => new(
            "M5 33H59V38H5ZM6 43H36V36L58 48L36 61V52H6Z",
            "M15 31A17 17 0 0 1 49 31ZM29 3H35V12H29ZM11 10L16 6L23 14L18 18ZM2 24L4 18L13 22L11 28ZM53 10L48 6L41 14L46 18ZM62 24L60 18L51 22L53 28Z"),
        UiIcon.PlayFromHere => new(
            "M11 17A8 8 0 1 1 19 17V34Q34 34 41 22L48 25Q40 41 19 42V47A8 8 0 1 1 11 47Z",
            "M36 4L61 18L36 32Z"),
        UiIcon.Trash => new(
            "M12 20H52L48 59H16ZM21 26L23 53H27L25 26ZM30 26L30 53H34V26ZM39 26L37 53H41L43 26ZM6 11H58V18H6Z",
            "M21 4H43V11H37V9H27V11H21Z"),
        UiIcon.Resume => new(
            "M13 5L58 32L13 59Z",
            "M6 9H11V55H6Z"),
        UiIcon.RecruitAll => new(
            "M5 14H11V54H5ZM12 17H19V36H12ZM20 6H27V57H20ZM28 9H57L49 19L57 29H28Z",
            "M40 34H49V43H59V52H49V62H40V52H30V43H40Z"),
        UiIcon.Split => new(
            "M26 59V39L14 27L5 36V8H33L23 18L32 27L41 18L31 8H59V36L50 27L38 39V59Z",
            "M26 46H38V59H26Z"),
        UiIcon.SplitOne => new(
            "M4 10H26V20H4ZM4 27H22V37H4ZM4 44H26V54H4ZM22 27H32V18L46 32L32 46V37H22Z",
            "M42 20L51 13H57V47H62V55H42V47H49V24L45 27Z"),
        UiIcon.Spread => new(
            "M4 23H20V36H4ZM24 23H40V36H24ZM44 23H60V36H44ZM4 40H20V53H4ZM24 40H40V53H24ZM44 40H60V53H44Z",
            "M4 11H60V17H4Z"),
        UiIcon.Singles => new(
            "M3 16H20V49H3ZM7 20V45H16V20ZM24 16H41V49H24ZM28 20V45H37V20ZM45 16H62V49H45ZM49 20V45H58V20Z",
            "M6 27H17V38H6ZM27 27H38V38H27ZM48 27H59V38H48Z"),
        UiIcon.Gather => new(
            "M22 9H42V21H22ZM22 26H42V38H22ZM22 43H42V55H22Z",
            "M2 27H10V18L22 32L10 46V37H2ZM62 27H54V18L42 32L54 46V37H62Z"),
        UiIcon.Send => new(
            "M6 32A10 10 0 1 1 26 32A10 10 0 1 1 6 32Z",
            "M28 27H43V15L61 32L43 49V37H28Z"),
        UiIcon.SendAll => new(
            "M3 12H21V23H3ZM3 27H21V38H3ZM3 42H21V53H3ZM24 13H33L48 32L33 51H24L39 32Z",
            "M38 13H47L62 32L47 51H38L53 32Z"),
        UiIcon.Dismiss => new(
            "M4 12H31V23H4ZM4 27H28V38H4ZM4 42H31V53H4Z",
            "M30 22L36 16L46 26L56 16L62 22L52 32L62 42L56 48L46 38L36 48L30 42L40 32Z"),
        UiIcon.DismissHero => new(
            "M12 18A12 13 0 1 1 36 18A12 13 0 1 1 12 18ZM3 57V48Q5 36 19 34H29Q40 35 43 45V57Z",
            "M32 35L38 29L47 38L56 29L62 35L53 44L62 53L56 59L47 50L38 59L32 53L41 44Z"),
        UiIcon.TransferSelected => new(
            "M6 6H34V15H15V49H34V58H6Z",
            "M21 26H39V13L61 32L39 51V38H21Z"),
        UiIcon.SplitSend => new(
            "M6 54V43H17L28 32L17 21H6V10H22L39 27H46V37H39L22 54Z",
            "M39 26H45V15L62 32L45 49V38H39Z"),
        UiIcon.TransferArmy => new(
            "M13 8H51V20H13ZM13 26H51V38H13ZM13 44H51V56H13Z",
            "M32 4L39 14L32 24L25 14Z"),
        UiIcon.TransferArtifacts => new(
            "M15 9H49L61 26L32 58L3 26ZM10 24H23L18 14ZM41 24H54L46 14ZM11 29L26 47L21 29ZM53 29H43L38 47Z",
            "M32 10L42 26L32 54L22 26Z"),
        UiIcon.TransferMachines => new(
            "M3 35H52V43H3ZM11 51A9 9 0 1 1 29 51A9 9 0 1 1 11 51ZM35 51A9 9 0 1 1 53 51A9 9 0 1 1 35 51ZM13 33L26 14L40 33ZM25 29H30L27 24Z",
            "M6 10L20 14L18 18L48 11L46 4L62 9L50 20L49 17L10 27L5 23L13 19L5 16Z"),
        UiIcon.SwapArmies => new(
            "M4 9H26V22H4ZM4 27H26V40H4ZM38 24H60V37H38ZM38 42H60V55H38Z",
            "M30 10H46V3L60 14L46 25V18H30ZM34 46H18V39L4 50L18 61V54H34Z"),
        UiIcon.SwapGear => new(
            "M2 16L18 6L24 15L30 6L46 16L38 29L33 25V54L24 49L14 54V25L9 29Z",
            "M37 33H49V26L63 37L49 48V41H37ZM60 49H48V42L34 53L48 63V57H60Z"),
        UiIcon.ReverseDirection => new(
            "M4 27H40V14L60 32L40 50V37H4Z",
            "M7 27H17V37H7Z"),
        UiIcon.Language => new(
            "M60 32A28 28 0 1 1 4 32A28 28 0 1 1 60 32ZM54.5 32A22.5 22.5 0 1 0 9.5 32A22.5 22.5 0 1 0 54.5 32Z",
            "M44 32A12 25 0 1 1 20 32A12 25 0 1 1 44 32ZM39.5 32A7.5 22 0 1 0 24.5 32A7.5 22 0 1 0 39.5 32ZM9 29.5H20V34.5H9ZM24.5 29.5H39.5V34.5H24.5ZM44 29.5H55V34.5H44Z"),
        _ => null,
    };
}
