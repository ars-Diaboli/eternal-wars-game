using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Godot.Shared.Map;

public partial class MapObjectsView
{
    private OpeningObjectIndex? _openingIndex;
    private void PrioritizeOpening(CornerArea area, IReadOnlyList<KnownObject> initial)
    {
        _openingIndex = new(GetViewport(), _context.State.Map, initial, Find, id => _drawn.ContainsKey(id), Add);
        PrioritizeArea(area);
    }
    internal void PrioritizeArea(CornerArea area) => _openingIndex?.Prioritize(area);
    internal bool DrawPriority(ulong deadline) => _openingIndex?.DrawUntil(deadline) == true;
    private void CompleteBinding() { RebuildAll(); _openingIndex = null; }
}