using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Passive receipts describe actual outcomes. They never roll a reward or inspect a pending choice.</summary>
public static class NoticeText
{
    /// <summary>
    /// What the status bar says in place of a card (ADR-754): resources picked up or collected, a site with nothing left, a mine or dwelling
    /// flagged. Null for everything else: it is worth a card, or is not the map's to tell.
    /// </summary>
    public static string? StatusLine(GameState state, IEvent e) => e switch
    {
        ResourcePileCollected pile => Collected(state, pile.Hero, ResourceSet.Of(pile.Resource, pile.Amount)),
        ResourcesFound found => Collected(state, found.Hero, found.Resources, found.Object),
        LootFound { Artifact: null } loot => Collected(state, loot.Hero, loot.Resources, loot.Object),
        MapObjectFoundEmpty empty => Texts.Line("notice.empty", ("site", SiteName(state, empty.Object) ?? Texts.Line("card.place"))),
        ObjectOwnerChanged { Current: { } owner } flagged when state.FindObject(flagged.Object) is (Mine or CreatureDwelling) and var site =>
            Texts.Line("card.captured", ("site", site.Definition.Name), ("player", state.GetPlayer(owner).Name)),
        _ => null,
    };

    /// <summary>
    /// The site is named while it stands; a pile or a campfire is gone by the time its resources are told. Null for a hero this player's view does
    /// not know (a LAN client's, ADR-193).
    /// </summary>
    private static string? Collected(GameState state, HeroId hero, ResourceSet resources, MapObjectId? from = null)
    {
        if (state.FindHero(hero)?.Name is not { } name)
        {
            return null;
        }

        return resources.IsEmpty ? Texts.Line("notice.nothing", ("hero", name))
            : from is { } id && SiteName(state, id) is { } site
                ? Texts.Line("notice.collected-at", ("hero", name), ("resources", ResourceProviderRules.Describe(resources)), ("site", site))
                : Texts.Line("notice.collected", ("hero", name), ("resources", ResourceProviderRules.Describe(resources)));
    }

    private static string? SiteName(GameState state, MapObjectId id) => state.FindObject(id)?.Definition.Name.ToLowerInvariant();

    /// <summary>What a searched site gave with its artifact.</summary>
    public static string Loot(GameState state, LootFound loot)
    {
        var received = new List<string>();
        if (!loot.Resources.IsEmpty)
        {
            received.Add(ResourceProviderRules.Describe(loot.Resources));
        }

        if (loot.Artifact is { } id)
        {
            received.Add(state.Artifacts.Get(id).Name);
        }

        return string.Join(", ", received);
    }

    public static string Obelisk(GameState state, PlayerId viewer) =>
        PuzzleReport.For(state, viewer) is { } puzzle
            ? Texts.Line("puzzle.notice", ("count", puzzle.Visited), ("total", puzzle.Obelisks),
                ("pieces", puzzle.Revealed), ("all", GrailRules.PieceCount))
            : Texts.Line("puzzle.empty");

    public static string Status(HeroStatus status) =>
        Texts.Line("card.status", ("amount", $"{status.Value:+0;-0;0}"), ("stat", status.Kind),
            ("duration", Texts.Line(status.Expires switch
            {
                StatusExpiry.EndOfWeek => "card.week",
                StatusExpiry.EndOfDay => "card.today",
                _ => "card.battle",
            })));

    /// <summary>The box's message, then what the hero got (ADR-100).</summary>
    public static string Box(GameState state, PandorasBoxOpened opened)
    {
        var c = opened.Received;
        var gains = new List<string>();
        if (!c.Resources.IsEmpty)
        {
            gains.Add(Objects.ResourceProviderRules.Describe(c.Resources));
        }

        foreach (var (amount, what) in new[] { (c.Experience, "experience"), (c.Mana, "mana"), (c.Attack, "Attack"), (c.Defense, "Defense"), (c.SpellPower, "Spell Power"), (c.Knowledge, "Knowledge") })
        {
            if (amount > 0)
            {
                gains.Add($"{amount} {what}");
            }
        }

        if (c.Morale > 0)
        {
            gains.Add($"+{c.Morale} morale for the next battle");
        }

        if (c.Luck > 0)
        {
            gains.Add($"+{c.Luck} luck for the next battle");
        }

        gains.AddRange(c.Skills.Select(s => $"{Heroes.BuiltInSkills.Get(s.Key).Name} ({s.Value})"));
        gains.AddRange(c.Artifacts.Select(a => state.Artifacts.TryGet(a, out var artifact) ? artifact.Name : a.Value));
        gains.AddRange(c.Creatures.Select(s => $"{s.Count} × {(state.Creatures.TryGet(s.Creature, out var creature) ? creature.Name : s.Creature)}"));
        var found = gains.Count == 0 ? "The box is empty, or nothing in it was of use." : $"Inside: {string.Join(", ", gains)}.";
        return opened.Message is { } message ? $"{message}\n\n{found}" : found;
    }

    /// <summary>What a town's unique building gave the visiting hero (ADR-138).</summary>
    public static string Unique(GameState state, UniqueBuildingVisited visited)
    {
        var hero = state.GetHero(visited.Hero);
        var name = state.FindObject(visited.Town) is Towns.Town town
            ? Towns.TownRules.Buildings(state, town).Get(visited.Building, 1).Name
            : visited.Building;
        var gift = Towns.UniqueBuildings.Get(visited.Building)?.Bonus switch
        {
            Towns.UniqueBonus.Stables => $"+{Objects.BuffRules.StablesMovement} movement today and every day until the week ends",
            Towns.UniqueBonus.Attack => "+1 Attack",
            Towns.UniqueBonus.Defense => "+1 Defense",
            Towns.UniqueBonus.Knowledge => "+1 Knowledge",
            Towns.UniqueBonus.SpellPower => "+1 Spell Power",
            Towns.UniqueBonus.Experience => $"+{Towns.UniqueBuildings.ExperienceBonus} experience",
            Towns.UniqueBonus.ManaSpring => $"mana {hero.Mana}/{hero.MaxMana}",
            _ => "its blessing",
        };
        return $"{hero.Name} visits the {name}: {gift}.";
    }
}
