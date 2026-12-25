using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Generation;

public sealed record TemplateIssue(IssueSeverity Severity, string Message);

/// <summary>
/// Checks a <see cref="MapTemplate"/> before anything is generated from it: errors make it unusable (a start zone without an
/// owner, a zone nobody can reach), warnings point at things that will probably play badly (start zones that differ). A tournament template's
/// zone graph is checked per player (ADR-366): two parts, one around each start zone, with nothing between them.
/// </summary>
public static class TemplateValidator
{
    /// <summary>The largest zone count a template may have (the layout needs room for every zone on the smallest map).</summary>
    public const int MaxZones = 64;

    /// <summary>The most passages (or gate pairs) one connection may make.</summary>
    public const int MaxPassages = 8;

    /// <summary>At least this many tiles per unit of zone weight per level on the smallest allowed size, before a warning.</summary>
    private const int MinTilesPerZone = 200;

    /// <summary>The template's errors and warnings; terrains and start buildings are checked against <paramref name="content"/> (the built-in tables when left out).</summary>
    public static IReadOnlyList<TemplateIssue> Validate(MapTemplate template, ContentCatalogs? content = null)
    {
        ArgumentNullException.ThrowIfNull(template);
        content ??= ContentCatalogs.Default;
        var issues = new List<TemplateIssue>();
        void Error(string message) => issues.Add(new(IssueSeverity.Error, message));
        void Warn(string message) => issues.Add(new(IssueSeverity.Warning, message));

        if (string.IsNullOrWhiteSpace(template.Name))
        {
            Error(Texts.Line("template.check.no-name"));
        }

        Players(template, Error);
        Sizes(template, Error, Warn);

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var zone in template.Zones)
        {
            if (string.IsNullOrWhiteSpace(zone.Id))
            {
                Error(Texts.Line("template.check.no-id"));
            }
            else if (!ids.Add(zone.Id))
            {
                Error(Texts.Line("template.check.id-twice", ("zone", zone.Id)));
            }

            ValidateZone(template, zone, content, Error, Warn);
        }

        if (template.Zones.Count == 0)
        {
            Error(Texts.Line("template.check.no-zones"));
        }

        if (template.Zones.Count > MaxZones)
        {
            Error(Texts.Line("template.check.zones-most", ("most", MaxZones)));
        }

        for (var level = 0; level < template.Levels && template.Zones.Count > 0; level++)
        {
            if (!template.Zones.Any(z => z.Level == level))
            {
                Error(Texts.Line("template.check.empty-level", ("level", level)));
            }
        }

        StartZones(template, Error);
        Connections(template, Error, Warn);
        Tournament(template, Error, Warn);
        Symmetry(template, Error);
        Fairness(template, Warn);
        return issues;
    }

    public static bool IsValid(MapTemplate template, ContentCatalogs? content = null) =>
        Validate(template, content).All(i => i.Severity != IssueSeverity.Error);

    private static void Players(MapTemplate template, Action<string> error)
    {
        if (template.MinPlayers < 2 || template.MaxPlayers > Domain.Game.GameState.MaxPlayers || template.MinPlayers > template.MaxPlayers)
        {
            error(Texts.Line("template.check.players", ("most", Domain.Game.GameState.MaxPlayers)));
        }

        if (template.WeekEvents.ToSettings().Problem() is { } weekEvents)
        {
            error(weekEvents.Text);
        }

        if (template.MaxHeroes is < 1 or > ScenarioRules.HeroLimit)
        {
            error(Texts.Line("template.check.hero-limit", ("most", ScenarioRules.HeroLimit)));
        }

        if (template.MaxHumans is < 1)
        {
            error(Texts.Line("template.check.most-humans"));
        }

        if (template.MinTeams is < 2 || template.MaxTeams is < 2 || template.MinTeams > template.MaxPlayers || template.MaxTeams > Domain.Game.GameState.MaxPlayers
            || template.MinTeams > template.MaxTeams)
        {
            error(Texts.Line("template.check.team-counts", ("players", template.MaxPlayers)));
        }
        else if (template.MinTeams > template.MinPlayers)
        {
            error(Texts.Line("template.check.teams-over-players", ("teams", template.MinTeams), ("players", template.MinPlayers)));
        }
    }

    private static void Sizes(MapTemplate template, Action<string> error, Action<string> warn)
    {
        if (template.Sizes.Count == 0)
        {
            error(Texts.Line("template.check.no-size"));
            return;
        }

        foreach (var size in template.Sizes.Where(s => !MapSizes.Standard.Contains(s)))
        {
            error(Texts.Line("template.check.size", ("size", size), ("sizes", string.Join(", ", MapSizes.Standard))));
        }

        var smallest = template.Sizes.Min();
        var perZone = (long)smallest * smallest * template.Levels / Math.Max(1, template.Zones.Count);
        if (template.Zones.Count > 0 && perZone < MinTilesPerZone)
        {
            warn(Texts.Line("template.check.small-zones", ("size", smallest), ("tiles", perZone)));
        }
    }

    private static void ValidateZone(MapTemplate template, TemplateZone zone, ContentCatalogs content, Action<string> error, Action<string> warn)
    {
        var terrains = content.Terrains;
        var name = zone.Id;
        var isStart = zone.Type is ZoneType.PlayerStart or ZoneType.AiStart;
        if (zone.Atmosphere is { } air && !air.Valid())
        {
            error(Texts.Line("template.check.zone.atmosphere", ("zone", name)));
        }

        if (zone.Size < 1)
        {
            error(Texts.Line("template.check.zone.size", ("zone", name)));
        }

        if (zone.Level < 0 || zone.Level >= template.Levels)
        {
            error(Texts.Plural("template.check.zone.level", template.Levels, ("zone", name), ("level", zone.Level)));
        }

        if (isStart && (zone.Owner is not { } owner || owner < 0 || owner >= template.MaxPlayers))
        {
            error(Texts.Line("template.check.zone.slot", ("zone", name), ("last", template.MaxPlayers - 1)));
        }

        if (!isStart && zone.Owner is not null)
        {
            error(Texts.Line("template.check.zone.no-owner", ("zone", name)));
        }

        if (zone.Team is { } team && (!isStart || team < 0))
        {
            error(Texts.Line("template.check.zone.team", ("zone", name), ("team", team)));
        }

        Range(zone.PlayerTowns, Texts.Key("template.check.zone.town-range"), name, error);
        Range(zone.NeutralTowns, Texts.Key("template.check.zone.neutral-range"), name, error);
        if (isStart && zone.PlayerTowns.Min < 1)
        {
            error(Texts.Line("template.check.zone.no-town", ("zone", name)));
        }

        if (!isStart && zone.PlayerTowns.Max > 0)
        {
            error(Texts.Line("template.check.zone.towns-elsewhere", ("zone", name)));
        }

        foreach (var town in zone.TownTypes ?? [])
        {
            if (!BuiltInMapObjects.PlayableTowns.Contains(town))
            {
                error(Texts.Line("template.check.zone.unknown-town", ("zone", name), ("town", town)));
            }
        }

        foreach (var (resource, count) in zone.Mines)
        {
            if (count < 0)
            {
                error(Texts.Line("template.check.zone.mines", ("zone", name), ("resource", resource.NameInSentence())));
            }
        }

        if (zone.ExtraPiles < 0)
        {
            error(Texts.Line("template.check.zone.piles", ("zone", name)));
        }

        if (zone.Obelisks is < 0 or > Domain.Objects.GrailRules.MaxObelisks)
        {
            error(Texts.Line("template.check.zone.obelisks", ("zone", name), ("obelisks", zone.Obelisks), ("most", Domain.Objects.GrailRules.MaxObelisks)));
        }

        foreach (var band in zone.Treasure)
        {
            if (band.MinValue < 1 || band.MaxValue < band.MinValue)
            {
                error(Texts.Line("template.check.zone.band", ("zone", name), ("low", band.MinValue), ("high", band.MaxValue)));
            }

            // RMG-21 (ADR-418): a count or a density, exactly one, at least 1.
            if ((band.Count, band.Density) is not ((>= 1, null) or (null, >= 1)))
            {
                error(Texts.Line(
                    band.Count is null && band.Density is null ? Texts.Key("template.check.zone.band-neither")
                    : band.Count is not null && band.Density is not null ? Texts.Key("template.check.zone.band-both")
                    : Texts.Key("template.check.zone.band-below"),
                    ("zone", name), ("low", band.MinValue), ("high", band.MaxValue)));
            }
        }

        foreach (var terrain in zone.Terrains ?? [])
        {
            if (!Enum.IsDefined(terrain) || !terrains.IsPassable(terrain))
            {
                error(Texts.Line("template.check.zone.terrain", ("zone", name), ("terrain", terrain.NameInSentence())));
            }
        }

        StartBuildings(zone, name, isStart, content.Buildings, error);
        TemplateLimits.CheckZone(zone, name, error);

        if (zone.Type == ZoneType.Junction && (zone.PlayerTowns.Max > 0 || zone.Treasure.Count > 0))
        {
            warn(Texts.Line("template.check.zone.junction", ("zone", name)));
        }
    }

    /// <summary>Start-zone buildings: known non-dwelling buildings within their levels; dwellings by tier, as many as the 7-of-9 rule allows (ADR-030).</summary>
    private static void StartBuildings(TemplateZone zone, string name, bool isStart, BuildingCatalog buildings, Action<string> error)
    {
        if (!isStart && (zone.StartBuildings is { Count: > 0 } || zone.StartDwellings is { Count: > 0 }))
        {
            error(Texts.Line("template.check.zone.no-buildings", ("zone", name)));
        }

        foreach (var (building, level) in zone.StartBuildings ?? new Dictionary<string, int>())
        {
            if (building.StartsWith("dwelling-", StringComparison.Ordinal))
            {
                error(Texts.Line("template.check.zone.dwelling-listed", ("zone", name), ("building", building)));
            }
            else if (!buildings.Contains(building) || level < 1 || level > buildings.MaxLevel(building))
            {
                error(Texts.Line("template.check.zone.building", ("zone", name), ("building", building), ("level", level)));
            }
        }

        var tiers = zone.StartDwellings ?? [];
        if (tiers.Any(t => t is < 1 or > 5))
        {
            error(Texts.Line("template.check.zone.tier", ("zone", name)));
        }

        var withTier1 = tiers.Contains(1) ? tiers : [.. tiers, 1]; // the tier-1 dwelling picked at setup
        if (withTier1.GroupBy(t => t).Any(g => g.Count() > (g.Key == 5 ? 1 : 2))
            || 5 - withTier1.Where(t => t is >= 1 and <= 5).Distinct().Count() > TownRules.MaxDwellings - withTier1.Count)
        {
            error(Texts.Line("template.check.zone.dwellings", ("zone", name)));
        }
    }

    /// <summary>The range's error is the line <paramref name="wrong"/>, which names the zone.</summary>
    private static void Range(CountRange range, string wrong, string zone, Action<string> error)
    {
        if (range.Min < 0 || range.Max < range.Min)
        {
            error(Texts.Line(wrong, ("zone", zone)));
        }
    }

    private static void StartZones(MapTemplate template, Action<string> error)
    {
        var starts = template.Zones.Where(z => z.Type is ZoneType.PlayerStart or ZoneType.AiStart).ToList();
        if (starts.Count != template.MaxPlayers)
        {
            error(Texts.Line("template.check.start-zones", ("players", template.MaxPlayers), ("zones", starts.Count)));
        }

        foreach (var slot in starts.Where(z => z.Owner is not null).GroupBy(z => z.Owner).Where(g => g.Count() > 1))
        {
            error(Texts.Line("template.check.slot-twice", ("slot", slot.Key)));
        }

        // With every slot taken, the start zones' teams must fit the team counts; locked, nothing at setup can fix them (ADR-117).
        var defaultTeams = ScenarioAssembler.Teams(template, starts.Where(z => z.Owner is not null).Select(z => new PlayerSetup(z.Owner!.Value, "", false, PlayerSetup.RandomTown)).ToList()).Distinct().Count();
        if (template.TeamsLocked && (defaultTeams < (template.MinTeams ?? 1) || defaultTeams > (template.MaxTeams ?? int.MaxValue)))
        {
            error(Texts.Plural("template.check.locked-teams", defaultTeams));
        }

        var humanSlots = starts.Count(z => z.Type == ZoneType.PlayerStart);
        if (humanSlots < Math.Min(template.MinPlayers, template.MaxHumans ?? int.MaxValue))
        {
            error(Texts.Line("template.check.human-starts"));
        }
    }

    private static void Connections(MapTemplate template, Action<string> error, Action<string> warn)
    {
        var pairs = new HashSet<(string, string)>();
        foreach (var c in template.Connections)
        {
            var name = $"{c.From} – {c.To}";
            if (template.Zone(c.From) is not { } from || template.Zone(c.To) is not { } to)
            {
                error(Texts.Line("template.check.connection.no-zone", ("connection", name)));
                continue;
            }

            if (c.From == c.To)
            {
                error(Texts.Line("template.check.connection.itself", ("connection", name)));
                continue;
            }

            if (!pairs.Add(string.CompareOrdinal(c.From, c.To) < 0 ? (c.From, c.To) : (c.To, c.From)))
            {
                error(Texts.Line("template.check.connection.twice", ("connection", name)));
            }

            if (c.Passages is < 1 or > MaxPassages)
            {
                error(Texts.Line("template.check.connection.passages", ("connection", name), ("passages", c.Passages), ("most", MaxPassages)));
            }

            if (c.GuardValue < 0)
            {
                error(Texts.Line("template.check.connection.guard-value", ("connection", name)));
            }

            TemplateLimits.CheckConnection(c, name, error);

            if (c.Kind == ConnectionKind.Wide && c.GuardValue > 0)
            {
                warn(Texts.Line("template.check.connection.wide", ("connection", name)));
            }

            if (c.Kind is not (ConnectionKind.Gate or ConnectionKind.Portal) && from.Level != to.Level)
            {
                error(Texts.Line("template.check.connection.levels", ("connection", name)));
            }

            if (c.Chance is < 1 or > 100)
            {
                error(Texts.Line("template.check.connection.chance", ("connection", name), ("chance", c.Chance)));
            }

            if (c.Guard is { } own && own != ConnectionGuard.Monsters && c.Kind != ConnectionKind.Normal)
            {
                warn(Texts.Line("template.check.connection.guard-kind", ("connection", name), ("guard", own.NameInSentence())));
            }

            var guard = template.GuardOf(c);
            if (c.Colour is not null && guard is not (ConnectionGuard.BorderGuard or ConnectionGuard.BorderGate))
            {
                warn(Texts.Line("template.check.connection.colour", ("connection", name)));
            }

            if (guard == ConnectionGuard.Garrison && c.GuardValue == 0)
            {
                warn(Texts.Line("template.check.connection.garrison", ("connection", name)));
            }
        }

        if (template.Zones.Count > 1 && !template.Tournament) // a tournament's parts are checked per player (Tournament)
        {
            foreach (var zone in template.Zones.Where(z => !template.Connections.Any(c => c.From == z.Id || c.To == z.Id)))
            {
                error(Texts.Line("template.check.zone.no-connection", ("zone", zone.Id)));
            }

            var unreachable = Unreachable(template);
            if (unreachable.Count > 0)
            {
                error(Texts.Line("template.check.not-connected", ("zones", string.Join(", ", unreachable)), ("first", template.Zones[0].Id)));
            }
        }
    }

    /// <summary>
    /// A tournament template (ADR-366): exactly two players who are no allies, and the zone graph in two parts, one per player: every zone is reached
    /// from one start zone by the connections (so each part is connected inside) and no connection, gate or portal joins the two. The hero limit is
    /// always 1, whatever the template says.
    /// </summary>
    private static void Tournament(MapTemplate template, Action<string> error, Action<string> warn)
    {
        if (!template.Tournament)
        {
            return;
        }

        if (template.MinPlayers != 2 || template.MaxPlayers != 2)
        {
            error(Texts.Line("template.check.tournament.players"));
        }

        if (template.MaxHeroes != 1)
        {
            warn(Texts.Line("template.check.tournament.heroes", ("heroes", template.MaxHeroes)));
        }

        var starts = template.Zones.Where(z => z.Type is ZoneType.PlayerStart or ZoneType.AiStart).ToList();
        if (starts.Count != 2)
        {
            return; // StartZones says so
        }

        if (starts[0].Team is { } team && starts[1].Team == team)
        {
            error(Texts.Line("template.check.tournament.allies", ("one", starts[0].Id), ("other", starts[1].Id), ("team", team)));
        }

        var parts = starts.Select(s => template.Reach(s.Id)).ToList();
        if (parts[0].Contains(starts[1].Id))
        {
            error(Texts.Line("template.check.tournament.joined", ("one", starts[0].Id), ("other", starts[1].Id),
                ("way", string.Join(" – ", Way(template, starts[0].Id, starts[1].Id)))));
            return;
        }

        foreach (var zone in template.Zones.Where(z => !parts[0].Contains(z.Id) && !parts[1].Contains(z.Id)))
        {
            error(Texts.Line("template.check.tournament.nobody", ("zone", zone.Id)));
        }
    }

    /// <summary>The zones on a shortest way over the connections from one zone to another (both included), or just the two if there is none.</summary>
    private static List<string> Way(MapTemplate template, string from, string to)
    {
        var back = new Dictionary<string, string>(StringComparer.Ordinal) { [from] = from };
        var queue = new Queue<string>([from]);
        while (queue.TryDequeue(out var current) && current != to)
        {
            foreach (var next in template.Connections.Where(c => c.From == current || c.To == current).Select(c => c.From == current ? c.To : c.From))
            {
                if (back.TryAdd(next, current))
                {
                    queue.Enqueue(next);
                }
            }
        }

        if (!back.ContainsKey(to))
        {
            return [from, to];
        }

        var way = new List<string> { to };
        while (way[^1] != from)
        {
            way.Add(back[way[^1]]);
        }

        way.Reverse();
        return way;
    }

    /// <summary>
    /// Mirrored templates (ADR-070 RMG-9, ADR-117): 2 players by an axis or a half turn, 4 or 8 by a quarter turn; every zone's mirror exists and is
    /// on its level, the mirrors make cycles of the symmetry's order (or a zone is its own image), zones of a cycle are alike, and every connection's
    /// image is a connection like it.
    /// </summary>
    private static void Symmetry(MapTemplate template, Action<string> error)
    {
        if (template.Symmetry == TemplateSymmetry.None)
        {
            if (template.Zones.Any(z => z.Mirror is not null))
            {
                error(Texts.Line("template.check.mirror.no-symmetry"));
            }

            return;
        }

        var order = MapTemplate.Order(template.Symmetry);
        var players = template.Symmetry == TemplateSymmetry.QuarterTurn ? new[] { 4, 8 } : [2];
        if (!players.Contains(template.MaxPlayers))
        {
            error(template.Symmetry == TemplateSymmetry.QuarterTurn
                ? Texts.Line("template.check.mirror.quarter-players", ("symmetry", template.Symmetry), ("players", template.MaxPlayers))
                : Texts.Line("template.check.mirror.two-players", ("symmetry", template.Symmetry), ("players", template.MaxPlayers)));
        }

        var ids = template.Zones.Select(z => z.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var zone in template.Zones.Where(z => z.Mirror is { } m && !ids.Contains(m)))
        {
            error(Texts.Line("template.check.mirror.unknown", ("zone", zone.Id), ("mirror", zone.Mirror)));
        }

        var image = template.MirrorOf();
        if (image.Distinct().Count() != image.Length)
        {
            error(Texts.Line("template.check.mirror.twice"));
            return;
        }

        for (var i = 0; i < image.Length; i++)
        {
            var (zone, mirror) = (template.Zones[i], template.Zones[image[i]]);
            var cycle = 1;
            for (var next = image[i]; next != i && cycle <= order; next = image[next])
            {
                cycle++;
            }

            if (cycle != 1 && cycle != order)
            {
                error(Texts.Line("template.check.mirror.cycle", ("zone", zone.Id), ("cycle", cycle), ("symmetry", template.Symmetry), ("order", order)));
            }

            if (zone.Level != mirror.Level)
            {
                error(Texts.Line("template.check.mirror.levels", ("zone", zone.Id), ("mirror", mirror.Id)));
            }

            if (!Alike(zone, mirror))
            {
                error(Texts.Line("template.check.mirror.differ", ("zone", zone.Id), ("mirror", mirror.Id)));
            }

            if (cycle == 1 && zone.Type is ZoneType.PlayerStart or ZoneType.AiStart)
            {
                error(Texts.Line("template.check.mirror.own-start", ("zone", zone.Id)));
            }
        }

        var index = template.Zones.Select((z, i) => (z.Id, i)).ToDictionary(p => p.Id, p => p.i, StringComparer.Ordinal);
        foreach (var c in template.Connections.Where(c => index.ContainsKey(c.From) && index.ContainsKey(c.To)))
        {
            var (a, b) = (template.Zones[image[index[c.From]]].Id, template.Zones[image[index[c.To]]].Id);
            if (template.Connections.FirstOrDefault(o => (o.From == a && o.To == b) || (o.From == b && o.To == a)) is not { } match
                || match with { From = c.From, To = c.To } != c)
            {
                error(Texts.Line("template.check.mirror.connection", ("from", c.From), ("to", c.To), ("image-from", a), ("image-to", b)));
            }
        }
    }

    private static bool Alike(TemplateZone a, TemplateZone b) =>
        a.Type == b.Type && a.Size == b.Size && a.PlayerTowns == b.PlayerTowns && a.NeutralTowns == b.NeutralTowns && SameMines(a, b) && a.ExtraPiles == b.ExtraPiles
        && a.Obelisks == b.Obelisks
        && a.Treasure.SequenceEqual(b.Treasure) && a.Monsters == b.Monsters && a.MineGuards == b.MineGuards && a.Obstacles == b.Obstacles
        && (a.Terrains ?? []).SequenceEqual(b.Terrains ?? []) && (a.TownTypes ?? []).SequenceEqual(b.TownTypes ?? [])
        && (a.StartDwellings ?? []).SequenceEqual(b.StartDwellings ?? [])
        && (a.StartBuildings ?? new Dictionary<string, int>()).OrderBy(p => p.Key, StringComparer.Ordinal).SequenceEqual((b.StartBuildings ?? new Dictionary<string, int>()).OrderBy(p => p.Key, StringComparer.Ordinal));

    /// <summary>Zones not reachable from the first zone.</summary>
    private static List<string> Unreachable(MapTemplate template)
    {
        var seen = new HashSet<string> { template.Zones[0].Id };
        var queue = new Queue<string>([template.Zones[0].Id]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var next in template.Connections.Where(c => c.From == current || c.To == current).Select(c => c.From == current ? c.To : c.From))
            {
                if (template.Zone(next) is not null && seen.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return template.Zones.Where(z => !seen.Contains(z.Id)).Select(z => z.Id).ToList();
    }

    /// <summary>Warnings about start zones that are not alike: a competitive map should treat every player the same.</summary>
    private static void Fairness(MapTemplate template, Action<string> warn)
    {
        var starts = template.Zones.Where(z => z.Type is ZoneType.PlayerStart or ZoneType.AiStart).ToList();
        if (starts.Count < 2)
        {
            return;
        }

        var first = starts[0];
        foreach (var other in starts.Skip(1))
        {
            if (other.Size != first.Size)
            {
                warn(Texts.Line("template.check.fair.size", ("one", first.Id), ("other", other.Id)));
            }

            if (!SameMines(first, other) || first.ExtraPiles != other.ExtraPiles || TreasureValue(first) != TreasureValue(other)
                || first.PlayerTowns != other.PlayerTowns || first.Monsters != other.Monsters)
            {
                warn(Texts.Line("template.check.fair.contents", ("one", first.Id), ("other", other.Id)));
            }
        }

        var distances = starts.Select(z => (Zone: z, Others: Distances(template, z.Id, starts))).ToList();
        if (distances.Select(d => d.Others.Count == 0 ? 0 : d.Others.Min()).Distinct().Count() > 1)
        {
            warn(Texts.Line("template.check.fair.distance"));
        }
    }

    private static bool SameMines(TemplateZone a, TemplateZone b) =>
        a.Mines.Where(m => m.Value > 0).OrderBy(m => m.Key).SequenceEqual(b.Mines.Where(m => m.Value > 0).OrderBy(m => m.Key));

    /// <summary>The zone's treasure for comparing alike zones: the counted bands' and the bands by density's, apart.</summary>
    private static (long Counted, long ByDensity) TreasureValue(TemplateZone zone) =>
        (zone.Treasure.Sum(t => (long)(t.MinValue + t.MaxValue) * (t.Count ?? 0)), zone.Treasure.Sum(t => (long)(t.MinValue + t.MaxValue) * (t.Density ?? 0)));

    /// <summary>Connection counts from a start zone to each other start zone.</summary>
    private static List<int> Distances(MapTemplate template, string from, List<TemplateZone> starts)
    {
        var distance = new Dictionary<string, int> { [from] = 0 };
        var queue = new Queue<string>([from]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var next in template.Connections.Where(c => c.From == current || c.To == current).Select(c => c.From == current ? c.To : c.From))
            {
                if (distance.TryAdd(next, distance[current] + 1))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return starts.Where(s => s.Id != from && distance.ContainsKey(s.Id)).Select(s => distance[s.Id]).ToList();
    }
}
