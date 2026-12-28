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
        // Match the gate braziers and actual chimney mouths in site_town_*.py.
        void Town(string id, uint color, float x, float y, float z, params SiteLight[] effects) =>
            sites[(BuiltInMapObjects.TownId(id), null)] = [.. Pair(x, y, z, 1.46f, color), .. effects];

        Town(TownIds.Haven, 0xffc15e, .68f, .93f, 1.87f, Smoke(1.738f, 1.952f, .667f));
        Town(TownIds.Sylvan, 0xffb94a, .568f, 1.144f, 1.803f);
        Town(TownIds.Academy, 0x79cfff, .68f, .93f, 1.87f, Smoke(2.26f, 1.504f, -.186f));
        Town(TownIds.Necropolis, 0x45e6fa, .845f, 1.47f, 1.683f);
        Town(TownIds.Inferno, Coal, .68f, .93f, 1.87f, Smoke(-2.231f, 2.198f, .526f),
            Smoke(-1.341f, 2.032f, .526f), new SiteLight(-.544f, 2.58f, -1.128f, 1.47f, Coal, SiteMotion.Furnace));
        Town(TownIds.Dungeon, 0xffae51, .778f, 1.19f, 2.883f);
        Town(TownIds.Stronghold, Amber, 1.09f, 1.275f, 2.3f, Smoke(-2.164f, 1.976f, -1.166f));
        Town(TownIds.SwampBestiary, 0x51e6c8, .698f, 1.116f, 1.903f);

        // Common roadside buildings in site_roadside.py, including the chimney mouth.
        sites[(BuiltInMapObjects.MapTavern, null)] = [new(.362f, .973f, .746f, 1.31f, Amber), Smoke(-.595f, 2.004f, -.462f)];
        sites[(BuiltInMapObjects.Marketplace, null)] = Pair(.236f, .77f, .789f, 1.13f, Amber);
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

        // The open book sits below the school relief. Keep motes over the lectern, clear of the rider.
        void Shrine(string id, uint color) =>
            sites[(id, null)] = [new(0, .56f, -.21f, .74f, color, SiteMotion.Votive)];

        for (var level = 1; level <= ShrineRules.Levels; level++)
        {
            Shrine(BuiltInMapObjects.ShrineId(level), level switch { 1 => 0x70edffu, 2 => 0x649bffu, _ => 0xdb85ffu });
            Shrine(BuiltInMapObjects.ShrineId(level, TownIds.Haven), 0xffd76b);
            Shrine(BuiltInMapObjects.ShrineId(level, TownIds.Sylvan), 0xb5ed55);
            Shrine(BuiltInMapObjects.ShrineId(level, TownIds.Academy), 0x73deff);
            Shrine(BuiltInMapObjects.ShrineId(level, TownIds.Necropolis), 0x8cfaba);
            Shrine(BuiltInMapObjects.ShrineId(level, TownIds.Inferno), 0xff6321);
            Shrine(BuiltInMapObjects.ShrineId(level, TownIds.Dungeon), 0xd08dff);
        }

        sites[(BuiltInMapObjects.WarcrySiteId(3), null)] = Pair(.995f, 1.10f, .45f, .76f, Coal, SiteMotion.Furnace);
        sites[(BuiltInMapObjects.TownGate, null)] = [new(0, 1.1f, -.49f, 1.82f, 0x41caff, SiteMotion.Portal)];

        foreach (var id in new[] { BuiltInMapObjects.OneWayMonolithEntrance, BuiltInMapObjects.OneWayMonolithExit, BuiltInMapObjects.TwoWayMonolith })
        {
            var hue = id == BuiltInMapObjects.OneWayMonolithEntrance ? 0xd354ffu :
                id == BuiltInMapObjects.OneWayMonolithExit ? 0xb599ffu : 0x995cffu;
            sites[(id, null)] = [new(0, .79f, -.49f, 1.37f, hue, SiteMotion.Portal)];
        }

        return sites;
    }
}
