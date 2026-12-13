using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// The town layouts <see cref="TownScene3D"/> keeps built besides the one used last (ADR-558), out of the tree, the one used last first, by the
/// memory setting's policy (<see cref="Policy"/>, <c>MemoryUses.TownLayouts</c>): at most <see cref="Most"/> with the one used last, one more loaded
/// to keep only while the video memory leaves room (<see cref="RoomForAnother"/>), and one let go each time a layout is used while the video memory
/// leaves no room for one more to load (<c>MemoryPolicy.IsOverVideoBudget</c>). A layout let go takes its meshes and pictures out of video memory at once (ADR-308).
/// </summary>
internal sealed class KeptTownLayouts(Action<TownLayout> dropped)
{
    private readonly List<TownLayout> _kept = [];

    /// <summary>The memory setting's policy; one layout (the one used last) until the app sets it.</summary>
    public MemoryPolicy Policy { get; private set; } = new(MemoryMode.KeepLess, GraphicsQuality.High, MachineMemory.Unknown);

    /// <summary>How many layouts stay built at most, the one used last with them: one keeps only that one (ADR-308).</summary>
    public int Most { get; private set; } = 1;

    public int Count => _kept.Count;

    /// <summary>The town types kept, the one used last first.</summary>
    public IEnumerable<string> Types => _kept.Select(k => k.Type);

    /// <summary>Whether the video memory leaves room for one more layout.</summary>
    public bool RoomForAnother => Policy.HasVideoRoom(MemoryUses.TownLayouts, VideoUsed());

    /// <summary>The video memory the game holds now, as the renderer counts it.</summary>
    public static long VideoUsed() => (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed);

    /// <summary>Sets the policy; the scene trims what it keeps after.</summary>
    public void Set(MemoryPolicy policy)
    {
        Policy = policy;
        Most = Math.Max(1, policy.Keeps(MemoryUses.TownLayouts));
    }

    /// <summary>The kept layout of <paramref name="townType"/>, if any.</summary>
    public TownLayout? Find(string townType) => _kept.Find(k => k.Type == townType);

    /// <summary>Takes <paramref name="layout"/> out of the kept ones (it becomes the one used last).</summary>
    public void Take(TownLayout layout) => _kept.Remove(layout);

    /// <summary>Keeps <paramref name="layout"/>, out of the tree, as the one used last of those kept.</summary>
    public void Keep(TownLayout layout) => _kept.Insert(0, layout);

    /// <summary>
    /// Lets go of the layouts used longest ago past <see cref="Most"/> (<paramref name="withLast"/>: whether a layout used last counts too), and of
    /// one more while the video memory leaves no room under the policy's budget for one more to load (the count lags a frame behind).
    /// </summary>
    public void Trim(bool withLast)
    {
        while (_kept.Count > 0 && (withLast ? 1 : 0) + _kept.Count > Most)
        {
            DropOldest();
        }

        if (_kept.Count > 0 && Policy.IsOverVideoBudget(MemoryUses.TownLayouts, VideoUsed()))
        {
            DropOldest();
        }
    }

    /// <summary>The kept layout used longest ago goes, if any.</summary>
    public void DropOldest()
    {
        if (_kept.Count == 0)
        {
            return;
        }

        var gone = _kept[^1];
        _kept.RemoveAt(_kept.Count - 1);
        dropped(gone);
        if (gone.Root.GetParent() is null)
        {
            gone.Root.Free(); // out of the tree: its meshes and pictures go now, before another layout loads
        }
        else
        {
            gone.Root.QueueFree();
        }
    }

    /// <summary>Every kept layout goes (the scene leaves the tree; nothing is freed in a queue at exit).</summary>
    public void Clear()
    {
        foreach (var kept in _kept)
        {
            kept.Root.Free();
        }

        _kept.Clear();
    }
}
