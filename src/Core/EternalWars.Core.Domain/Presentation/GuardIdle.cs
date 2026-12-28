using EternalWars.Core.Domain.Creatures;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Fit skinned guards to the adventure map without changing their proportions.</summary>
public static class GuardIdle
{
    public static float Size(CreatureSize size) => size switch
    {
        CreatureSize.Large => 1.2f,
        CreatureSize.Medium => 1.05f,
        _ => 0.9f,
    };

    public static float Scale(float metresPerUnit, float height, float span) =>
        Math.Min(0.94f / metresPerUnit, Math.Min(1.48f / height, 1.78f / span));
}
