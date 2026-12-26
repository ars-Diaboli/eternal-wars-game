namespace EternalWars.Core.Domain.Towns;

/// <summary>ADR-030. Each built line uses one slot, and each unrepresented tier still needs one.</summary>
public readonly record struct DwellingCapacity(int Remaining, IReadOnlyList<int> MissingTiers)
{
    public bool Fits => MissingTiers.Count <= Remaining;

    /// <summary>Supply one tier per built dwelling, including alternatives but counting upgrades once.</summary>
    public static DwellingCapacity Evaluate(IEnumerable<int> tiers, IEnumerable<int> builtTiers)
    {
        var missing = tiers.ToHashSet();
        var remaining = TownRules.MaxDwellings;
        foreach (var tier in builtTiers)
        {
            missing.Remove(tier);
            remaining--;
        }

        return new DwellingCapacity(remaining, missing.Order().ToArray());
    }
}
