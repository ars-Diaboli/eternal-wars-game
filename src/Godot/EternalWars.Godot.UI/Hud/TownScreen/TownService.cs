using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// A quick button in the town's service grid, in display order. The key, icon and buildings that enable the service
/// are shared by the toolbar, keyboard shortcuts and town plots. Hall and Recruitment are always available (ADR-435).
/// </summary>
internal sealed record TownService(TownKey Key, UiIcon Icon, params BuildingId[] Buildings)
{
    internal static readonly IReadOnlyDictionary<TownWindow, TownService> Quick = new Dictionary<TownWindow, TownService>
    {
        [TownWindow.Hall] = new(TownKey.Hall, UiIcon.TownHall),
        [TownWindow.Recruitment] = new(TownKey.Recruitment, UiIcon.Recruit),
        [TownWindow.Guild] = new(TownKey.Guild, UiIcon.MageGuild, BuiltInBuildings.MageGuild, BuiltInBuildings.WarLodge),
        [TownWindow.Tavern] = new(TownKey.Tavern, UiIcon.Tavern, BuiltInBuildings.Tavern),
        [TownWindow.Marketplace] = new(TownKey.Marketplace, UiIcon.Marketplace, BuiltInBuildings.Marketplace),
        [TownWindow.Blacksmith] = new(TownKey.Blacksmith, UiIcon.Blacksmith, BuiltInBuildings.Blacksmith),
        [TownWindow.Fort] = new(TownKey.Fort, UiIcon.TownFort, BuiltInBuildings.Fort),
        [TownWindow.Caravan] = new(TownKey.Caravan, UiIcon.Caravan, BuiltInBuildings.Caravan),
    };

    private static readonly Dictionary<BuildingId, TownWindow> Windows = Quick
        .SelectMany(pair => pair.Value.Buildings.Select(id => (Building: id, Window: pair.Key)))
        .ToDictionary(pair => pair.Building, pair => pair.Window);

    /// <summary>The Hall opens from its own plot too. The Transformer has a plot and a button only after construction.</summary>
    internal static TownWindow? WindowOf(BuildingId building) => building.Value switch
    {
        BuiltInBuildings.TownHall => TownWindow.Hall,
        UndeadTransformer.Building => TownWindow.Transformer,
        _ => Windows.TryGetValue(building, out var window) ? window : null,
    };
}
