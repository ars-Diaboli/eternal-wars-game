using EternalWars.Core.Domain.Artifacts;
using Godot;

namespace EternalWars.Godot.Shared.Art;

/// <summary>One sRGB palette for inventory rims and adventure map light (ADR-592).</summary>
public static class ArtifactColours
{
    public static event Action? Changed;

    public static bool HighContrast
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Changed?.Invoke();
            }
        }
    }

    public static Color Of(ArtifactRarity rarity) => rarity switch
    {
        ArtifactRarity.Treasure => HighContrast ? Colors.White : new(0.84f, 0.86f, 0.89f),
        ArtifactRarity.Minor => HighContrast ? new(0.62f, 0.76f, 1f) : new(0.42f, 0.6f, 1f),
        ArtifactRarity.Major => HighContrast ? new(1f, 0.95f, 0.52f) : new(0.98f, 0.86f, 0.32f),
        ArtifactRarity.Relic => HighContrast ? new(1f, 0.74f, 0.4f) : new(1f, 0.58f, 0.18f),
        ArtifactRarity.SetPiece => HighContrast ? new(0.62f, 1f, 0.62f) : new(0.38f, 0.86f, 0.4f),
        _ => throw new ArgumentOutOfRangeException(nameof(rarity)),
    };
}
