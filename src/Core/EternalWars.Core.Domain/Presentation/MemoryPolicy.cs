using System.Globalization;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// What the machine reports of its memory (ADR-558), in bytes, a negative number where it does not know: <paramref name="FreeBytes"/> the physical
/// memory a program can have without the system writing other memory to disk (Godot's <c>OS.get_memory_info()["free"]</c>), and
/// <paramref name="PhysicalBytes"/> all of it.
/// </summary>
public readonly record struct MachineMemory(long FreeBytes, long PhysicalBytes)
{
    /// <summary>A machine that reports nothing.</summary>
    public static MachineMemory Unknown { get; } = new(-1, -1);

    /// <summary>Whether the free memory is known.</summary>
    public bool IsKnown => FreeBytes >= 0;
}

/// <summary>
/// A kind of thing a view may keep loaded to spare a later wait (ADR-558): its name for the log, what one more of it costs of the main memory
/// (<paramref name="BytesEach"/>) and of the graphics card's (<paramref name="VideoBytesEach"/>, measured), and the most of it worth keeping.
/// </summary>
public sealed record MemoryUse(string Name, long BytesEach, int Most, long VideoBytesEach = 0);

/// <summary>The kinds of thing the game keeps by the <see cref="MemoryPolicy"/> (ADR-558).</summary>
public static class MemoryUses
{
    private const long Megabyte = 1024L * 1024;

    /// <summary>
    /// The town scene's layouts, one a town type (ADR-308, ADR-558): kept built out of the tree, so a switch to a person, or a town of another
    /// faction opened, finds its layout built. At most eight, a faction for each of eight players. Measured on the benchmark map and the layouts
    /// map's fully built towns, a layout holds 32–75 MB of video memory and 5–10 MB of the main memory as Godot counts it (the video memory comes
    /// out of the main memory on shared-memory graphics): set at 96 MB of video memory and 128 MB of main memory.
    /// </summary>
    public static MemoryUse TownLayouts { get; } = new("town layouts", BytesEach: 128 * Megabyte, Most: 8, VideoBytesEach: 96 * Megabyte);
}

/// <summary>
/// How many of a kind of thing the game keeps loaded (ADR-558): the memory setting's <see cref="Mode"/> on <see cref="Graphics"/> and on what the
/// <see cref="Machine"/> reports. <see cref="MemoryMode.KeepMore"/> keeps the most worth keeping, <see cref="MemoryMode.KeepLess"/> one; the default
/// <see cref="MemoryMode.Auto"/> keeps one on the Low graphics level (the level for weak machines) and on a machine that reports nothing, else as many
/// as leave <see cref="ReserveBytes"/> of the free memory to the rest of the game and the system, one at the least; and it loads one more to
/// keep only while the game's video memory leaves room under <see cref="VideoBudgetBytes"/> for it and for one more a screen may still have to
/// load (<see cref="HasVideoRoom"/>), letting one go once there is no room left for that one (<see cref="IsOverVideoBudget"/>), so what is kept
/// between the two stays (Godot counts memory let go a frame late, and some of it only once .NET collects). Engine-free: a view asks
/// <see cref="Keeps"/> with its <see cref="MemoryUse"/>, and the two video checks with the video memory in use when it asks; the app reads the
/// machine's free memory when a game begins and when the settings change.
/// </summary>
public sealed record MemoryPolicy(MemoryMode Mode, GraphicsQuality Graphics, MachineMemory Machine)
{
    /// <summary>The free memory <see cref="MemoryMode.Auto"/> leaves to what the game loads later (a battle, the other level) and to the system.</summary>
    public const long ReserveBytes = 2L * 1024 * 1024 * 1024;

    /// <summary>
    /// The most video memory <see cref="MemoryMode.Auto"/> lets the game hold with what it keeps: the town scene's budget for the whole game
    /// (ADR-308, <c>TownSceneBudget.VideoMemoryBytes</c>), so a town shown with the layouts kept stays within it.
    /// </summary>
    public const long VideoBudgetBytes = TownSceneBudget.VideoMemoryBytes;

    /// <summary>The policy of <paramref name="settings"/> (normalized) on a machine reporting <paramref name="machine"/>.</summary>
    public static MemoryPolicy Of(InterfaceSettings settings, MachineMemory machine)
    {
        var normalized = settings.Normalized();
        return new MemoryPolicy(normalized.Memory, normalized.Graphics, machine);
    }

    /// <summary>How many of <paramref name="use"/> to keep loaded: between one and its <see cref="MemoryUse.Most"/>.</summary>
    public int Keeps(MemoryUse use)
    {
        var most = Math.Max(1, use.Most);
        return Mode switch
        {
            MemoryMode.KeepMore => most,
            MemoryMode.KeepLess => 1,
            _ when Graphics == GraphicsQuality.Low || !Machine.IsKnown || use.BytesEach <= 0 => 1,
            _ => (int)Math.Clamp(1 + ((Machine.FreeBytes - ReserveBytes) / use.BytesEach), 1, most),
        };
    }

    /// <summary>
    /// Whether one more of <paramref name="use"/> may be loaded to keep while the game holds <paramref name="videoUsedBytes"/> of video memory:
    /// always with <see cref="MemoryMode.KeepMore"/>, never with <see cref="MemoryMode.KeepLess"/>, and with <see cref="MemoryMode.Auto"/> while it
    /// and one more after it stay within <see cref="VideoBudgetBytes"/> (a negative number, unknown, leaves room).
    /// </summary>
    public bool HasVideoRoom(MemoryUse use, long videoUsedBytes) => Mode switch
    {
        MemoryMode.KeepMore => true,
        MemoryMode.KeepLess => false,
        _ => videoUsedBytes < 0 || videoUsedBytes + (2 * use.VideoBytesEach) <= VideoBudgetBytes,
    };

    /// <summary>
    /// Whether the game holds more video memory than <see cref="MemoryMode.Auto"/> allows with what it keeps: no room left under
    /// <see cref="VideoBudgetBytes"/> for one more of <paramref name="use"/> past <paramref name="videoUsedBytes"/>, so one kept goes. Never with
    /// the other modes (Keep less keeps one, Keep more all), nor unknown.
    /// </summary>
    public bool IsOverVideoBudget(MemoryUse use, long videoUsedBytes) =>
        Mode == MemoryMode.Auto && videoUsedBytes >= 0 && videoUsedBytes + use.VideoBytesEach > VideoBudgetBytes;

    /// <summary>A line for the log: what is kept of <paramref name="use"/>, and why.</summary>
    public string Describe(MemoryUse use) => string.Create(
        CultureInfo.InvariantCulture,
        $"Memory ({Mode}, graphics {Graphics}, {(Machine.IsKnown ? $"{Machine.FreeBytes / (1024.0 * 1024 * 1024):0.0} GB free" : "free memory unknown")}): keeps {Keeps(use)} {use.Name}");
}
