using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The colour grade the adventure map's picture is drawn through (ADR-488): a little warmer, cooler, greener or paler by the ground the camera
/// looks at, mixed by the terrains' shares (<see cref="TerrainMix"/>), so a desert reads hot, snow cold, a swamp sickly and cursed lands
/// drained. Looks only. Each grade stays small; <see cref="Neutral"/> changes nothing.
/// </summary>
/// <param name="Warmth">Positive: towards orange; negative: towards blue (−1 … 1, a few hundredths in use).</param>
/// <param name="Tint">Positive: towards green; negative: towards magenta.</param>
/// <param name="Saturation">1 keeps the colours; less drains them, more deepens them.</param>
/// <param name="Contrast">1 keeps the contrast.</param>
/// <param name="Lift">Added to the shadows (positive: hazier, negative: deeper).</param>
public sealed record ColourGrade(float Warmth, float Tint, float Saturation, float Contrast, float Lift)
{
    public static ColourGrade Neutral { get; } = new(0f, 0f, 1f, 1f, 0f);

    /// <summary>The underground: cool, a little drained, deep shadows.</summary>
    public static ColourGrade Underground { get; } = new(-0.05f, 0f, 0.88f, 1.06f, -0.01f);

    /// <summary>The grade of one terrain.</summary>
    public static ColourGrade Of(TerrainType terrain) => terrain switch
    {
        TerrainType.Grass => new(0.01f, 0.015f, 1.06f, 1.02f, 0f),
        TerrainType.ForestFloor => new(0f, 0.025f, 1.04f, 1.04f, -0.005f),
        TerrainType.Dirt or TerrainType.Rough => new(0.03f, 0f, 1.02f, 1.02f, 0f),
        TerrainType.Sand or TerrainType.Beach => new(0.06f, -0.005f, 1.05f, 1.03f, 0.01f),
        TerrainType.Wasteland => new(0.05f, -0.01f, 0.92f, 1.04f, 0.005f),
        TerrainType.Lava => new(0.08f, -0.02f, 1.08f, 1.08f, -0.01f),
        TerrainType.Snow or TerrainType.Ice => new(-0.06f, 0f, 0.92f, 1.03f, 0.01f),
        TerrainType.Tundra or TerrainType.StoneCircles => new(-0.02f, -0.005f, 0.95f, 1.03f, 0f),
        TerrainType.Highlands or TerrainType.RockyGround or TerrainType.Rock => new(-0.01f, 0f, 0.97f, 1.04f, 0f),
        TerrainType.Swamp => new(-0.01f, 0.04f, 0.9f, 1.02f, 0.005f),
        TerrainType.CursedLands => new(-0.02f, -0.02f, 0.78f, 1.08f, -0.01f),
        TerrainType.CoalMine => new(-0.01f, 0f, 0.85f, 1.06f, -0.01f),
        TerrainType.Subterranean => Underground,
        TerrainType.Water or TerrainType.ShallowWater => new(-0.02f, 0.005f, 1.04f, 1.01f, 0f),
        _ => Neutral,
    };

    /// <summary>The grade of the ground in <paramref name="mix"/>, each terrain's grade weighed by its share; the underground's on level 1 and below.</summary>
    public static ColourGrade For(TerrainMix mix)
    {
        if (mix.Shares.Count == 0)
        {
            return mix.Level > 0 ? Underground : Neutral;
        }

        var surface = new ColourGrade(
            mix.Sum(t => Of(t).Warmth), mix.Sum(t => Of(t).Tint), mix.Sum(t => Of(t).Saturation), mix.Sum(t => Of(t).Contrast), mix.Sum(t => Of(t).Lift));
        return mix.Level > 0 ? surface.Towards(Underground, 0.6f) : surface;
    }

    /// <summary>The grade a share <paramref name="t"/> of the way to <paramref name="other"/>.</summary>
    public ColourGrade Towards(ColourGrade other, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new(
            Warmth + ((other.Warmth - Warmth) * t), Tint + ((other.Tint - Tint) * t), Saturation + ((other.Saturation - Saturation) * t),
            Contrast + ((other.Contrast - Contrast) * t), Lift + ((other.Lift - Lift) * t));
    }

    /// <summary>Whether two grades differ by less than <paramref name="epsilon"/> in every part (the picture need not be graded again).</summary>
    public bool Near(ColourGrade other, float epsilon = 0.002f) =>
        Math.Abs(Warmth - other.Warmth) < epsilon && Math.Abs(Tint - other.Tint) < epsilon && Math.Abs(Saturation - other.Saturation) < epsilon
        && Math.Abs(Contrast - other.Contrast) < epsilon && Math.Abs(Lift - other.Lift) < epsilon;

    /// <summary>The colour <paramref name="colour"/> (linear 0–1) becomes through this grade: what the grade's lookup table holds.</summary>
    public Rgb Apply(Rgb colour)
    {
        var (r, g, b) = (colour.R, colour.G, colour.B);
        r += Warmth;
        b -= Warmth;
        g += Tint;
        r -= Tint * 0.5f;
        b -= Tint * 0.5f;
        var luma = (0.2126f * r) + (0.7152f * g) + (0.0722f * b);
        (r, g, b) = (luma + ((r - luma) * Saturation), luma + ((g - luma) * Saturation), luma + ((b - luma) * Saturation));
        (r, g, b) = (0.5f + ((r - 0.5f) * Contrast), 0.5f + ((g - 0.5f) * Contrast), 0.5f + ((b - 0.5f) * Contrast));
        (r, g, b) = (r + (Lift * (1f - r)), g + (Lift * (1f - g)), b + (Lift * (1f - b)));
        return new(Math.Clamp(r, 0f, 1f), Math.Clamp(g, 0f, 1f), Math.Clamp(b, 0f, 1f));
    }
}
