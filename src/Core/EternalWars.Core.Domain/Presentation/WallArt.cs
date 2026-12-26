using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>One straight segment per blocked cell. The editor's saved variant keys still select the masonry and footprint.</summary>
public sealed record WallArt(string Texture, float Angle, IReadOnlyList<(int X, int Z)> Cells)
{
    public const string Segment = "scenery_wall_segment";

    // The local X axis must reach the next cell centre even on a diagonal.
    public float SegmentLength => Cells[0].X == Cells[^1].X || Cells[0].Z == Cells[^1].Z ? 1f : MathF.Sqrt(2f);

    private static readonly Dictionary<string, WallArt> Walls = SceneryVariants.All
        .Where(v => v.Row.StartsWith("scenery.wall.", StringComparison.Ordinal))
        .ToDictionary(v => v.Model, Build, StringComparer.Ordinal);

    public static WallArt? For(string variant) => Walls.GetValueOrDefault(variant);

    private static WallArt Build(SceneryVariant variant)
    {
        var cells = variant.Definition.Footprint.OccupiedCells.Select(c => (X: c.Dx, Z: c.Dy)).ToArray();
        var angle = MathF.Atan2(cells[^1].Z - cells[0].Z, cells[^1].X - cells[0].X);
        var biome = variant.Model[(variant.Model.LastIndexOf('_') + 1)..];
        return new WallArt($"textures/crag_{biome}.png", angle, cells);
    }
}
