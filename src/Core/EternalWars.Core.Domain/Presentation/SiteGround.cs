using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Ground treatment follows the remembered object, including older footprints (ADR-810).</summary>
public enum SiteGround { None, Loose, Foundation }

public static class SiteGrounding
{
    private static readonly Dictionary<MapObjectKind, SiteGround> Exceptions = new()
    {
        [MapObjectKind.Dwelling] = SiteGround.None,
        [MapObjectKind.PandorasBox] = SiteGround.Loose,
    };

    public static SiteGround For(MapObjectDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (MapLayers.Of(definition.Kind) != MapLayer.Objects) return SiteGround.None;
        if (Exceptions.TryGetValue(definition.Kind, out var treatment)) return treatment;
        return definition.IsPickup ? SiteGround.Loose : SiteGround.Foundation;
    }
}
