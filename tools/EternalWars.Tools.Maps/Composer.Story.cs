using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Generation;

namespace EternalWars.Tools.Maps;

/// <summary>The players, the story and the finished map.</summary>
internal sealed partial class Composer
{
    private readonly List<(int Player, MapPosition At)> _heroes = [];
    private readonly List<MapEventDefinition> _events = [];
    private readonly List<string> _rumours = [];
    private readonly List<ConditionDocument> _victory = [];
    private IReadOnlyList<PlayerSlotDocument> _players = [];

    /// <summary>The players in order, the first one human; <paramref name="teams"/> puts them on sides, <paramref name="factions"/> limits their towns.</summary>
    public void Players(int count, int[]? teams = null, string[]? factions = null) =>
        _players = [.. Enumerable.Range(0, count).Select(i => new PlayerSlotDocument(
            Player.ColourNames[i], i == 0, teams?[i], Factions: factions?.Select(f => new TownTypeId(f)).ToList()))];

    /// <summary>The factions one player may take.</summary>
    public void Factions(int player, params string[] factions) =>
        _players = [.. _players.Select((p, i) => i == player ? p with { Factions = [.. factions.Select(f => new TownTypeId(f))] } : p)];

    /// <summary>What every person reads on the first day.</summary>
    public void Story(params string[] lines) => _events.Add(new MapEventDefinition("the story", MapEventKind.Player,
        [new IfAction(new AllCondition([new PlayerIsHumanCondition(), On(1)]), [new DialogueAction([.. lines.Select(l => new DialogueLine("", l))])])]));

    /// <summary>What every person reads on a later day.</summary>
    public void News(int day, params string[] lines) => _events.Add(new MapEventDefinition($"the news of day {day}", MapEventKind.Player,
        [new IfAction(new AllCondition([new PlayerIsHumanCondition(), On(day)]), [new DialogueAction([.. lines.Select(l => new DialogueLine("", l))])])]));

    public void Rumours(params string[] rumours) => _rumours.AddRange(rumours);

    /// <summary>Taking the town also wins the game.</summary>
    public void Prize(Placed town) => _victory.Add(new ConditionDocument(ConditionKind.CaptureTown, Town: town.Id));

    /// <summary>A Seer's Hut whose quest asks for something and pays with <paramref name="rewards"/>.</summary>
    public void Quest(string name, int x, int y, QuestStage quest, string progress, string completion)
    {
        if (Put(BuiltInMapObjects.SeerHut, x, y, o => (QuestSiteDocument)o with { Quest = name }) is not null)
        {
            _events.Add(new MapEventDefinition(name, MapEventKind.Quest, []) { Stages = [quest with { Progress = progress, Completion = completion }] });
        }
    }

    /// <summary>Resources as a quest asks for or pays them.</summary>
    public static ResourceSet Goods(params (ResourceType Resource, int Amount)[] goods) =>
        goods.Aggregate(ResourceSet.Empty, (sum, good) => sum + ResourceSet.Of(good.Resource, good.Amount));

    public static EventAction Gives(ResourceType resource, int amount) => new ResourceAction(resource, new NumberExpr(amount));

    public static EventAction Gives(string artifact) => new ArtifactAction(new ArtifactId(artifact));

    public static EventAction Sends(string creature, int count) => new CreaturesAction(new CreatureId(creature), new NumberExpr(count));

    public static EventAction Teaches(int experience) => new ExperienceAction(new NumberExpr(experience));

    private static CompareCondition On(int day) => new(new QuantityExpr(Quantity.Day), CompareOp.Equal, new NumberExpr(day));

    /// <summary>A Pandora's Box with a message and creatures or goods inside.</summary>
    public Placed? Box(int x, int y, string message, (string Creature, int Count)[]? joins = null, (ResourceType Resource, int Amount)[]? goods = null,
        int experience = 0, (string Creature, int Count)[]? guard = null) =>
        Put(BuiltInMapObjects.PandorasBox, x, y, o => (PandorasBoxDocument)o with
        {
            Message = message,
            Creatures = joins?.Select(c => new StackDocument(new CreatureId(c.Creature), c.Count)).ToList(),
            Resources = goods?.ToDictionary(g => g.Resource, g => g.Amount),
            Experience = experience > 0 ? experience : null,
            Guard = guard?.Select(c => new StackDocument(new CreatureId(c.Creature), c.Count)).ToList(),
        });

    /// <summary>Finishes the map once the recipe has drawn the land and named its places.</summary>
    /// <param name="bare">Without scenery, light and relief: enough to compare the starts.</param>
    /// <param name="compareLots">Candidate lots have different free ground. Exact scenery origins belong to the chosen lot only.</param>
    public GameState Compose(bool bare = false, bool compareLots = false)
    {
        DivideLand();
        foreach (var town in _placed.Where(o => o.Definition.Kind == MapObjectKind.Town))
        {
            if (RegionAt(town.Entrance)?.Player is null && ((TownDocument)_objects[town.Id - 1]).Owner is not null)
            {
                Problems.Add($"The town at {town.At} lies outside its own region.");
            }
        }

        GuardBorders();
        Stock();
        OpenWays();
        var firstFill = _placed.Count;
        if (!bare)
        {
            Dress();
            if (!compareLots)
            {
                ApplyRedressing(firstFill);
            }

            SetMoods();
            ReliefPainter.Paint(Map, _seed, p => RegionAt(p) is { } region ? _regions.IndexOf(region) : 0);
        }

        FitSites(firstFill);
        var document = MapConverter.ToDocument(Map) with
        {
            Name = Map.Name,
            Description = Map.Description,
            Players = _players,
            Heroes = [.. _heroes.OrderBy(h => h.Player).Select((h, i) => new HeroPlacementDocument(i + 1, "Hero", h.Player, h.At.X, h.At.Y, h.At.Level, Placeholder: true))],
            Objects = _objects,
            Events = _events.Count > 0 ? new MapEventSet { Events = _events } : null,
            Rules = _rumours.Count > 0 || _victory.Count > 0 ? new ScenarioRulesDocument(Victory: _victory.Count > 0 ? _victory : null, Rumours: _rumours.Count > 0 ? _rumours : null) : null,
        };
        var state = MapConverter.ToGameState(compareLots ? document : AddSites(document));
        foreach (var hero in state.Heroes)
        {
            var reached = Core.Domain.Editing.MapConnectivity.Reachable(state, hero.Position);
            foreach (var missing in state.Objects.Where(o => o.Footprint.HasVisit && !reached.Contains(o.VisitPosition)))
            {
                Problems.Add($"No route for {hero.Id} to {missing.Definition.Id} at {missing.VisitPosition}.");
            }
        }

        if (!bare)
        {
            ReliefShaper.Level(state.Map, state.Objects);
        }

        return state;
    }

    /// <summary>Gives each region its light and weather, thinned where they would hide what lies on the ground: no more than half a mist, no darker than dusk.</summary>
    private void SetMoods()
    {
        for (Level = 0; Level < Map.Levels; Level++)
        {
            foreach (var p in Tiles())
            {
                if (RegionAt(p)?.Mood is { } mood)
                {
                    var air = Atmospheres.For(Ground(p), new ZoneAtmosphere(mood));
                    var share = Math.Min(0.5 / Math.Max(0.5, air.Mist), 0.26 / Math.Max(0.26, 1 - air.Brightness));
                    Map.SetAtmosphere(p, new ZoneAtmosphere(mood, Intensity: (int)Math.Round(share * 20) * 5));
                }
            }
        }

        Level = 0;
    }
}
