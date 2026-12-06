using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// Stage 6 of the generator (ADR-064, RMG-1, RMG-2, ADR-418): treasure by value band, in piles. Every band of a zone gives
/// <see cref="TreasureBand.Piles"/> piles (its count, or its density per <see cref="DensityArea"/> tiles of the zone), each worth a value drawn
/// between the band's bounds; the values come first, from their own stream, so mirrored zones get the same ones. A pile is:
/// <list type="bullet">
/// <item>one in <see cref="SiteOdds"/>: an object of the catalogue (ADR-068, <see cref="TreasureSites"/>) worth between half the drawn value and
/// the value, drawn by weight within the zone's and the map's limits; creature banks and abandoned mines fight for themselves;</item>
/// <item>else from <see cref="BoxThreshold"/>, one in <see cref="BoxOdds"/>: a Pandora's Box of gold, experience, creatures or spells (ADR-419)
/// worth the value (ADR-100);</item>
/// <item>else from <see cref="MarketplaceThreshold"/>, one in <see cref="MarketplaceOdds"/>: a map marketplace (ADR-067), at most one per zone,
/// counted as <see cref="MarketplaceValue"/> for its guard;</item>
/// <item>else one in <see cref="DwellingOdds"/>: a map dwelling (ADR-419) whose <see cref="DwellingValue"/> lies between half the value and the
/// value, at most <see cref="DwellingsPerTier"/> of a tier a zone; tiers 3–5 fight for themselves, a tier 1 or 2 dwelling worth guarding is
/// guarded by its own creature;</item>
/// <item>else from <see cref="SeerHutThreshold"/>, one in <see cref="SeerHutOdds"/>: a Seer's Hut (ADR-419), at most one a zone, asking for a
/// minor artifact that the stage then places guarded in another zone (<see cref="QuestTarget"/>), for gold or experience worth the value;</item>
/// <item>else one of <see cref="TreasurePiles.Kind"/>'s: resource piles, chests, a hoard (the best artifact the value reaches, relics at most
/// once per map and only in a zone that is its own mirror image, and resource piles) or a spell scroll and resource piles, whose objects share the value exactly
/// (<see cref="TreasurePiles.Split"/>).</item>
/// </list>
/// <b>Pockets</b>: a pile's objects stand around its mouth, an open tile beside a free path (<see cref="ZonePaths"/>) where possible, else one
/// joined to the paths by a spur; mouths keep <see cref="PileSpacing"/> apart, which shrinks as the zone's bands grow denser. A pile worth more
/// than <see cref="GuardThreshold"/> by the zone's strength gets a guard on its mouth in <see cref="GuardMode.Area"/>, with
/// <see cref="GuardShareMin"/>–<see cref="GuardShareMax"/> % of the value (by the zone's strength, half in start zones), and in a zone with paths
/// scenery seals every other tile around the pile's entrances, so the pile is reached only past its guard. An unguarded pile's mouth is kept
/// open; the filler never fills a mouth. The generator fixes what an object holds (pile amounts, chest gold and experience, the artifact).
/// Values are placeholders to tune; resources count at <see cref="GoldValue"/>. Streams: <c>treasure</c>, <c>treasure-values</c>,
/// <c>pile-places</c>, <c>seer-targets</c> and <c>quests</c> by the zone whose rolls a zone uses, <c>pockets</c> per zone.
/// </summary>
public static class TreasurePlacer
{
    /// <summary>A band's density is piles per this many tiles of the zone (HoMM3's; ADR-418, placeholder for step 6's tuning).</summary>
    public const int DensityArea = 500;

    public const int ArtifactThreshold = 4000;

    /// <summary>A map marketplace (ADR-067) can be a pile only where the draw is worth this much (placeholder).</summary>
    public const int MarketplaceThreshold = 4000;

    /// <summary>What a map marketplace counts for as treasure, for its guard (placeholder).</summary>
    public const int MarketplaceValue = 4000;

    /// <summary>One chance in this many for a pile that can be one; a zone gets at most one marketplace.</summary>
    public const int MarketplaceOdds = 4;

    /// <summary>One pile in this many is an adventure-map object from <see cref="TreasureSites"/> when one fits its value (placeholder).</summary>
    public const int SiteOdds = 3;

    /// <summary>From this value a pile may be a Pandora's Box (ADR-100; HoMM3's smallest boxes hold 5000 gold), one in <see cref="BoxOdds"/> (placeholders).</summary>
    public const int BoxThreshold = 5000;

    public const int BoxOdds = 5;

    /// <summary>One pile in this many that is no site, box or marketplace is a map dwelling, when one fits its value (ADR-419, placeholder).</summary>
    public const int DwellingOdds = 6;

    /// <summary>A zone holds at most this many map dwellings of one tier (ADR-419).</summary>
    public const int DwellingsPerTier = 2;

    /// <summary>From this value a pile may be a Seer's Hut, one in <see cref="SeerHutOdds"/>, at most one a zone (ADR-419, placeholders).</summary>
    public const int SeerHutThreshold = 3000;

    public const int SeerHutOdds = 12;

    /// <summary>The highest level of a spell box's spells.</summary>
    public const int MaxBoxSpellLevel = 5;

    /// <summary>The most spells a spell box teaches.</summary>
    public const int MaxBoxSpells = 5;

    /// <summary>What a spell of a level in a spell box counts for (ADR-419, placeholder): 1000 × the level.</summary>
    public static int BoxSpellValue(int level) => 1000 * level;

    /// <summary>What a map dwelling counts for (ADR-419, placeholder): a week's growth × the creature's fight value × 1.5.</summary>
    public static int DwellingValue(CreatureDefinition creature)
    {
        ArgumentNullException.ThrowIfNull(creature);
        return ((creature.WeeklyGrowth * 2) + (creature.HalfGrowth ? 1 : 0)) * creature.FightValue * 3 / 4; // a half growth counts half
    }

    /// <summary>The quest event a Seer's Hut the generator placed names (ADR-419).</summary>
    public static string QuestName(MapObjectId hut) => $"seer-{hut.Value}";

    /// <summary>The hero event a spell box the generator placed runs (ADR-419).</summary>
    public static string BoxEventName(MapObjectId box) => $"box-{box.Value}";

    /// <summary>The share of a pile's value its guard has, before the zone's strength: 40–60 %.</summary>
    public const int GuardShareMin = 40;

    public const int GuardShareMax = 60;

    /// <summary>What a unit of a resource is worth in gold for treasure: the map analysis's (ADR-263).</summary>
    public static int GoldValue(ResourceType resource) => Domain.Analysis.MapAnalysis.GoldValue(resource);

    /// <summary>The value an artifact of a tier is worth: the map analysis's (ADR-263).</summary>
    public static int ArtifactValue(ArtifactTier tier) => Domain.Analysis.MapAnalysis.ArtifactValue(tier);

    /// <summary>
    /// A pile worth more than this gets a guard (ADR-418), weak 1200, average 800, strong 500 (ADR-422: low enough that most of a treasure
    /// zone's piles are guarded, as in HoMM3, for its value bands); never without monsters.
    /// </summary>
    public static int GuardThreshold(MonsterStrength strength) => strength switch
    {
        MonsterStrength.Weak => 1200,
        MonsterStrength.Average => 800,
        MonsterStrength.Strong => 500,
        _ => int.MaxValue,
    };

    /// <summary>Guard power for a pile: 0 up to the zone's <see cref="GuardThreshold"/> or without monsters; less in start zones.</summary>
    public static int GuardValue(int value, MonsterStrength strength, bool startZone, int sharePercent)
    {
        if (strength == MonsterStrength.None || value <= GuardThreshold(strength))
        {
            return 0;
        }

        var factor = strength switch
        {
            MonsterStrength.Weak => 0.75,
            MonsterStrength.Average => 1.0,
            _ => 1.5,
        };
        return (int)Math.Round(value * sharePercent / 100.0 * factor * (startZone ? 0.5 : 1.0));
    }

    /// <summary>
    /// How far apart the piles' mouths keep at least (Chebyshev tiles; ADR-418, placeholders): 5 for a zone whose bands add up to a density
    /// below 8, one less for every 4 more, down to 2 from 16.
    /// </summary>
    public static int PileSpacing(int totalDensity) => Math.Clamp(5 - ((totalDensity - 4) / 4), 2, 5);

    /// <summary>The density of a zone's bands together: a band by count as the density its piles make in a zone of <paramref name="zoneTiles"/>.</summary>
    public static int TotalDensity(TemplateZone zone, int zoneTiles)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return zone.Treasure.Sum(b => b.Density ?? (int)Math.Round((double)(b.Count ?? 0) * DensityArea / Math.Max(1, zoneTiles), MidpointRounding.AwayFromZero));
    }

    private static readonly (ResourceType Resource, int Weight)[] PileWeights =
    [
        (ResourceType.Gold, 3), (ResourceType.Lumber, 2), (ResourceType.Ore, 2), (ResourceType.Crystal, 1), (ResourceType.Mercury, 1), (ResourceType.Sulfur, 1),
    ];

    public static void Place(MapTemplate template, GeneratedMap map, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(map);
        if (map.Layout.ZoneIds.Count != template.Zones.Count)
        {
            throw new ArgumentException("The map was not made from this template.", nameof(map));
        }

        var streams = new SeedStreams(seed);
        var relics = new HashSet<Domain.Common.ArtifactId>(map.Objects.OfType<ArtifactPickup>().Select(p => p.Artifact).OfType<Domain.Common.ArtifactId>().Select(ArtifactCatalog.BaseOf));
        var mapSites = new Dictionary<string, int>(StringComparer.Ordinal);
        var scenery = new SceneryPieces([.. map.Content.Objects.OfKind(MapObjectKind.Scenery).OrderBy(d => d.Id, StringComparer.Ordinal)]);
        var contexts = new ZoneContext[template.Zones.Count];
        var quests = new List<(MapObjectId Hut, SeerQuest Quest)>();
        // A mirror cycle's zones one after another, its first zone first, so the map-wide limits are the same for all of them (ADR-117): a
        // limited site takes room for the whole cycle, and relics go only to zones that are their own image.
        var cycles = Enumerable.Range(0, template.Zones.Count).GroupBy(template.RollZone).ToDictionary(g => g.Key, g => g.Count());
        var before = new Dictionary<string, int>(StringComparer.Ordinal);
        // How the first zone of a mirror cycle placed each pile, which its images do alike (ADR-117): their ground is not an exact image, so
        // a pocket that takes a whole pile in one may not in another, and each deciding on its own made their piles differ.
        var shapes = new Dictionary<(int Band, int Index), PileShape>();
        foreach (var zone in Enumerable.Range(0, template.Zones.Count).OrderBy(template.RollZone).ThenBy(z => z))
        {
            var spec = template.Zones[zone];
            var first = zone == template.RollZone(zone);
            if (first)
            {
                before = new Dictionary<string, int>(mapSites, StringComparer.Ordinal);
                shapes.Clear();
            }

            var random = streams.For("treasure", template.RollZone(zone));
            var tiles = map.Layout.Tiles(zone).Select(t => new MapPosition(t.X, t.Y, t.Level)).ToList();
            // Counts and spacing by the first zone's area: mirrored zones may differ by a tile, which must not change their piles (ADR-117).
            var area = map.Layout.Tiles(template.RollZone(zone)).Count();
            var counts = spec.Treasure.Select(b => b.Piles(area)).ToList();
            // The values come first, from their own stream, so mirrored zones get the same ones whatever their places cost in draws (ADR-117).
            var valueRandom = streams.For("treasure-values", template.RollZone(zone));
            var values = spec.Treasure.Select((band, b) => Enumerable.Range(0, counts[b]).Select(_ => band.MinValue + valueRandom.Next(Math.Max(0, band.MaxValue - band.MinValue) + 1)).ToList()).ToList();
            // The mouths' order is a number drawn per tile of the first zone's frame, and where each pile starts in it a number of the same
            // kind, from a stream of their own: a mirrored zone's order is the image, even where the zones differ by a tile, and its draws of
            // what the piles hold do not shift (ADR-117).
            var places = streams.For("pile-places", template.RollZone(zone));
            var frame = new ZonePaths.Frame(map.Layout, zone);
            var salt = places.NextUInt64();
            var keyed = tiles.Select(t => (Tile: t, Key: (int)(ZonePaths.Mix(salt, frame.Key(t)) >> 33))).OrderBy(k => k.Key).ThenBy(k => frame.Key(k.Tile)).ToList();

            // The seals draw their scenery from a stream of their own, so the treasure's draws stay alike in mirrored zones (ADR-117).
            var context = new ZoneContext(zone, spec, spec.Type is ZoneType.PlayerStart or ZoneType.AiStart, [.. keyed.Select(k => k.Tile)], PileSpacing(TotalDensity(spec, area)),
                tiles.Any(map.IsPath), new Sites(new Dictionary<string, int>(StringComparer.Ordinal), before, cycles[template.RollZone(zone)]), relics, scenery,
                frame, places, streams.For("pockets", zone), QuestTarget(template, zone, streams), quests)
            {
                Keys = [.. keyed.Select(k => k.Key)],
                Monsters = ZonePaths.MonsterCells(map),
            };
            contexts[zone] = context;
            foreach (var (band, b) in spec.Treasure.Select((band, b) => (band, b)))
            {
                for (var i = 0; i < counts[b]; i++)
                {
                    // An image places the pile as its first zone did, and stops where the first zone stopped, after the draws the first zone made
                    // for the pile it found no room for, so the images' later bands draw alike.
                    var shape = first ? PileShape.Any : shapes.GetValueOrDefault((b, i), PileShape.None);
                    if (shape == PileShape.None)
                    {
                        Pile(map, context, values[b][i], random, PileShape.None);
                        break;
                    }

                    var placed = Pile(map, context, values[b][i], random, shape);
                    if (first)
                    {
                        shapes[(b, i)] = placed;
                    }

                    if (placed == PileShape.None)
                    {
                        map.Problem($"Zone '{spec.Id}': no room for treasure {i + 1} of {counts[b]} ({band.MinValue}-{band.MaxValue}).");
                        break;
                    }
                }
            }

            foreach (var (site, count) in context.Sites.Zone)
            {
                mapSites[site] = mapSites.GetValueOrDefault(site) + count;
            }
        }

        foreach (var (hut, quest) in quests)
        {
            PlaceQuest(map, template, contexts, hut, quest, streams.For("quests", template.RollZone(quest.Zone)));
        }
    }

    /// <summary>
    /// A Seer's Hut's quest (ADR-419): its artifact goes as a pile of its own, guarded by its value, into the hut's target zone (else the hut's
    /// zone); the quest asks for it. If no pocket takes it, the hut asks for a hero level instead. The reward is gold or experience worth the
    /// hut's value, as a box would hold them.
    /// </summary>
    private static void PlaceQuest(GeneratedMap map, MapTemplate template, ZoneContext[] contexts, MapObjectId hut, SeerQuest quest, GameRandom random)
    {
        var worth = ArtifactValue(quest.Artifact.Tier);
        var part = ArtifactPart(map, quest.Artifact) with { Worth = worth, Guarded = worth };
        var placed = Place(map, contexts[quest.Target], [part], worth, random, PileShape.Any) is not null
            || Place(map, contexts[quest.Zone], [part], worth, random, PileShape.Any) is not null;
        var gold = Math.Max(500, (int)Math.Round(quest.Value / 100.0) * 100);
        var experience = Math.Max(500, quest.Value * 4 / 5 / 100 * 100);
        EventAction reward = quest.Gold ? new ResourceAction(ResourceType.Gold, new NumberExpr(gold)) : new ExperienceAction(new NumberExpr(experience));
        var offer = quest.Gold ? $"{gold} gold" : $"{experience} experience";
        var level = Math.Clamp(quest.Value / 1000, 5, 15);
        var stage = placed
            ? QuestForms.Artifacts([quest.Artifact.Id], $"Bring me the {quest.Artifact.Name}, and {offer} is yours.", reward)
            : QuestForms.Level(level, $"Come back when you have reached level {level}, and {offer} is yours.", reward);
        map.AddEvent(new MapEventDefinition(QuestName(hut), MapEventKind.Quest, []) { Stages = [stage] });
    }

    /// <summary>
    /// The zone a Seer's Hut in <paramref name="zone"/> sends its heroes to (ADR-419): drawn for the first zone of its mirror cycle among the other
    /// zones (start zones only when there are no others) and turned with the symmetry for its images, so mirrored huts ask alike. Only zones
    /// whose mirror cycle fits the hut's (its length divides the hut zone's) can be drawn, so every zone of the target's cycle gets as many
    /// artifacts as its images: a hut in a zone that is its own image sends to such a zone only, else to its own zone. Null for a one-zone
    /// template. Stream: <c>seer-targets</c>.
    /// </summary>
    private static int? QuestTarget(MapTemplate template, int zone, SeedStreams streams)
    {
        var roll = template.RollZone(zone);
        var others = Enumerable.Range(0, template.Zones.Count).Where(z => z != roll).ToList();
        if (others.Count == 0)
        {
            return null;
        }

        var mirror = template.MirrorOf();
        int Cycle(int z)
        {
            var length = 1;
            for (var at = mirror[z]; at != z && length < template.Zones.Count; at = mirror[at])
            {
                length++;
            }

            return length;
        }

        var hutCycle = Cycle(roll);
        var fitting = others.Where(z => hutCycle % Cycle(z) == 0).ToList();
        var open = fitting.Where(z => template.Zones[z].Type is not (ZoneType.PlayerStart or ZoneType.AiStart)).ToList();
        var pool = open.Count > 0 ? open : fitting;
        var target = pool.Count == 0 ? roll : pool[streams.For("seer-targets", roll).Next(pool.Count)];
        for (int at = roll, steps = 0; at != zone && steps < template.Zones.Count; at = mirror[at], steps++)
        {
            target = mirror[target];
        }

        return target;
    }

    /// <summary>
    /// How many obelisks each zone gets (ADR-140, MAP-36): the zones that set <see cref="TemplateZone.Obelisks"/> get that many; the others split
    /// what is left of the map's <see cref="GrailRules.MaxObelisks"/> as evenly as can be, the first zones getting one more. The total never goes past
    /// the cap: zones further down lose what does not fit.
    /// </summary>
    public static IReadOnlyList<int> ObeliskCounts(MapTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);
        var set = template.Zones.Sum(z => Math.Max(0, z.Obelisks ?? 0));
        var auto = template.Zones.Count(z => z.Obelisks is null);
        var rest = Math.Max(0, GrailRules.MaxObelisks - set);
        var counts = new List<int>();
        var left = GrailRules.MaxObelisks;
        var autoIndex = 0;
        foreach (var zone in template.Zones)
        {
            var wanted = zone.Obelisks is { } count ? Math.Max(0, count) : (rest / auto) + (autoIndex++ < rest % auto ? 1 : 0);
            var given = Math.Min(wanted, left);
            counts.Add(given);
            left -= given;
        }

        return counts;
    }

    /// <summary>
    /// Stage 6's last step, after the treasure: the obelisks (<see cref="ObeliskCounts"/>), unguarded, three tiles apart, on maps that can hold a Grail
    /// (<see cref="GrailRules.HoldsGrail"/>). A zone without room for its share gets fewer; a count the template set is reported then.
    /// Streams: <c>obelisks</c> per zone.
    /// </summary>
    public static void PlaceObelisks(MapTemplate template, GeneratedMap map, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(map);
        var streams = new SeedStreams(seed);
        if (!GrailRules.HoldsGrail(map.Map))
        {
            return;
        }

        var definition = map.Definition(BuiltInMapObjects.Obelisk);
        var counts = ObeliskCounts(template);
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            var random = streams.For("obelisks", template.RollZone(zone));
            var tiles = map.Layout.Tiles(zone).Select(t => new MapPosition(t.X, t.Y, t.Level)).ToList();
            var placed = new List<MapPosition>();
            for (var i = 0; i < counts[zone]; i++)
            {
                if (Spot(map, definition, tiles, placed, random) is not { } at)
                {
                    if (template.Zones[zone].Obelisks is not null)
                    {
                        map.Problem($"Zone '{template.Zones[zone].Id}': no room for obelisk {i + 1} of {counts[zone]}.");
                    }

                    break;
                }

                placed.Add(map.Add(MapObject.Create(map.NextId(), definition, at)).VisitPosition);
            }
        }
    }

    /// <summary>What the treasure stage knows of a zone while it places the zone's piles.</summary>
    private sealed record ZoneContext(int Zone, TemplateZone Spec, bool IsStart, List<MapPosition> Order, int Spacing, bool HasPaths, Sites Sites,
        HashSet<Domain.Common.ArtifactId> Relics, SceneryPieces Scenery, ZonePaths.Frame Frame, GameRandom PlaceRandom, GameRandom SealRandom,
        int? HutTarget, List<(MapObjectId Hut, SeerQuest Quest)> Quests)
    {
        // The tiles nearer than Spacing to a mouth placed (Chebyshev, on its level), one entry per tile of the map; made with the first mouth.
        private bool[]? _nearMouth;
        private int _width;
        private int _height;

        /// <summary>Records a pile's mouth: no other mouth goes nearer than <see cref="Spacing"/> to it.</summary>
        public void AddMouth(MapPosition mouth, AdventureMap map)
        {
            (_width, _height) = (map.Width, map.Height);
            _nearMouth ??= new bool[map.Width * map.Height * map.Levels];
            var reach = Spacing - 1;
            for (var y = Math.Max(0, mouth.Y - reach); y <= Math.Min(_height - 1, mouth.Y + reach); y++)
            {
                for (var x = Math.Max(0, mouth.X - reach); x <= Math.Min(_width - 1, mouth.X + reach); x++)
                {
                    _nearMouth[(((mouth.Level * _height) + y) * _width) + x] = true;
                }
            }
        }

        /// <summary>Whether a mouth placed is nearer than <see cref="Spacing"/> to the tile (Chebyshev, on its level).</summary>
        public bool NearMouth(MapPosition tile) =>
            _nearMouth is { } near && (uint)tile.X < (uint)_width && (uint)tile.Y < (uint)_height
            && (((tile.Level * _height) + tile.Y) * _width) + tile.X is var at && (uint)at < (uint)near.Length && near[at];

        /// <summary>Each tile of <see cref="Order"/>'s number, rising: where a pile's search starts is drawn as one.</summary>
        public required List<int> Keys { get; init; }

        /// <summary>The cells of the map's guards, which a spur may pass (ADR-418).</summary>
        public required HashSet<MapPosition> Monsters { get; init; }

        /// <summary>The tiles the zone's seals took so far.</summary>
        public List<MapPosition> Sealed { get; } = [];

        /// <summary>The <see cref="Sealed"/> tiles' weight for <see cref="ObstacleFiller.Target"/>.</summary>
        public long SealedWeight { get; set; }

        /// <summary>How many more tiles the seals may take now (set before each pile).</summary>
        public int SealsLeft { get; set; }

        /// <summary>The zone's <see cref="ObstacleFiller.Fillable"/> ground as of the last pile; made at the first.</summary>
        public FillableGround? Fillable { get; set; }

        public bool MarketplacePlaced { get; set; }

        public bool HutPlaced { get; set; }

        /// <summary>How many map dwellings of each tier the zone holds.</summary>
        public Dictionary<int, int> DwellingTiers { get; } = [];
    }

    /// <summary>
    /// A zone's <see cref="ObstacleFiller.Fillable"/> ground and its weight for <see cref="ObstacleFiller.Target"/>. The treasure stage only takes
    /// ground (objects, paths and mouths; no terrain, road, river, passage or clearing changes), so ground never becomes fillable: a refresh
    /// looks again only at the tiles the map changed since the last.
    /// </summary>
    private sealed class FillableGround
    {
        private readonly bool[] _fillable;
        private int _seen;

        public FillableGround(GeneratedMap map, int zone)
        {
            _fillable = new bool[map.TileCount];
            foreach (var tile in ObstacleFiller.Fillable(map, zone))
            {
                _fillable[map.TileIndex(tile)] = true;
                Weight += SceneryDensity.FillOf(map.Map.GetTerrain(tile));
            }

            _seen = map.Changes;
        }

        /// <summary>The tiles' <see cref="SceneryDensity.Fill"/>, summed.</summary>
        public long Weight { get; private set; }

        public void Refresh(GeneratedMap map)
        {
            for (; _seen < map.Changes; _seen++)
            {
                var index = map.ChangedTile(_seen);
                if (_fillable[index] && map.TileAt(index) is var tile && !map.IsFillable(tile))
                {
                    _fillable[index] = false;
                    Weight -= SceneryDensity.FillOf(map.Map.GetTerrain(tile));
                }
            }
        }
    }

    /// <summary>How a pile was placed, or may be: all its objects, as its first object worth the whole value, either (first whole), or not at all.</summary>
    private enum PileShape
    {
        None,
        Whole,
        Single,
        Any,
    }

    /// <summary>A Seer's Hut's quest before its artifact is placed: the hut's zone, the zone the artifact goes to, the artifact, the hut's value and its reward's kind.</summary>
    private sealed record SeerQuest(int Zone, int Target, ArtifactDefinition Artifact, int Value, bool Gold);

    /// <summary>
    /// One object of a pile: its definition, how to make it worth a value, what it is worth and what of it a guard counts; the site or relic it
    /// takes from the limits once placed.
    /// </summary>
    private sealed record Part(MapObjectDefinition Definition, Func<MapObjectId, MapPosition, int, MapObject> Make, int Worth, int Guarded,
        TreasureSite? Site = null, ArtifactDefinition? Artifact = null, bool Marketplace = false, CreatureDefinition? Dwelling = null, SeerQuest? Quest = null);

    /// <summary>
    /// A pile of <paramref name="value"/>: its objects drawn (<see cref="Parts"/>), then placed in a pocket as <paramref name="shape"/> allows; how it
    /// was placed (<see cref="PileShape.Whole"/> or <see cref="PileShape.Single"/>), or <see cref="PileShape.None"/> when no place takes it.
    /// </summary>
    private static PileShape Pile(GeneratedMap map, ZoneContext context, int value, GameRandom random, PileShape shape)
    {
        var parts = Parts(map, context, value, random);
        if (Place(map, context, parts, value, random, shape) is not { } pile)
        {
            return PileShape.None;
        }

        return shape != PileShape.Single && pile.Objects.Count == parts.Count ? PileShape.Whole : PileShape.Single;
    }

    /// <summary>
    /// Places a pile's objects in a pocket of the zone, with its guard; a pile that finds no pocket for all its objects tries as its first object
    /// worth the whole value. <paramref name="shape"/> <see cref="PileShape.Whole"/> or <see cref="PileShape.Single"/> tries only that (a mirrored
    /// zone's image does what its first zone did); <see cref="PileShape.None"/> makes the draws and places nothing. Null when no place takes it.
    /// </summary>
    private static GeneratedPile? Place(GeneratedMap map, ZoneContext context, List<Part> parts, int value, GameRandom random, PileShape shape)
    {
        var share = GuardShareMin + random.Next(GuardShareMax - GuardShareMin + 1);
        var starts = (Start(context), Start(context));
        // The seals take at most the zone's obstacle share of the ground still fillable with them (ADR-418), so the filler's target holds.
        context.Fillable ??= new FillableGround(map, context.Zone);
        context.Fillable.Refresh(map);
        context.SealsLeft = ObstacleFiller.TargetOf(context.Fillable.Weight + context.SealedWeight, context.Spec.Obstacles) - context.Sealed.Count;
        var creatures = map.Content.Creatures;
        // A pile that finds no pocket for all its objects tries as one object worth the whole value.
        var single = parts.Count == 1 ? parts : [parts[0] with { Worth = value, Guarded = parts[0].Guarded == 0 ? 0 : value }];
        var tries = shape switch
        {
            PileShape.None => [],
            PileShape.Whole => [parts],
            PileShape.Single => [single],
            _ => parts.Count == 1 ? [parts] : new[] { parts, single },
        };

        foreach (var tried in tries)
        {
            // The zone's strength decides whether the pile is guarded; the map's monster strength scales the guard (ADR-420).
            var guard = map.GuardPower(GuardValue(tried.Sum(p => p.Guarded), context.Spec.Monsters, context.IsStart, share));
            if (Pocket(map, context, tried, guard > 0, starts) is not { } pocket)
            {
                continue;
            }

            var ids = new List<MapObjectId>();
            foreach (var (part, topLeft) in tried.Zip(pocket.Places))
            {
                var item = map.Add(part.Make(map.NextId(), topLeft, part.Worth));
                map.RecordTreasure(item, part.Worth);
                ids.Add(item.Id);
                if (part.Site is { } site)
                {
                    context.Sites.Zone[site.Definition] = context.Sites.Zone.GetValueOrDefault(site.Definition) + 1;
                }

                if (part.Artifact is { Tier: ArtifactTier.Relic } relic)
                {
                    context.Relics.Add(ArtifactCatalog.BaseOf(relic.Id));
                }

                context.MarketplacePlaced |= part.Marketplace;
                if (part.Dwelling is { } dwelling)
                {
                    context.DwellingTiers[dwelling.Tier] = context.DwellingTiers.GetValueOrDefault(dwelling.Tier) + 1;
                }

                if (part.Quest is { } quest)
                {
                    context.HutPlaced = true;
                    context.Quests.Add((item.Id, quest));
                }
            }

            MapObjectId? guardId = null;
            if (guard > 0)
            {
                // A dwelling's guard is its own creature (ADR-419); any other pile's is picked by the guard's power.
                var (creature, count) = tried.FirstOrDefault(p => p.Dwelling is not null)?.Dwelling is { } own
                    ? (own, Math.Max(1, (int)Math.Round((double)guard / own.FightValue)))
                    : GuardPicker.Pick(creatures, guard, random);
                guardId = map.Add(new MonsterGuard(map.NextId(), map.Definition(BuiltInMapObjects.Monster), pocket.Mouth, creature.Id, count, mode: GuardMode.Area)).Id;
                context.Monsters.Add(pocket.Mouth);
            }

            context.Sealed.AddRange(pocket.Seal);
            context.SealedWeight += pocket.Seal.Sum(t => (long)SceneryDensity.FillOf(map.Map.GetTerrain(t)));
            SceneryPlacer.Cover(map, pocket.Seal, context.Scenery, context.SealRandom);
            pocket.Way.ForEach(map.AddPath);
            var pile = new GeneratedPile(context.Zone, value, pocket.Mouth, ids, guardId, pocket.Seal);
            map.AddPile(pile);
            context.AddMouth(pocket.Mouth, map.Map);
            return pile;
        }

        return null;
    }

    /// <summary>The objects of a pile worth <paramref name="value"/>, sharing it (a site its own value).</summary>
    private static List<Part> Parts(GeneratedMap map, ZoneContext context, int value, GameRandom random)
    {
        if (random.Next(SiteOdds) == 0 && PickSite(context.Sites, value, random) is { } site)
        {
            var definition = map.Definition(site.Definition);
            return [new Part(definition, (id, at, _) => MapObject.Create(id, definition, at), site.Value, site.OwnGuard ? 0 : site.Value, Site: site)];
        }

        if (value >= BoxThreshold && random.Next(BoxOdds) == 0)
        {
            var definition = map.Definition(BuiltInMapObjects.PandorasBox);
            var kind = random.Next(4); // gold, experience, creatures or spells
            if (kind == 3 && BoxSpells(map.Content.Artifacts, value, random) is { Count: > 0 } spells)
            {
                return [new Part(definition, (id, at, _) => SpellBox(map, id, definition, at, spells), value, value)];
            }

            var contents = BoxContentsFor(kind % 3, value, map.Content.Creatures, random);
            return [new Part(definition, (id, at, _) => new PandorasBox(id, definition, at, contents), value, value)];
        }

        if (value >= MarketplaceThreshold && !context.MarketplacePlaced && random.Next(MarketplaceOdds) == 0)
        {
            // A map marketplace (ADR-067) is treasure: no owner, guarded like a pile of its value.
            var definition = map.Definition(BuiltInMapObjects.Marketplace);
            return [new Part(definition, (id, at, _) => new Marketplace(id, definition, at), value, MarketplaceValue, Marketplace: true)];
        }

        if (random.Next(DwellingOdds) == 0 && PickDwelling(map.Content.Creatures, context.DwellingTiers, value, random) is { } creature)
        {
            // Tiers 3-5 fight for themselves when the game starts (ADR-068); a tier 1 or 2 dwelling worth guarding gets its own creature on the mouth.
            var definition = map.Definition(BuiltInMapObjects.Dwelling);
            var worth = DwellingValue(creature);
            return [new Part(definition, (id, at, _) => new CreatureDwelling(id, definition, at, creature.Id), worth, DwellingGuards.Count(creature.Tier) is null ? worth : 0, Dwelling: creature)];
        }

        if (value >= SeerHutThreshold && context.HutTarget is { } target && !context.HutPlaced && random.Next(SeerHutOdds) == 0
            && PickQuestArtifact(map.Content.Artifacts, random) is { } wanted)
        {
            // A Seer's Hut stands unguarded; the artifact it asks for is the guarded part (ADR-419).
            var definition = map.Definition(BuiltInMapObjects.SeerHut);
            var quest = new SeerQuest(context.Zone, target, wanted, value, Gold: random.Next(2) == 0);
            return [new Part(definition, (id, at, _) => new QuestSite(id, definition, at, QuestName(id)), value, 0, Quest: quest)];
        }

        var artifacts = map.Content.Artifacts;
        switch (TreasurePiles.Kind(value, random))
        {
            case PileKind.Hoard when PickArtifact(artifacts, value, random, context.Relics, context.Sites.Cycle == 1) is { } artifact:
            {
                return WithRest(map, ArtifactPart(map, artifact), Math.Min(value, ArtifactValue(artifact.Tier)), value, 3, random);
            }

            case PileKind.Scrolls when PickScroll(artifacts, TreasurePiles.ScrollLevel(value), random, context.Relics, context.Sites.Cycle == 1) is { } scroll:
            {
                return WithRest(map, ArtifactPart(map, scroll), Math.Min(value, TreasurePiles.ScrollValue(scroll.ScrollLevel ?? 1)), value, 2, random);
            }

            case PileKind.Chests:
            {
                var definition = map.Definition(BuiltInMapObjects.TreasureChest);
                return [.. TreasurePiles.Split(value, TreasurePiles.ChestCount(value, random), random).Select(worth => new Part(definition, (id, at, w) =>
                {
                    // Gold or experience, as a chest offers: the gold is the value, the experience 500 less (as in the roll table, ADR-039).
                    var gold = Math.Max(600, (int)Math.Round(w / 100.0) * 100);
                    return new TreasureChest(id, definition, at, new ChestValues(gold, gold - 500));
                }, worth, worth))];
            }

            default:
                return [.. TreasurePiles.Split(value, TreasurePiles.ResourceCount(value, random), random).Select(worth => ResourcePart(map, worth, random))];
        }
    }

    /// <summary>The main object of a hoard or scroll pile worth <paramref name="worth"/>, and the rest of the value in up to <paramref name="most"/> resource piles.</summary>
    private static List<Part> WithRest(GeneratedMap map, Part main, int worth, int value, int most, GameRandom random)
    {
        var rest = value - worth;
        var count = TreasurePiles.RestCount(rest, most, random);
        if (count == 0)
        {
            return [main with { Worth = value, Guarded = value }]; // a rest too small for a pile goes with the main object
        }

        return [main with { Worth = worth, Guarded = worth }, .. TreasurePiles.Split(rest, count, random).Select(share => ResourcePart(map, share, random))];
    }

    private static Part ArtifactPart(GeneratedMap map, ArtifactDefinition artifact)
    {
        var definition = map.Definition(BuiltInMapObjects.ArtifactId(artifact.Tier));
        return new Part(definition, (id, at, _) => new ArtifactPickup(id, definition, at, artifact.Id), 0, 0, Artifact: artifact);
    }

    /// <summary>A resource pile worth <paramref name="worth"/>, its resource drawn by weight (gold most, the rare ones least).</summary>
    private static Part ResourcePart(GeneratedMap map, int worth, GameRandom random)
    {
        var weightRoll = random.Next(PileWeights.Sum(w => w.Weight));
        var resource = PileWeights.First(w => (weightRoll -= w.Weight) < 0).Resource;
        var definition = map.Definition(BuiltInMapObjects.PileId(resource));
        return new Part(definition, (id, at, w) => new ResourcePile(id, definition, at, Math.Max(1, (int)Math.Round((double)w / GoldValue(resource)))), worth, worth);
    }

    /// <summary>Where in the zone's order a pile's search starts: the first tile whose number reaches one drawn (the first tile past the last).</summary>
    private static int Start(ZoneContext context)
    {
        var at = context.Keys.BinarySearch(context.PlaceRandom.Next(int.MaxValue));
        at = at < 0 ? ~at : at;
        return at >= context.Order.Count ? 0 : at;
    }

    /// <summary>Where a pile goes: its mouth, each object's top-left, the tiles to seal and the spur to lay from the mouth.</summary>
    private sealed record PocketPlace(MapPosition Mouth, List<MapPosition> Places, List<MapPosition> Seal, List<MapPosition> Way);

    /// <summary>
    /// The first pocket in the zone's order that takes the pile: mouths beside a path first (from the first of <paramref name="starts"/>), then
    /// any open tile a spur can join to the paths (from the second); in a zone without paths any open tile.
    /// </summary>
    private static PocketPlace? Pocket(GeneratedMap map, ZoneContext context, List<Part> parts, bool guarded, (int Near, int Any) starts)
    {
        var order = context.Order;
        foreach (var besidePath in context.HasPaths ? new[] { true, false } : [false])
        {
            var start = besidePath ? starts.Near : starts.Any;
            for (var k = 0; k < order.Count; k++)
            {
                if (TryPocket(map, context, parts, guarded, besidePath, order[(start + k) % order.Count]) is { } pocket)
                {
                    return pocket;
                }
            }
        }

        return null;
    }

    private static PocketPlace? TryPocket(GeneratedMap map, ZoneContext context, List<Part> parts, bool guarded, bool besidePath, MapPosition mouth)
    {
        if (!map.IsOpen(mouth) || map.IsKept(mouth) || context.NearMouth(mouth))
        {
            return null;
        }

        // In the first zone's frame, so a mirrored zone's pocket is the image.
        var around = new List<MapPosition>(8);
        foreach (var (dx, dy) in context.Frame.Around)
        {
            around.Add(mouth.Offset(dx, dy));
        }

        // No other entrance, guard or passage beside the mouth: its guard would stand over them.
        if (around.Any(p => map.CellAt(p) == FootprintCell.Visit || map.IsPassage(p)) || besidePath != around.Any(map.IsPath))
        {
            return null;
        }

        // Seals stop once they have taken the zone's obstacle share: the guard on the mouth still guards every entrance, all beside it (Area).
        var seal = guarded && context.HasPaths && context.SealsLeft > 0;
        var taken = new HashSet<MapPosition>();
        var places = new List<MapPosition>();
        var entrances = new List<MapPosition>();
        foreach (var part in parts)
        {
            var (vx, vy) = part.Definition.Footprint.VisitOffset;
            var found = false;
            foreach (var entrance in around)
            {
                var topLeft = entrance.Offset(-vx, -vy);
                var cells = part.Definition.Footprint.OccupiedCells.Select(c => topLeft.Offset(c.Dx, c.Dy)).ToList();
                if (cells.Any(c => c == mouth || taken.Contains(c) || !InZone(map, context.Zone, c) || !map.IsOpen(c) || ObstacleFiller.Kept(map, c)))
                {
                    continue;
                }

                if (seal && !Around(entrance).All(t => t == mouth || taken.Contains(t) || cells.Contains(t) || Closed(map, t) || Sealable(map, context.Zone, t)))
                {
                    continue;
                }

                places.Add(topLeft);
                entrances.Add(entrance);
                taken.UnionWith(cells);
                found = true;
                break;
            }

            if (!found)
            {
                return null;
            }
        }

        var sealed_ = seal
            ? entrances.SelectMany(Around).Where(t => t != mouth && !taken.Contains(t) && Sealable(map, context.Zone, t)).Distinct().ToList()
            : [];
        var shut = taken.Concat(sealed_).ToHashSet();
        if (!around.Any(t => !shut.Contains(t) && map.IsFree(t)) || !KeepsGroundWhole(map, context.Zone, shut))
        {
            return null; // the mouth keeps a way out, and the pocket cuts no ground off
        }

        var way = new List<MapPosition>();
        if (context.HasPaths && !besidePath)
        {
            shut.Add(mouth);
            if (ZonePaths.WayToPath(map, context.Frame, context.Zone, mouth, shut, context.Monsters) is not { } spur)
            {
                return null;
            }

            way = spur;
        }

        return new PocketPlace(mouth, places, sealed_, way);
    }

    /// <summary>How far around a pocket <see cref="KeepsGroundWhole"/> looks.</summary>
    private const int WholeMargin = 4;

    /// <summary>
    /// Whether shutting <paramref name="shut"/> (a pile's objects and seals) keeps the zone's open ground in one piece: any two free tiles beside
    /// them that the free ground within <see cref="WholeMargin"/> tiles of the pocket joined before are still joined there (a stricter test than
    /// over the whole zone, and a cheap one).
    /// </summary>
    private static bool KeepsGroundWhole(GeneratedMap map, int zone, HashSet<MapPosition> shut)
    {
        var ring = shut.SelectMany(Around).Where(t => !shut.Contains(t) && InZone(map, zone, t) && map.IsFree(t)).Distinct().ToList();
        if (ring.Count <= 1)
        {
            return true;
        }

        // The ground within the margin, once: 0 closed, 1 open before the pocket only (its own tiles), 2 open before and after.
        var (minX, maxX) = (shut.Min(t => t.X) - WholeMargin, shut.Max(t => t.X) + WholeMargin);
        var (minY, maxY) = (shut.Min(t => t.Y) - WholeMargin, shut.Max(t => t.Y) + WholeMargin);
        var (minLevel, maxLevel) = (shut.Min(t => t.Level), shut.Max(t => t.Level));
        var (width, height) = (maxX - minX + 1, maxY - minY + 1);
        var ground = new byte[width * height * (maxLevel - minLevel + 1)];
        for (var level = minLevel; level <= maxLevel; level++)
        {
            for (var y = minY; y <= maxY; y++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var tile = new MapPosition(x, y, level);
                    if (InZone(map, zone, tile) && map.IsFree(tile))
                    {
                        ground[Box(tile)] = shut.Contains(tile) ? (byte)1 : (byte)2;
                    }
                }
            }
        }

        int Box(MapPosition t) => t.X < minX || t.X > maxX || t.Y < minY || t.Y > maxY || t.Level < minLevel || t.Level > maxLevel
            ? -1
            : (((((t.Level - minLevel) * height) + t.Y - minY) * width) + t.X) - minX;

        // Any two tiles of the ring the ground joined before are still joined after.
        var before = Pieces(ring, ground, 1, Box);
        var after = Pieces(ring, ground, 2, Box);
        var joined = new Dictionary<int, int>();
        for (var i = 0; i < ring.Count; i++)
        {
            if (!joined.TryAdd(before[i], after[i]) && joined[before[i]] != after[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Which piece of the ground (8 ways, over the tiles whose <paramref name="ground"/> is at least <paramref name="open"/>) each tile of
    /// <paramref name="ring"/> is in, as a number per tile.
    /// </summary>
    private static int[] Pieces(List<MapPosition> ring, byte[] ground, byte open, Func<MapPosition, int> box)
    {
        var piece = new int[ground.Length];
        var result = new int[ring.Count];
        var stack = new Stack<MapPosition>();
        var pieces = 0;
        for (var i = 0; i < ring.Count; i++)
        {
            var start = box(ring[i]);
            if (piece[start] == 0)
            {
                piece[start] = ++pieces;
                stack.Push(ring[i]);
                while (stack.TryPop(out var at))
                {
                    foreach (var direction in DirectionExtensions.All)
                    {
                        var next = at.Step(direction);
                        if (box(next) is var n and >= 0 && piece[n] == 0 && ground[n] >= open)
                        {
                            piece[n] = pieces;
                            stack.Push(next);
                        }
                    }
                }
            }

            result[i] = piece[start];
        }

        return result;
    }

    /// <summary>Whether no hero can step onto the tile: off the map, impassable ground, or an object's blocked cell.</summary>
    private static bool Closed(GeneratedMap map, MapPosition tile) =>
        !map.Map.Contains(tile) || (!map.IsFree(tile) && map.CellAt(tile) is null or FootprintCell.Blocked);

    /// <summary>Whether scenery may seal the tile: the zone's open ground that nothing keeps open.</summary>
    private static bool Sealable(GeneratedMap map, int zone, MapPosition tile) => InZone(map, zone, tile) && map.IsOpen(tile) && !ObstacleFiller.Kept(map, tile);

    private static bool InZone(GeneratedMap map, int zone, MapPosition tile) => map.Map.Contains(tile) && map.Layout.ZoneAt(tile.X, tile.Y, tile.Level) == zone;

    private static IEnumerable<MapPosition> Around(MapPosition p) => DirectionExtensions.All.Select(p.Step);

    /// <summary>
    /// A generated box's contents (ADR-100) of a kind: gold (0: the value, in steps of 500), experience (1: four fifths of it) or one stack of
    /// creatures worth the value (2: <see cref="GuardPicker"/>'s measure). A spell box is <see cref="SpellBox"/>.
    /// </summary>
    private static BoxContents BoxContentsFor(int kind, int value, CreatureCatalog creatures, GameRandom random)
    {
        switch (kind)
        {
            case 0:
                return new BoxContents { Resources = new ResourceSet(Gold: Math.Max(500, value / 500 * 500)) };
            case 1:
                return new BoxContents { Experience = Math.Max(500, value * 4 / 5 / 500 * 500) };
            default:
                var (creature, count) = GuardPicker.Pick(creatures, value, random);
                return new BoxContents { Creatures = [new Domain.Armies.CreatureStack(creature.Id, count)] };
        }
    }

    /// <summary>
    /// The spells of a spell box worth <paramref name="value"/> (ADR-419): a level drawn among those whose spells, at <see cref="BoxSpellValue"/>
    /// each, make the value with one to <see cref="MaxBoxSpells"/>, and as many different spells of it as the value buys (as many as there are).
    /// </summary>
    private static List<Domain.Common.SpellId> BoxSpells(ArtifactCatalog artifacts, int value, GameRandom random)
    {
        var levels = Enumerable.Range(1, MaxBoxSpellLevel).Where(l => value / BoxSpellValue(l) is >= 1 and <= MaxBoxSpells && artifacts.ScrollSpells(l).Count > 0).ToList();
        if (levels.Count == 0)
        {
            return [];
        }

        var level = levels[random.Next(levels.Count)];
        var pool = artifacts.ScrollSpells(level).ToList();
        var spells = new List<Domain.Common.SpellId>();
        for (var i = Math.Min(pool.Count, value / BoxSpellValue(level)); i > 0; i--)
        {
            var at = random.Next(pool.Count);
            spells.Add(pool[at]);
            pool.RemoveAt(at);
        }

        return spells;
    }

    /// <summary>A Pandora's Box that teaches <paramref name="spells"/> (ADR-419): its hero event, run for the opener, holds one spell action each.</summary>
    private static PandorasBox SpellBox(GeneratedMap map, MapObjectId id, MapObjectDefinition definition, MapPosition at, List<Domain.Common.SpellId> spells)
    {
        map.AddEvent(new MapEventDefinition(BoxEventName(id), MapEventKind.Hero, [.. spells.Select(s => new SpellAction(s))]));
        return new PandorasBox(id, definition, at, @event: BoxEventName(id));
    }

    /// <summary>
    /// A creature whose map dwelling (ADR-419) is worth between half <paramref name="value"/> and the value, of a tier the zone holds fewer than
    /// <see cref="DwellingsPerTier"/> dwellings of: a base creature of the playable towns or a neutral, drawn evenly; none when nothing fits.
    /// </summary>
    private static CreatureDefinition? PickDwelling(CreatureCatalog creatures, Dictionary<int, int> tiers, int value, GameRandom random)
    {
        var choices = GuardPicker.BaseCreatures(creatures)
            .Where(c => c.Grows && DwellingValue(c) <= value && DwellingValue(c) * 2 >= value && tiers.GetValueOrDefault(c.Tier) < DwellingsPerTier).ToList();
        return choices.Count == 0 ? null : choices[random.Next(choices.Count)];
    }

    /// <summary>The artifact a Seer's Hut asks for (ADR-419): a minor one, no scroll, drawn evenly.</summary>
    private static ArtifactDefinition? PickQuestArtifact(ArtifactCatalog artifacts, GameRandom random)
    {
        var choices = artifacts.OfTier(ArtifactTier.Minor).Where(a => a.ScrollLevel is null).OrderBy(a => a.Id).ToList();
        return choices.Count == 0 ? null : choices[random.Next(choices.Count)];
    }

    /// <summary>How many of each site the zone and the map hold so far.</summary>
    /// <param name="Zone">The zone's own sites so far.</param>
    /// <param name="Before">The map's sites before the zone's mirror cycle.</param>
    /// <param name="Cycle">How many zones the zone's mirror cycle has (1: the zone is its own image).</param>
    private sealed record Sites(Dictionary<string, int> Zone, Dictionary<string, int> Before, int Cycle);

    /// <summary>
    /// A site that fits the value and the limits, drawn by weight; none when nothing fits. A site limited per map takes room for each zone of the
    /// mirror cycle, so mirrored zones draw alike (a site once per map stands only in a zone that is its own image).
    /// </summary>
    private static TreasureSite? PickSite(Sites sites, int value, GameRandom random)
    {
        var choices = TreasureSites.All.Where(s => TreasureSites.Fits(s, value) && sites.Zone.GetValueOrDefault(s.Definition) < s.ZoneLimit
            && (s.MapLimit is not { } limit || sites.Before.GetValueOrDefault(s.Definition) + (sites.Cycle * (sites.Zone.GetValueOrDefault(s.Definition) + 1)) <= limit)).ToList();
        if (choices.Count == 0)
        {
            return null;
        }

        var roll = random.Next(choices.Sum(s => s.Weight));
        return choices.First(s => (roll -= s.Weight) < 0);
    }

    /// <summary>A place for an obelisk three tiles from the zone's other obelisks.</summary>
    private static MapPosition? Spot(GeneratedMap map, MapObjectDefinition definition, List<MapPosition> tiles, List<MapPosition> placed, GameRandom random) =>
        SettlementPlacer.Find(map, definition, tiles, random, null, closest: false, avoid: placed, spacing: 3);

    /// <summary>
    /// An artifact of the best tier the value reaches; a relic only once per map and only where <paramref name="relic"/> (a zone that is its own
    /// image), else the tier below. A scroll gets its spell here, a random one of its level (ADR-136).
    /// </summary>
    private static ArtifactDefinition? PickArtifact(ArtifactCatalog artifacts, int value, GameRandom random, HashSet<Domain.Common.ArtifactId> relics, bool relic)
    {
        foreach (var tier in new[] { ArtifactTier.Relic, ArtifactTier.Major, ArtifactTier.Minor }.Where(t => ArtifactValue(t) <= value && (relic || t != ArtifactTier.Relic)))
        {
            var choices = artifacts.OfTier(tier).Where(a => tier != ArtifactTier.Relic || !relics.Contains(a.Id)).OrderBy(a => a.Id).ToList();
            if (choices.Count > 0)
            {
                var picked = ArtifactRolls.Pick(choices, random);
                return picked is { ScrollLevel: { } level, Spell: null } && artifacts.ScrollSpells(level) is { Count: > 0 } spells
                    ? artifacts.Get(ArtifactCatalog.WithSpell(picked.Id, spells[random.Next(spells.Count)]))
                    : picked;
            }
        }

        return null;
    }

    /// <summary>
    /// A spell scroll of <paramref name="level"/>, else of the highest level below it the map still allows (a relic's only once), with a random
    /// spell of its level (ADR-136).
    /// </summary>
    private static ArtifactDefinition? PickScroll(ArtifactCatalog artifacts, int level, GameRandom random, HashSet<Domain.Common.ArtifactId> relics, bool relic)
    {
        for (var at = level; at >= 1; at--)
        {
            var choices = Enum.GetValues<ArtifactTier>().SelectMany(artifacts.OfTier)
                .Where(a => a.ScrollLevel == at && a.Spell is null && (a.Tier != ArtifactTier.Relic || (relic && !relics.Contains(ArtifactCatalog.BaseOf(a.Id))))).OrderBy(a => a.Id).ToList();
            if (choices.Count > 0 && artifacts.ScrollSpells(at) is { Count: > 0 } spells)
            {
                var picked = choices[random.Next(choices.Count)];
                return artifacts.Get(ArtifactCatalog.WithSpell(picked.Id, spells[random.Next(spells.Count)]));
            }
        }

        return null;
    }
}
