using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Tools.Maps;

/// <summary>Finish an existing lot without drawing its stock, roads or scenery again.</summary>
internal sealed partial class Composer
{
    private readonly List<Func<int, MapObjectDocument>> _exactSites = [];
    private readonly Dictionary<int, TownTypeId[]> _shrineSchools = [];
    private readonly List<MapEventDefinition> _siteEvents = [];
    private readonly List<EventCell> _siteCells = [];

    // Apply after FitSites. Some scatter IDs can be missing, so allocate above the last used ID.
    // During lot ranking the exact cells belong to a different layout, just as for Redress.
    internal MapDocument AddSites(MapDocument map)
    {
        if (_exactSites.Count == 0 && _shrineSchools.Count == 0) return map;

        var next = map.HighestObjectId ?? map.Objects.Max(o => o.Id);
        var events = map.Events ?? MapEventSet.Empty;
        var sites = map.Objects.ToList();
        foreach (var (level, schools) in _shrineSchools)
        {
            var generic = BuiltInMapObjects.ShrineId(level);
            var nextSchool = 0;
            for (var i = 0; i < sites.Count; i++)
            {
                if (sites[i].Definition != generic) continue;
                if (nextSchool < schools.Length)
                {
                    sites[i] = sites[i] with { Definition = BuiltInMapObjects.ShrineId(level, schools[nextSchool]) };
                }

                nextSchool++;
            }

            if (nextSchool != schools.Length) Problems.Add($"Found {nextSchool} level {level} shrines for {schools.Length} schools.");
        }

        sites.AddRange(_exactSites.Select(site => site(++next)));
        return map with
        {
            Objects = sites,
            HighestObjectId = null,
            Events = _siteEvents.Count == 0 ? map.Events : events with
            {
                Events = [.. events.Events, .. _siteEvents],
                Cells = [.. events.Cells, .. _siteCells],
            },
        };
    }

    // Stock order within a tier is stable even if a building moves during fitting. Keep the
    // region's school attached to its own shrine and leave the lot's random draws untouched.
    public void ShrineSchools(int level, params TownTypeId[] schools) => _shrineSchools.Add(level, schools);

    public void ExactSite(string id, int x, int y, int level = 0, Func<MapObjectDocument, MapObjectDocument>? make = null)
    {
        var site = Content.Objects.Get(id);
        _exactSites.Add(number =>
        {
            var plain = Plain(site, number, new MapPosition(x, y, level));
            return make is null ? plain : make(plain);
        });
    }

    public void OneWay((int X, int Y) from, (int X, int Y) to)
    {
        // Allocate the exit immediately before its entrance. Walking back must be possible without the portal.
        ExactSite(BuiltInMapObjects.OneWayMonolithExit, to.X, to.Y);
        ExactSite(BuiltInMapObjects.OneWayMonolithEntrance, from.X, from.Y, make: o => (GateEntranceDocument)o with { Exit = o.Id - 1 });
    }

    public void Border(ObjectColour colour, (int X, int Y) tent, (int X, int Y) gate)
    {
        ExactSite(BuiltInMapObjects.ColouredId(BuiltInMapObjects.KeymasterTent, colour), tent.X, tent.Y);
        ExactSite(BuiltInMapObjects.ColouredId(BuiltInMapObjects.BorderGate, colour), gate.X, gate.Y);
    }

    public void Lookout(ObjectColour colour, (int X, int Y) eye, params (int X, int Y)[] windows)
    {
        ExactSite(BuiltInMapObjects.ColouredId(BuiltInMapObjects.MagiEye, colour), eye.X, eye.Y);
        foreach (var window in windows)
        {
            ExactSite(BuiltInMapObjects.ColouredId(BuiltInMapObjects.MagiWindow, colour), window.X, window.Y);
        }
    }

    public void Outpost(string id, int x, int y, params (string Creature, int Count)[] troops) =>
        ExactSite(id, x, y, make: o => (GarrisonDocument)o with
        {
            Troops = [.. troops.Select((t, i) => new ArmySlotDocument(i, new CreatureId(t.Creature), t.Count))],
        });

    public void QuestGate(int x, int y, string name, QuestStage requirement)
    {
        ExactSite(BuiltInMapObjects.QuestGate, x, y, make: o => (QuestSiteDocument)o with { Quest = name });
        _siteEvents.Add(new MapEventDefinition(name, MapEventKind.Quest, []) { Stages = [requirement] });
    }

    public void Challenge(int x, int y, string name, QuestionAction fight)
    {
        ExactSite(BuiltInMapObjects.CombatPlace, x, y);
        _siteCells.Add(new EventCell(x, y + 1, 0, name));
        _siteEvents.Add(new MapEventDefinition(name, MapEventKind.Hero, [fight]));
    }
}
