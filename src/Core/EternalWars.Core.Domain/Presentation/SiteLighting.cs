using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Motion codes shared with site_light.gdshader. Smoke reuses the chimney batch.</summary>
public enum SiteMotion { Lantern, Crystal, Votive, Portal, Furnace, Spray, Petals, Smoke }

/// <summary>One source in the authored building's coordinates, before its footprint fit and turn (ADR-639).</summary>
public readonly record struct SiteLight(float X, float Y, float Z, float Radius, uint Rgb, SiteMotion Motion = SiteMotion.Lantern);

/// <summary>Static anchors for the model actually drawn. No owner, guard, live object or visit state is needed.</summary>
public static class SiteLighting
{
    private const uint Amber = 0xffaa43;
    private const uint Coal = 0xff591b;
    private const uint Ruby = 0xff2542;

    private static readonly Dictionary<(string Id, string? Variant), SiteLight[]> Lights = Build();

    public static ReadOnlySpan<SiteLight> For(string id, string? variant = null) =>
        Lights.GetValueOrDefault((id, variant)) ?? Lights.GetValueOrDefault((id, null));

    private static SiteLight Smoke(float x, float y, float z) => new(x, y, z, 0, 0, SiteMotion.Smoke);

    private static SiteLight[] Pair(float x, float y, float z, float radius, uint color, SiteMotion motion = SiteMotion.Lantern) =>
        [new(-x, y, z, radius, color, motion), new(x, y, z, radius, color, motion)];

    private static Dictionary<(string, string?), SiteLight[]> Build()
    {
        Dictionary<(string, string?), SiteLight[]> sites = [];
        // The paired lanterns flank the same gate in all eight wall rings (site_towns.py).
        foreach (var (town, color) in new (string, uint)[]
        {
            (TownIds.Haven, 0xffc15e), (TownIds.Sylvan, 0xffb94a), (TownIds.Academy, 0x79cfff),
            (TownIds.Necropolis, 0x45e6fa), (TownIds.Inferno, Coal), (TownIds.Dungeon, 0xb879ff),
            (TownIds.Stronghold, Amber), (TownIds.SwampBestiary, 0x51e6c8),
        })
        {
            var lamps = Pair(.68f, .92f, 1.94f, 1.46f, color);
            sites[(BuiltInMapObjects.TownId(town), null)] = town == TownIds.Inferno
                ? [.. lamps, new(-1.179f, 2.12f, -.204f, 1.47f, Coal, SiteMotion.Furnace)] : lamps;
            if (town is TownIds.Dungeon or TownIds.Necropolis or TownIds.SwampBestiary or TownIds.Sylvan)
            {
                // Inner lamps on either side of the open market aisle (site_markets.py).
                sites[(BuiltInMapObjects.Marketplace, town)] = Pair(.638f, .88f, .571f, 1.16f, color);
            }
        }

        // Inn thresholds and the brewhouses with an actual chimney (site_inns.py, site_village.py).
        SiteLight door = new(0, .54f, -.065f, 1.21f, Amber);
        foreach (var style in RegionalArchitecture.Styles(BuiltInMapObjects.MapTavern))
        {
            sites[(BuiltInMapObjects.MapTavern, style)] = style switch
            {
                TownIds.Haven => [door, Smoke(-.943f, 1.892f, -.593f)],
                TownIds.Inferno => [door, Smoke(-.09f, 2.056f, -.534f), new(-.682f, 1.78f, -.534f, .8f, Coal, SiteMotion.Furnace)],
                _ => [door],
            };
        }

        sites[(BuiltInMapObjects.MapTavern, null)] = [new(0, .82f, -.03f, 1.37f, Amber), Smoke(-.838f, 1.853f, -.59f)];
        sites[(BuiltInMapObjects.WarMachineFactory, null)] =
            [new(-.54f, .46f, -.11f, 1.12f, Coal, SiteMotion.Furnace), Smoke(-1.167f, 1.98f, -.503f)];

        // Braziers on the individual recruitment lodges (site_lodges.py).
        sites[(BuiltInMapObjects.Dwelling, TownIds.Academy)] = Pair(.689f, .48f, .608f, .8f, 0x8adaff);
        sites[(BuiltInMapObjects.Dwelling, TownIds.Necropolis)] = Pair(.71f, .73f, .671f, .94f, 0x65e9fa);
        sites[(BuiltInMapObjects.Dwelling, TownIds.Inferno)] = Pair(.754f, .59f, .702f, .93f, Coal, SiteMotion.Furnace);
        sites[(BuiltInMapObjects.Dwelling, TownIds.Conflux)] =
            [new(-.768f, .54f, .59f, .85f, 0xff8b38, SiteMotion.Furnace), new(.768f, .54f, .59f, .85f, 0x7de9ff)];
        sites[(BuiltInMapObjects.Dwelling, TownIds.DragonUtopia)] = Pair(.751f, .62f, .642f, .89f, Amber, SiteMotion.Furnace);

        // A water wheel has sixteen paddles and a built-in race, even away from a river.
        SiteLight lodge = new(.776f, .435f, .014f, .92f, Amber);
        sites[(BuiltInMapObjects.Windmill, null)] = [lodge];
        sites[(BuiltInMapObjects.WaterWheel, null)] = [lodge, new(-.49f, .074f, .61f, 1f, 0xb2eeff, SiteMotion.Spray)];
        sites[(BuiltInMapObjects.MysticalGarden, null)] = [new(-.37f, 1.24f, -.42f, 1f, 0xffc766, SiteMotion.Petals)];
        foreach (var resource in Enum.GetValues<ResourceType>()) sites[(BuiltInMapObjects.WarehouseId(resource), null)] = [lodge];

        // Working furnaces and exposed crystals. An abandoned pit has no fire or lantern.
        sites[(BuiltInMapObjects.MineId(ResourceType.Ore), null)] = [new(-.32f, .61f, .027f, 1.09f, Amber)];
        sites[(BuiltInMapObjects.MineId(ResourceType.Sulfur), null)] = [new(.803f, .26f, .407f, 1.14f, Coal, SiteMotion.Furnace)];
        sites[(BuiltInMapObjects.MineId(ResourceType.Mercury), null)] = [new(.705f, .38f, .85f, 1.19f, Coal, SiteMotion.Furnace)];
        sites[(BuiltInMapObjects.MineId(ResourceType.Crystal), null)] =
            [new(-.87f, .68f, -.09f, 1f, Ruby, SiteMotion.Crystal), new(.21f, .28f, .33f, .86f, Ruby, SiteMotion.Crystal)];
        sites[(DepositRules.Id(ResourceType.Crystal), null)] = Pair(.56f, .3f, .64f, .94f, Ruby, SiteMotion.Crystal);

        // The illuminated book and the three tints of the tilted portal (site_sacred.py).
        for (var level = 1; level <= 3; level++)
        {
            var jewel = level switch { 1 => 0x70edffu, 2 => 0x649bffu, _ => 0xdb85ffu };
            sites[(BuiltInMapObjects.ShrineId(level), null)] =
                [new(-.48f, .72f, .36f, 1.15f, jewel, SiteMotion.Votive), new(-.48f, .39f, .69f, .63f, Amber)];
        }

        foreach (var id in new[] { BuiltInMapObjects.OneWayMonolithEntrance, BuiltInMapObjects.OneWayMonolithExit, BuiltInMapObjects.TwoWayMonolith })
        {
            var hue = id == BuiltInMapObjects.OneWayMonolithEntrance ? 0xd354ffu :
                id == BuiltInMapObjects.OneWayMonolithExit ? 0xb599ffu : 0x995cffu;
            sites[(id, null)] = [new(0, .79f, -.49f, 1.37f, hue, SiteMotion.Portal)];
        }

        return sites;
    }
}
