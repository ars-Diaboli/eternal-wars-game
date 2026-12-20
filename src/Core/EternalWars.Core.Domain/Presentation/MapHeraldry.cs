using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Charges on adventure flags (ADR-211, ADR-683). A town keeps its own arms after capture.
/// Other sites fly the remembered owner's starting arms. Never infer them from live holdings under fog.</summary>
public sealed class MapHeraldry(GameState state)
{
    private static readonly HashSet<MapObjectKind> FlagKinds =
        [MapObjectKind.Town, MapObjectKind.Mine, MapObjectKind.Dwelling, MapObjectKind.ResourceProvider];
    private readonly Dictionary<PlayerId, TownTypeId?> _preview = [];

    public static bool HasFlag(MapObjectKind kind) => FlagKinds.Contains(kind);

    public TownTypeId? Charge(KnownObject site)
    {
        if (site.Definition.Town.HasValue)
        {
            return site.Look.IsRandom ? null : site.Definition.Town;
        }

        if (!HasFlag(site.Definition.Kind) || site.Owner is not { } owner) return null;

        // The game view binds before start, when the players' factions have yet to be drawn.
        if (!state.IsStarted) return _preview.GetValueOrDefault(owner);
        for (var i = 0; i < state.Players.Count; i++)
        {
            if (state.Players[i].Id == owner) return state.Players[i].StartTown;
        }

        return null;
    }

    /// <summary>Editor only. Preview the first town by id, as at game start, unless its faction is still random.
    /// Returns the owners whose other flags need redrawing, including on the other level.</summary>
    public IReadOnlyList<PlayerId> RefreshPreview()
    {
        if (state.IsStarted) return [];
        var towns = state.ObjectsById<Town>();
        List<PlayerId>? changed = null;
        foreach (var player in state.Players)
        {
            var faction = FirstFaction(towns, player.Id);
            if (_preview.GetValueOrDefault(player.Id) != faction)
            {
                _preview[player.Id] = faction;
                (changed ??= []).Add(player.Id);
            }
        }

        return changed ?? [];
    }

    private static TownTypeId? FirstFaction(IReadOnlyList<Town> towns, PlayerId owner)
    {
        for (var i = 0; i < towns.Count; i++)
        {
            var town = towns[i];
            if (town.Owner == owner) return town.IsRandom ? (TownTypeId?)null : town.TownType;
        }

        return null;
    }
}
