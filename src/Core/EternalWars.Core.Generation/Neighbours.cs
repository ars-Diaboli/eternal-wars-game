using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Generation;

/// <summary>
/// The eight steps to a tile's neighbours as offsets, in the order of <see cref="DirectionExtensions.All"/> (north, then clockwise), for the
/// stages' inner loops: an array walked by index, where the directions' list goes through an enumerator (ADR-537). A loop whose result
/// depends on the order of the neighbours keeps it.
/// </summary>
internal static class Neighbours
{
    public static readonly (int Dx, int Dy)[] Eight = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)];

    /// <summary>
    /// The tile's eight neighbours in that order: what <c>DirectionExtensions.All.Select(p.Step)</c> gives, without binding a delegate to the
    /// position (which boxes it and costs more than the walk).
    /// </summary>
    public static IEnumerable<MapPosition> Of(MapPosition p)
    {
        foreach (var (dx, dy) in Eight)
        {
            yield return p.Offset(dx, dy);
        }
    }
}
