using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Generation;

/// <summary>What a pile of treasure is made of (ADR-418, <see cref="TreasurePiles"/>).</summary>
public enum PileKind
{
    /// <summary>Two to five resource piles.</summary>
    Resources,

    /// <summary>Two or three treasure chests.</summary>
    Chests,

    /// <summary>An artifact and up to three resource piles.</summary>
    Hoard,

    /// <summary>A spell scroll and up to two resource piles.</summary>
    Scrolls,

    /// <summary>One adventure-map object of <see cref="TreasureSites"/>.</summary>
    Site,

    /// <summary>One Pandora's Box (ADR-100).</summary>
    Box,

    /// <summary>One map marketplace (ADR-067).</summary>
    Marketplace,
}

/// <summary>
/// The pile table of the treasure stage (ADR-418, RMG-16): a band item is a pile of one to five objects that share its drawn value. Sites,
/// boxes and marketplaces are piles of one, which <see cref="TreasurePlacer"/> draws first (as <see cref="TreasurePlacer.SiteOdds"/>,
/// <see cref="TreasurePlacer.BoxOdds"/> and <see cref="TreasurePlacer.MarketplaceOdds"/> say); the rest is <see cref="Kind"/>'s. Values are
/// placeholders to tune (map density plan, step 6).
/// </summary>
public static class TreasurePiles
{
    /// <summary>A pile of chests needs at least this value.</summary>
    public const int ChestsFrom = 1500;

    /// <summary>A pile with a spell scroll needs at least this value.</summary>
    public const int ScrollsFrom = 2000;

    /// <summary>A hoard needs at least this value: an artifact's (<see cref="TreasurePlacer.ArtifactThreshold"/>).</summary>
    public const int HoardFrom = TreasurePlacer.ArtifactThreshold;

    /// <summary>The least a resource pile or chest of a pile is worth; a smaller rest adds no object.</summary>
    public const int MinShare = 250;

    /// <summary>The least a chest of a pile of chests is worth.</summary>
    public const int MinChest = 500;

    /// <summary>What a spell scroll of a level counts for in a pile (placeholder).</summary>
    public static int ScrollValue(int level) => 1500 * level;

    /// <summary>
    /// The kind of a pile that is no site, box or marketplace, one roll of four: from <see cref="HoardFrom"/> two rolls give a hoard, from
    /// <see cref="ScrollsFrom"/> one a scroll, from <see cref="ChestsFrom"/> one chests; the others resources.
    /// </summary>
    public static PileKind Kind(int value, GameRandom random)
    {
        ArgumentNullException.ThrowIfNull(random);
        return random.Next(4) switch
        {
            < 2 when value >= HoardFrom => PileKind.Hoard,
            2 when value >= ScrollsFrom => PileKind.Scrolls,
            3 when value >= ChestsFrom => PileKind.Chests,
            _ => PileKind.Resources,
        };
    }

    /// <summary>How many resource piles a pile of resources of <paramref name="value"/> has: two to five, each worth at least <see cref="MinShare"/>.</summary>
    public static int ResourceCount(int value, GameRandom random) => Math.Clamp(2 + random.Next(4), 1, Math.Max(1, value / MinShare));

    /// <summary>How many chests a pile of chests of <paramref name="value"/> has: two or three, each worth at least <see cref="MinChest"/>.</summary>
    public static int ChestCount(int value, GameRandom random) => Math.Clamp(2 + random.Next(2), 1, Math.Max(1, value / MinChest));

    /// <summary>How many resource piles the rest of a hoard or a scroll pile makes (up to <paramref name="most"/>); none for a rest below <see cref="MinShare"/>.</summary>
    public static int RestCount(int rest, int most, GameRandom random) => rest < MinShare ? 0 : Math.Clamp(1 + random.Next(most), 1, rest / MinShare);

    /// <summary>The highest scroll level (1–3) whose <see cref="ScrollValue"/> fits in two thirds of the value, at least 1.</summary>
    public static int ScrollLevel(int value) => Math.Clamp(value * 2 / 3 / ScrollValue(1), 1, Domain.Artifacts.ArtifactCatalog.MaxRolledScrollLevel);

    /// <summary>
    /// Shares <paramref name="total"/> out into <paramref name="parts"/> values that add up to it exactly, each within a quarter of an even
    /// share (the last takes what is left).
    /// </summary>
    public static IReadOnlyList<int> Split(int total, int parts, GameRandom random)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfLessThan(parts, 1);
        var shares = new List<int>(parts);
        var left = total;
        for (var i = 0; i < parts - 1; i++)
        {
            var even = left / (parts - i);
            var spread = even / 4;
            var share = Math.Max(1, even - spread + random.Next((2 * spread) + 1));
            shares.Add(share);
            left -= share;
        }

        shares.Add(left);
        return shares;
    }
}
