using System.Globalization;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Artifacts;

/// <summary>One of a hero's numbers and how much it would change.</summary>
public sealed record StatChange(HeroStat Stat, int Change);

/// <summary>
/// What putting an artifact on would change for a hero (ADR-407), for the compare tooltip: the numbers that change, the artifact it takes off to
/// the backpack (as <c>EquipArtifactCommand</c> does when its slot is full), the sets it completes or breaks, and the relics whose pieces would
/// then all be worn or no longer be. <see cref="Refusal"/> says why it cannot be worn at all; nothing else is filled then.
/// </summary>
public sealed record ArtifactWearPreview(
    IReadOnlyList<StatChange> Changes, Common.ArtifactId? TakesOff, IReadOnlyList<string> SetsCompleted, IReadOnlyList<string> SetsBroken,
    IReadOnlyList<Common.ArtifactId> RelicsReady, IReadOnlyList<Common.ArtifactId> RelicsNoLongerReady, KeyedLine? Refusal = null)
{
    private static readonly HeroStat[] Shown = Enum.GetValues<HeroStat>();

    public bool CanWear => Refusal is null;

    /// <summary>Whether it says more than the artifact's own bonus: why it cannot be worn, what it takes off, or a set or relic completed or broken.</summary>
    public bool IsMoreThanItsBonus => !CanWear || TakesOff is not null || SetsCompleted.Count + SetsBroken.Count + RelicsReady.Count + RelicsNoLongerReady.Count > 0;

    /// <summary>
    /// The preview of <paramref name="hero"/> wearing <paramref name="artifact"/> on top of what it wears: from its own backpack, or with
    /// <paramref name="fromOtherHero"/> from the other hero of an exchange (whose artifact taking one off needs room in the backpack). It reads
    /// the state and changes nothing.
    /// </summary>
    public static ArtifactWearPreview Of(GameState state, Hero hero, Common.ArtifactId artifact, bool fromOtherHero = false)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        var catalog = state.Artifacts;
        var definition = catalog.Get(artifact);
        var blocks = catalog.BlockedSlots(definition);
        var worn = hero.Artifacts;
        var takesOff = !worn.HasRoomToWear(definition.Slot) && worn.Worn(definition.Slot).Count > 0 ? worn.Worn(definition.Slot)[0] : (Common.ArtifactId?)null;
        var full = blocks.Append(definition.Slot).GroupBy(s => s)
            .FirstOrDefault(g => worn.Free(g.Key) + (takesOff is not null && g.Key == definition.Slot ? 1 : 0) < g.Count());
        if (full is not null)
        {
            var refusal = full.Key == definition.Slot && takesOff is null
                ? KeyedLine.Of("artifact.wear.blocked", ("slot", definition.Slot))
                : KeyedLine.Of("artifact.wear.needs-slot", ("artifact", definition.Name), ("slot", full.Key));
            return new([], null, [], [], [], [], refusal);
        }

        // From the other hero of an exchange, what it takes off needs a place in the backpack (as GiveArtifactCommand with Wear does).
        if (fromOtherHero && takesOff is not null && worn.BackpackFull)
        {
            return new([], null, [], [], [], [], KeyedLine.Of("artifact.wear.backpack-full", ("hero", hero.Name)));
        }

        var after = new HeroArtifacts();
        var kept = worn.AllWorn.Select(w => w.Id).ToList();
        if (takesOff is { } off)
        {
            kept.Remove(off);
        }

        after.ReplaceWith([.. kept, artifact], [], catalog);
        var bonus = ArtifactBonuses.Compute(catalog, after) with { HomeTown = hero.Bonus.HomeTown };
        var changes = Shown.Select(stat => new StatChange(stat, Value(state, hero, stat, bonus) - Value(state, hero, stat, hero.Bonus)))
            .Where(c => c.Change != 0)
            .ToList();

        var setsBefore = CompleteSets(catalog, worn);
        var setsAfter = CompleteSets(catalog, after);
        var relicsBefore = Ready(catalog, worn);
        var relicsAfter = Ready(catalog, after);
        return new(
            changes,
            takesOff,
            [.. setsAfter.Except(setsBefore)],
            [.. setsBefore.Except(setsAfter)],
            [.. relicsAfter.Except(relicsBefore)],
            [.. relicsBefore.Except(relicsAfter)]);
    }

    /// <summary>
    /// The tooltip's line: <c>+2 Attack, −1 Knowledge; takes off Helm of the Alabaster Unicorn</c>, or the refusal. Where a relic that can then be
    /// assembled is the only news, the numbers are the artifact's own bonus, which its tooltip gives already, and are left out (ADR-757).
    /// </summary>
    public string Describe(ArtifactCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (Refusal is not null)
        {
            return Refusal.Text;
        }

        var parts = new List<string>();
        var onlyReadiesARelic = RelicsReady.Count > 0 && TakesOff is null && SetsCompleted.Count == 0;
        if (Changes.Count > 0 && !onlyReadiesARelic)
        {
            parts.Add(string.Join(", ", Changes.Select(c => Texts.Line(LineOf(c.Stat), ("amount", Signed(c.Change))))));
        }

        if (TakesOff is { } off)
        {
            parts.Add(Texts.Line("artifact.wear.takes-off", ("artifact", catalog.Get(off).Name)));
        }

        parts.AddRange(SetsCompleted.Select(set => Texts.Line("artifact.wear.completes", ("set", set))));
        parts.AddRange(SetsBroken.Select(set => Texts.Line("artifact.wear.breaks", ("set", set))));
        parts.AddRange(RelicsReady.Select(relic => Texts.Line("artifact.wear.relic-ready", ("relic", catalog.Get(relic).Name))));
        parts.AddRange(RelicsNoLongerReady.Select(relic => Texts.Line("artifact.wear.relic-lost", ("relic", catalog.Get(relic).Name))));
        return parts.Count == 0 ? Texts.Line("artifact.wear.no-change") : string.Join("; ", parts);
    }

    private static int Value(GameState state, Hero hero, HeroStat stat, ArtifactBonuses bonus) => stat switch
    {
        HeroStat.Attack => hero.Attack + bonus.Attack,
        HeroStat.Defense => hero.Defense + bonus.Defense,
        HeroStat.SpellPower => hero.SpellPower + bonus.SpellPower,
        HeroStat.Knowledge => hero.Knowledge + bonus.Knowledge,
        HeroStat.Morale => hero.MoraleWith(bonus),
        HeroStat.Luck => hero.LuckWith(bonus),
        HeroStat.Movement => ArenaRules.IsPreparationDay(state) ? ArenaRules.PreparationMovement : MovementAllowance.Daily(hero, state.Creatures, bonus),
        _ => hero.ScoutingRadiusWith(bonus),
    };

    private static List<string> CompleteSets(ArtifactCatalog catalog, HeroArtifacts artifacts) =>
        [.. catalog.Sets.Where(s => catalog.PiecesOf(s.Id).All(p => artifacts.IsWorn(p.Id))).Select(s => s.Name)];

    private static List<Common.ArtifactId> Ready(ArtifactCatalog catalog, HeroArtifacts artifacts) =>
        [.. catalog.Relics.Where(r => r.Pieces.All(artifacts.IsWorn)).Select(r => r.Id)];

    private static string Signed(int value) =>
        value > 0 ? "+" + value.ToString(CultureInfo.InvariantCulture) : "−" + (-value).ToString(CultureInfo.InvariantCulture);

    /// <summary>The line of a number and how much it changes: "+2 Attack".</summary>
    private static string LineOf(HeroStat stat) => stat switch
    {
        HeroStat.Attack => Texts.Key("bonus.attack"),
        HeroStat.Defense => Texts.Key("bonus.defense"),
        HeroStat.SpellPower => Texts.Key("bonus.spell-power"),
        HeroStat.Knowledge => Texts.Key("bonus.knowledge"),
        HeroStat.Morale => Texts.Key("bonus.morale"),
        HeroStat.Luck => Texts.Key("bonus.luck"),
        HeroStat.Movement => Texts.Key("artifact.wear.movement"),
        _ => Texts.Key("artifact.wear.scouting"),
    };
}
