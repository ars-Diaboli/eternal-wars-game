namespace EternalWars.Tools.Maps;

/// <summary>A map that ships with the game: its file's name, its recipe and which of the ways to stock it treats the starts most alike.</summary>
internal sealed record ShippedMap(string Key, Func<Composer> Recipe, int Lot);

/// <summary>The recipes of the shipped map files, one per file. A new map is a new recipe and a line here.</summary>
internal static partial class Atlas
{
    public static IReadOnlyList<ShippedMap> Maps { get; } =
    [
        new("harvest-vale", HarvestVale, 0),
        new("saltfen-causeway", SaltfenCauseway, 2),
        new("the-red-canyons", RedCanyons, 3),
        new("glacier-crown", GlacierCrown, 5),
        new("cinder-caldera", CinderCaldera, 17),
        new("the-old-wood", OldWood, 7),
        new("barrowlands", Barrowlands, 0),
        new("deepdelve", Deepdelve, 0),
        new("the-long-road", LongRoad, 14),
        new("shattered-coast", ShatteredCoast, 25),
        new("the-crownlands", Crownlands, 18),
        new("the-singing-stones", TundraStones, 2),
        new("the-dragons-graveyard", DragonsGraveyard, 1),
        new("the-drowned-kingdom", DrownedKingdom, 24),
        new("riverlands", Riverlands, 17),
        new("worlds-edge", WorldsEdge, 3),
    ];
}
