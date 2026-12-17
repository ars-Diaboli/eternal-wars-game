namespace EternalWars.Core.Domain.Artifacts;

/// <summary>
/// How an artifact's tile is tinted (ADR-596). The views colour treasure silver-white, minor blue, major yellow, relic
/// orange and a set's piece green.
/// </summary>
public enum ArtifactRarity
{
    Minor,
    Major,

    /// <summary>The relic tier, an assembled relic and the Grail.</summary>
    Relic,

    /// <summary>A piece of a set, whatever its tier, so a set reads as one family.</summary>
    SetPiece,
    Treasure,
}

public static class ArtifactRarities
{
    /// <summary>A set's piece first, then an assembled relic or the Grail as a relic, then the tier (a spell scroll takes its tier's).</summary>
    public static ArtifactRarity Of(ArtifactDefinition artifact)
    {
        ArgumentNullException.ThrowIfNull(artifact);
        if (artifact.Set is not null)
        {
            return ArtifactRarity.SetPiece;
        }

        if (artifact.IsAssembled || artifact.IsGrail)
        {
            return ArtifactRarity.Relic;
        }

        return Of(artifact.Tier);
    }

    /// <summary>The colour family of an unresolved pickup in the editor.</summary>
    public static ArtifactRarity Of(ArtifactTier tier) => tier switch
    {
        ArtifactTier.Relic => ArtifactRarity.Relic,
        ArtifactTier.Major => ArtifactRarity.Major,
        ArtifactTier.Treasure => ArtifactRarity.Treasure,
        _ => ArtifactRarity.Minor,
    };

    /// <summary>The rarity of the catalog's artifact (an inscribed scroll as its blank one).</summary>
    public static ArtifactRarity Of(ArtifactCatalog catalog, Common.ArtifactId artifact)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        return Of(catalog.Get(artifact));
    }

    /// <summary>The order of the backpack's tier sort (<see cref="ArtifactOrder"/>): relics, set pieces, major, minor, treasure.</summary>
    internal static int Rank(ArtifactRarity rarity) => rarity switch
    {
        ArtifactRarity.Relic => 0,
        ArtifactRarity.SetPiece => 1,
        ArtifactRarity.Major => 2,
        ArtifactRarity.Treasure => 4,
        _ => 3,
    };
}
