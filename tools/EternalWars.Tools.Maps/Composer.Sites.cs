using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Generation;

namespace EternalWars.Tools.Maps;

/// <summary>The places a recipe names: towns, mines, sites, guards and signs.</summary>
internal sealed partial class Composer
{
    /// <summary>
    /// An object of the catalogue with its top-left cell as near (<paramref name="x"/>, <paramref name="y"/>) as it fits.
    /// <paramref name="make"/> fills in what the plain object lacks.
    /// </summary>
    public Placed? Put(string id, int x, int y, Func<MapObjectDocument, MapObjectDocument>? make = null, int reach = 7) =>
        Put(Plot(id), x, y, make, reach);

    private Placed? Put(MapObjectDefinition definition, int x, int y, Func<MapObjectDocument, MapObjectDocument>? make, int reach)
    {
        foreach (var at in Outwards(new MapPosition(x, y, Level), reach))
        {
            if (Fits(definition, at))
            {
                return Add(definition, at, make);
            }
        }

        Problems.Add($"No room for {definition.Id} near {x}, {y} on level {Level}.");
        return null;
    }

    /// <summary>A town with its middle top cell's corner at the cell given; the ground under and before it is made walkable.</summary>
    public Placed Town(string? type, int x, int y, string name, int? owner = null, int garrison = 0, string[]? troops = null, string[]? built = null)
    {
        var definition = Content.Objects.Get(BuiltInMapObjects.TownId(type ?? TownIds.Haven));
        var at = new MapPosition(x, y, Level);
        MakeRoom(at, definition.Footprint.Width, definition.Footprint.Height + 3);
        var town = new TownTypeId(type ?? TownIds.Haven);
        var own = Content.Buildings.For(town);
        var buildings = BuiltInBuildings.DefaultStart.ToDictionary(b => b.Key, b => b.Value);
        foreach (var building in built ?? [])
        {
            var level = building.Split(':');
            if (own.Contains(level[0]))
            {
                buildings[new BuildingId(level[0])] = level.Length > 1 ? int.Parse(level[1], System.Globalization.CultureInfo.InvariantCulture) : 1;
            }
        }

        // Every start gets both of its faction's first dwellings with a week's growth; a neutral town the first alone.
        var lines = Content.Creatures.BaseCreaturesOf(town).Where(c => c.Tier == 1).OrderBy(c => c.Id).ToList();
        var open = owner is null ? lines.Take(1).ToList() : lines;
        var draw = new Draw(Part($"garrison {name}"));
        return Add(definition, at, o => (TownDocument)o with
        {
            Name = name,
            Owner = owner,
            Buildings = buildings,
            Dwellings = open.ToDictionary(l => l.Id, _ => 1),
            Available = open.ToDictionary(l => l.Id, l => l.WeeklyGrowth),
            Random = type is null ? true : null,
            Garrison = garrison > 0 ? Garrison(garrison, troops ?? [.. Content.Creatures.BaseCreaturesOf(town).Where(c => c.Tier is >= 1 and <= 3).Select(c => c.Id.Value)], draw) : null,
        });
    }

    /// <summary>A mine, guarded by <paramref name="power"/> of the region's beasts when it is above 0.</summary>
    public Placed? Mine(ResourceType resource, int x, int y, int power = 0, int? owner = null) =>
        Put(BuiltInMapObjects.MineId(resource), x, y, o => (MineDocument)o with
        {
            Owner = owner,
            Guard = power > 0 ? MineGuard(power, new MapPosition(o.X, o.Y, o.Level)) : null,
        });

    /// <summary>A site or find, with a guard of <paramref name="power"/> before its entrance when it is above 0.</summary>
    public Placed? Site(string id, int x, int y, int power = 0, string[]? beasts = null, Func<MapObjectDocument, MapObjectDocument>? make = null)
    {
        var placed = Put(id, x, y, make);
        if (placed is not null && power > 0)
        {
            GuardOf(placed, power, beasts);
        }

        return placed;
    }

    /// <summary>A map dwelling of the creature line.</summary>
    public Placed? Dwelling(string creature, int x, int y) =>
        Put(Plot(BuiltInMapObjects.Dwelling, creature), x, y, o => (DwellingDocument)o with { Creature = new CreatureId(creature) }, reach: 7);

    public Placed? Sign(int x, int y, string text) => Put(BuiltInMapObjects.Sign, x, y, o => (SignDocument)o with { Message = text }, reach: 4);

    /// <summary>Two gates or portals that lead to each other; <paramref name="id"/> is a subterranean gate or a portal.</summary>
    public void Link(string id, (int X, int Y, int Level) from, (int X, int Y, int Level) to)
    {
        var level = Level;
        Level = from.Level;
        var first = Put(id, from.X, from.Y);
        Level = to.Level;
        var second = Put(id, to.X, to.Y);
        Level = level;
        if (first is null || second is null)
        {
            return;
        }

        _objects[first.Id - 1] = (GateDocument)_objects[first.Id - 1] with { LinkedGate = second.Id };
        _objects[second.Id - 1] = (GateDocument)_objects[second.Id - 1] with { LinkedGate = first.Id };
        _gates.Add((first.Entrance, second.Entrance));
    }

    /// <summary>A monster on or near the tile: on a road it bars the way.</summary>
    public Placed? Guard(int x, int y, int power, string[]? beasts = null, bool classic = true, string? name = null)
    {
        var spot = Outwards(new MapPosition(x, y, Level), 6).FirstOrDefault(p => Passable(p) && !Is(p, Use.Body | Use.Entrance), new MapPosition(-1, -1, Level));
        if (spot.X < 0)
        {
            Problems.Add($"No room for a guard near {x}, {y} on level {Level}.");
            return null;
        }

        return Monster(spot, power, beasts, classic, name);
    }

    /// <summary>Whether everything is free that the object needs: its cells, and the tiles before its entrance.</summary>
    private bool Fits(MapObjectDefinition definition, MapPosition at)
    {
        foreach (var (dx, dy, cell) in definition.Footprint.OccupiedCells)
        {
            var p = at.Offset(dx, dy);
            if (!Contains(p) || !Passable(p) || UseOf(p) != Use.None || OnRoad(p) || InRiver(p))
            {
                return false;
            }

            // Nothing stands right before another object's entrance, nor is visited from under another's wall.
            if (cell is FootprintCell.Visit or FootprintCell.Adjacent && definition.Footprint.OccupiedCells.Count > 1 && !Approach(definition, at).All(Free))
            {
                return false;
            }
        }

        return true;
    }

    private bool Free(MapPosition p) => Passable(p) && !Is(p, Use.Body | Use.Entrance);

    /// <summary>The tiles an object is come to from: the three below its entrance, or the three to the right of an entrance on its side.</summary>
    private static IEnumerable<MapPosition> Approach(MapObjectDefinition definition, MapPosition at)
    {
        var (dx, dy) = definition.Footprint.VisitOffset;
        var entrance = at.Offset(dx, dy);
        var side = definition.Footprint.Height == 1 && definition.Footprint.Width == 2;
        return side ? [entrance.Offset(1, 0), entrance.Offset(1, 1), entrance.Offset(0, 1)] : [entrance.Offset(0, 1), entrance.Offset(-1, 1), entrance.Offset(1, 1)];
    }

    private Placed Add(MapObjectDefinition definition, MapPosition at, Func<MapObjectDocument, MapObjectDocument>? make = null)
    {
        var id = _objects.Count + 1;
        var plain = Plain(definition, id, at);
        _objects.Add(make is null ? plain : make(plain));
        var (dx, dy) = definition.Footprint.HasVisit ? definition.Footprint.VisitOffset : (0, 0);
        var placed = new Placed(id, definition, at, at.Offset(dx, dy));
        _placed.Add(placed);
        foreach (var (cx, cy, cell) in definition.Footprint.OccupiedCells)
        {
            Mark(at.Offset(cx, cy), cell is FootprintCell.Visit or FootprintCell.Adjacent ? Use.Entrance : Use.Body);
        }

        if (definition.Kind != MapObjectKind.Scenery)
        {
            if (!Clears(definition))
            {
                _doors.Add(placed.Entrance);
            }

            foreach (var p in Approach(definition, at).Where(Contains))
            {
                Mark(p, Use.Apron);
            }
        }

        return placed;
    }

    /// <summary>The object as the map file writes it when nothing about it is set.</summary>
    private static MapObjectDocument Plain(MapObjectDefinition definition, int id, MapPosition at)
    {
        var (key, x, y, level) = (definition.Id, at.X, at.Y, at.Level);
        return definition.Kind switch
        {
            MapObjectKind.Scenery => new SceneryDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.ResourcePile => new ResourcePileDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Mine => new MineDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.TreasureChest => new TreasureChestDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.TwoWayGate => new GateDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.OneWayGateEntrance => new GateEntranceDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.OneWayGateExit => new GateExitDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.MagiWindow => new MagiWindowDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.MagiEye => new MagiEyeDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.CombatPlace => new CombatPlaceDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Town => new TownDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Artifact => new ArtifactPickupDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Marketplace => new MarketplaceDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.ResourceProvider => new ResourceProviderDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Loot => new LootSiteDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Buff => new BuffSiteDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Training => new TrainingSiteDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Sign => new SignDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Observatory => new ObservatoryDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.HillFort => new HillFortDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.TownGate => new TownGateDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.WarMachineFactory => new WarMachineFactoryDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Prison => new PrisonDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.CreatureBank => new CreatureBankDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.DenOfThieves => new DenOfThievesDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Sanctuary => new SanctuaryDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Cartographer => new CartographerDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.ArtifactMerchant => new ArtifactMerchantDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.RefugeeCamp => new RefugeeCampDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.SacrificialAltar => new SacrificialAltarDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Sphinx => new SphinxDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.WitchHut => new WitchHutDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.SkillSchool => new SkillSchoolDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Obelisk => new ObeliskDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Shrine => new ShrineDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.AstrologersTower => new AstrologersTowerDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.PandorasBox => new PandorasBoxDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.SeerHut or MapObjectKind.QuestGuard or MapObjectKind.QuestGate => new QuestSiteDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Deposit => new DepositDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.MapTavern => new MapTavernDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Garrison => new GarrisonDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.KeymasterTent => new KeymasterDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.BorderPost => new BorderPostDocument { Id = id, Definition = key, X = x, Y = y, Level = level },
            MapObjectKind.Dwelling => new DwellingDocument { Id = id, Definition = key, X = x, Y = y, Level = level, Creature = default },
            MapObjectKind.Monster => new MonsterDocument { Id = id, Definition = key, X = x, Y = y, Level = level, Creature = default },
            _ => throw new NotSupportedException($"The composer does not place a {definition.Kind}."),
        };
    }

    /// <summary>The monster before an entrance: where it threatens whoever comes, and hides nothing.</summary>
    private void GuardOf(Placed placed, int power, string[]? beasts)
    {
        var spot = Approach(placed.Definition, placed.At).FirstOrDefault(Free, new MapPosition(-1, -1, Level));
        if (spot.X >= 0)
        {
            _siteGuards.Add(placed.Id, Monster(spot, power, beasts, classic: false, null));
        }
    }

    private Placed Monster(MapPosition at, int power, string[]? beasts, bool classic, string? name)
    {
        var (creature, count) = Pick(power, beasts ?? BeastsAt(at), new Draw(Part($"guard {at} {power}")));
        var placed = Add(Content.Objects.Get(BuiltInMapObjects.Monster), at, o => (MonsterDocument)o with
        {
            Creature = creature, Count = count, Disposition = classic ? GuardDisposition.Hostile : GuardDisposition.Aggressive, Mode = classic ? null : GuardMode.Area, Name = name,
        });
        foreach (var p in Around(at))
        {
            Mark(p, Use.Guarded);
        }

        return placed;
    }

    private GuardDocument MineGuard(int power, MapPosition at)
    {
        var (creature, count) = Pick(power, BeastsAt(at), new Draw(Part($"mine {at} {power}")));
        return new GuardDocument(creature, count);
    }

    /// <summary>One of the creatures, in the number that makes the power; those whose number then looks like a guard come first.</summary>
    private static (CreatureId Creature, int Count) Pick(int power, string[] beasts, Draw draw)
    {
        var choices = beasts.Select(b => Content.Creatures.Get(new CreatureId(b)))
            .Select(c => (Creature: c, Count: Math.Max(1, (int)Math.Round((double)power / c.FightValue)))).ToList();
        var fitting = choices.Where(c => GuardPicker.CountsFor(c.Creature.Tier) is var (min, max) && c.Count >= min && c.Count <= max
                                         && Math.Abs((c.Count * c.Creature.FightValue) - power) <= power * 0.3).ToList();
        var (creature, count) = fitting.Count > 0 ? draw.Of(fitting)
            : choices.OrderBy(c => Math.Abs(Math.Log((double)c.Count * c.Creature.FightValue / power))).ThenByDescending(c => c.Creature.Tier).First();
        return (creature.Id, Math.Min(count, 120));
    }

    private static List<ArmySlotDocument> Garrison(int power, string[] troops, Draw draw)
    {
        var kinds = troops.Select(t => Content.Creatures.Get(new CreatureId(t))).OrderBy(c => c.Tier).ThenBy(c => c.Id).ToList();
        var first = draw.Of(kinds.Where(c => c.Tier == 1).DefaultIfEmpty(kinds[0]).ToList());
        var picks = new[] { first, draw.Of(kinds.Where(c => c != first).DefaultIfEmpty(first).ToList()), draw.Of(kinds.Where(c => c.Tier >= 2).DefaultIfEmpty(first).ToList()) }.Distinct().ToList();
        return [.. picks.Select((c, slot) => new ArmySlotDocument(slot, c.Id, Math.Max(1, (int)Math.Round((double)power / picks.Count / c.FightValue))))];
    }

    /// <summary>Walkable, quiet ground under a town and the square before its gate.</summary>
    private void MakeRoom(MapPosition at, int width, int height)
    {
        var hard = Enumerable.Range(-1, width + 2).SelectMany(dx => Enumerable.Range(-1, height + 1).Select(dy => at.Offset(dx, dy))).Where(Contains).Where(p => !Passable(p)).ToList();
        var soft = Outwards(at.Offset(width / 2, height / 2), 14).Where(Passable).Select(Ground).Take(60).GroupBy(t => t).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key;
        hard.ForEach(p => Set(p, soft));
    }
}
