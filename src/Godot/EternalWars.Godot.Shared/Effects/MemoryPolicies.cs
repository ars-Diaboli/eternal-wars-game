using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using Godot;

namespace EternalWars.Godot.Shared.Effects;

/// <summary>
/// The memory setting's policy (<see cref="MemoryPolicy"/>, ADR-558) on what this machine reports: its free and physical memory as Godot reads them
/// (<c>OS.get_memory_info()</c>; unknown where it reports -1).
/// </summary>
public static class MemoryPolicies
{
    /// <summary>The machine's memory now.</summary>
    public static MachineMemory Machine()
    {
        var info = OS.GetMemoryInfo();
        long Of(string key) => info.TryGetValue(key, out var value) ? value.AsInt64() : -1;
        return new MachineMemory(Of("free"), Of("physical"));
    }

    /// <summary>The policy of <paramref name="settings"/> on this machine, its memory read now.</summary>
    public static MemoryPolicy Of(InterfaceSettings settings) => MemoryPolicy.Of(settings, Machine());
}
