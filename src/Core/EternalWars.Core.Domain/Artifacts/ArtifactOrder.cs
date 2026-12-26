using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Artifacts;

/// <summary>How the hero and exchange screens sort a backpack's view (HXS-9, ADR-407).</summary>
public enum BackpackSort
{
    /// <summary>By slot in paper-doll order, then rarity, then name.</summary>
    Slot,

    /// <summary>By rarity (relics, set pieces, major, minor, treasure), then value, then name.</summary>
    Tier,

    /// <summary>Most valuable first (<see cref="ArtifactValue"/>), then name.</summary>
    Value,

    /// <summary>The last one carried first.</summary>
    Newest,
}

/// <summary>
/// The backpack's view order (HXS-9, ADR-407): which of its places the screen shows, in what order. It never changes the backpack, whose own
/// order is the order things were carried in; artifacts equal under the sort keep that order.
/// </summary>
public static class ArtifactOrder
{
    /// <summary>
    /// The places of <paramref name="backpack"/> (indices into it) in the order of <paramref name="sort"/>; with <paramref name="slot"/>, only
    /// the artifacts worn in that slot (the filter by a doll slot).
    /// </summary>
    public static IReadOnlyList<int> Of(ArtifactCatalog catalog, IReadOnlyList<Common.ArtifactId> backpack, BackpackSort sort, ArtifactSlot? slot = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(backpack);
        var places = Enumerable.Range(0, backpack.Count)
            .Select(i => (Index: i, Artifact: catalog.Get(backpack[i])))
            .Where(p => slot is null || p.Artifact.Slot == slot)
            .ToList();
        var sorted = sort switch
        {
            BackpackSort.Slot => places.OrderBy(p => p.Artifact.Slot).ThenBy(p => ArtifactRarities.Rank(ArtifactRarities.Of(p.Artifact))).ThenBy(p => Texts.Shown(p.Artifact.Name), Texts.Order),
            BackpackSort.Tier => places.OrderBy(p => ArtifactRarities.Rank(ArtifactRarities.Of(p.Artifact))).ThenByDescending(p => ArtifactValue.Of(catalog, p.Artifact))
                .ThenBy(p => Texts.Shown(p.Artifact.Name), Texts.Order),
            BackpackSort.Value => places.OrderByDescending(p => ArtifactValue.Of(catalog, p.Artifact)).ThenBy(p => Texts.Shown(p.Artifact.Name), Texts.Order),
            _ => places.OrderByDescending(p => p.Index),
        };
        return [.. sorted.Select(p => p.Index)];
    }
}
