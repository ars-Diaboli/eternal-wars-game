using System.Globalization;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Artifacts;

/// <summary>
/// What a hero carries (ADR-061): worn artifacts by slot (<see cref="ArtifactSlots.Capacity"/>) and a backpack of
/// <see cref="ArtifactSlots.BackpackSize"/>. Only the artifact service and map loading change it (internal mutators); every change raises
/// <see cref="Version"/>, so the hero's <see cref="Heroes.Hero.Bonus"/> is worked out again the next time it is read.
/// </summary>
public sealed class HeroArtifacts
{
    private readonly Dictionary<ArtifactSlot, List<Common.ArtifactId>> _worn = [];
    private readonly List<Common.ArtifactId> _backpack = [];

    // The slots worn assembled relics block (ADR-108, ADR-121): one entry per relic worn, its other pieces' slots.
    private readonly List<(Common.ArtifactId Relic, IReadOnlyList<ArtifactSlot> Slots)> _blocks = [];

    public IReadOnlyList<Common.ArtifactId> Backpack => _backpack;

    /// <summary>
    /// Goes up with every change of what is worn or carried: <see cref="Heroes.Hero.Bonus"/> is kept for one version. A count of this object's
    /// changes, not state: it never crosses the wire.
    /// </summary>
    [field: NonSerialized]
    public int Version { get; private set; }

    public bool BackpackFull => _backpack.Count >= ArtifactSlots.BackpackSize;

    public IReadOnlyList<Common.ArtifactId> Worn(ArtifactSlot slot) => _worn.TryGetValue(slot, out var list) ? list : [];

    /// <summary>Everything worn, in paper-doll order.</summary>
    public IEnumerable<(ArtifactSlot Slot, Common.ArtifactId Id)> AllWorn =>
        ArtifactSlots.All.SelectMany(slot => Worn(slot).Select(id => (slot, id)));

    public bool IsEmpty => _backpack.Count == 0 && _worn.Values.All(l => l.Count == 0);

    public bool IsWorn(Common.ArtifactId id) => AllWorn.Any(w => w.Id == id);

    public bool Has(Common.ArtifactId id) => _backpack.Contains(id) || IsWorn(id);

    /// <summary>How many places of a slot worn assembled relics block.</summary>
    public int Blocked(ArtifactSlot slot) => _blocks.Sum(b => b.Slots.Count(s => s == slot));

    /// <summary>Every blocked place: the slot and the relic blocking it, in paper-doll order.</summary>
    public IEnumerable<(ArtifactSlot Slot, Common.ArtifactId Relic)> AllBlocked =>
        ArtifactSlots.All.SelectMany(slot => _blocks.SelectMany(b => b.Slots.Where(s => s == slot).Select(_ => (slot, b.Relic))));

    public bool HasRoomToWear(ArtifactSlot slot) => Free(slot) > 0;

    /// <summary>Free places of a slot: its capacity less what is worn and blocked there.</summary>
    public int Free(ArtifactSlot slot) => ArtifactSlots.Capacity(slot) - Worn(slot).Count - Blocked(slot);

    /// <summary>Whether the artifact fits now: a free place in its slot and in every slot it blocks (<paramref name="blocks"/>).</summary>
    public bool HasRoomFor(ArtifactDefinition artifact, IReadOnlyList<ArtifactSlot> blocks) =>
        blocks.Append(artifact.Slot).GroupBy(s => s).All(g => Free(g.Key) >= g.Count());

    /// <summary>Wears the artifact in its slot; an assembled relic also blocks <paramref name="blocks"/>. False when it does not fit.</summary>
    internal bool Wear(ArtifactDefinition artifact, IReadOnlyList<ArtifactSlot>? blocks = null)
    {
        blocks ??= [];
        if (!HasRoomFor(artifact, blocks))
        {
            return false;
        }

        if (blocks.Count > 0)
        {
            _blocks.Add((artifact.Id, blocks));
        }

        if (!_worn.TryGetValue(artifact.Slot, out var list))
        {
            list = [];
            _worn[artifact.Slot] = list;
        }

        list.Add(artifact.Id);
        Version++;
        return true;
    }

    internal bool RemoveWorn(Common.ArtifactId id)
    {
        foreach (var list in _worn.Values)
        {
            if (list.Remove(id))
            {
                var block = _blocks.FindIndex(b => b.Relic == id);
                if (block >= 0)
                {
                    _blocks.RemoveAt(block);
                }

                Version++;
                return true;
            }
        }

        return false;
    }

    internal bool AddToBackpack(Common.ArtifactId id)
    {
        if (BackpackFull)
        {
            return false;
        }

        _backpack.Add(id);
        Version++;
        return true;
    }

    internal bool RemoveFromBackpack(Common.ArtifactId id)
    {
        if (!_backpack.Remove(id))
        {
            return false;
        }

        Version++;
        return true;
    }

    /// <summary>Checks an editor loadout with the same slot and capacity rules as replacement.</summary>
    internal static bool CanEquip(IEnumerable<Common.ArtifactId> worn, IEnumerable<Common.ArtifactId> backpack, ArtifactCatalog catalog) =>
        Prepare(worn, backpack, catalog, out _) is null;

    private readonly record struct LoadoutIssue(KeyedLine Reason, bool Unknown = false);

    private static LoadoutIssue? Prepare(IEnumerable<Common.ArtifactId> worn, IEnumerable<Common.ArtifactId> backpack,
        ArtifactCatalog catalog, out HeroArtifacts next)
    {
        next = new HeroArtifacts();
        foreach (var id in worn)
        {
            if (!catalog.TryGet(id, out var item))
            {
                return new LoadoutIssue(KeyedLine.Of("refusal.loadout.unknown", ("artifact", id)), Unknown: true);
            }

            if (!next.Wear(item, catalog.BlockedSlots(item)))
            {
                return new LoadoutIssue(KeyedLine.Of("refusal.loadout.no-slot", ("slot", item.Slot), ("artifact", id)));
            }
        }

        foreach (var id in backpack)
        {
            if (!catalog.Contains(id))
            {
                return new LoadoutIssue(KeyedLine.Of("refusal.loadout.unknown", ("artifact", id)), Unknown: true);
            }

            if (!next.AddToBackpack(id))
            {
                return new LoadoutIssue(KeyedLine.Of("refusal.loadout.backpack", ("size", ArtifactSlots.BackpackSize)));
            }
        }

        return null;
    }

    /// <summary>
    /// Sets everything at once (map data, the editor): <paramref name="worn"/> go to the slots their definitions name.
    /// Throws <see cref="InvalidOperationException"/> when something does not fit, <see cref="KeyNotFoundException"/> for an
    /// unknown artifact; the hero is unchanged then.
    /// </summary>
    internal void ReplaceWith(IEnumerable<Common.ArtifactId> worn, IEnumerable<Common.ArtifactId> backpack, ArtifactCatalog catalog)
    {
        if (Prepare(worn, backpack, catalog, out var next) is { } problem)
        {
            throw problem.Unknown ? new KeyNotFoundException(problem.Reason.Text) : new CommandRefusedException(problem.Reason);
        }

        _worn.Clear();
        foreach (var (slot, list) in next._worn)
        {
            _worn[slot] = list;
        }

        _blocks.Clear();
        _blocks.AddRange(next._blocks);
        _backpack.Clear();
        _backpack.AddRange(next._backpack);
        Version++;
    }

    /// <summary>The state digest and logs: <c>head:a,ring:b|backpack:c</c>.</summary>
    public override string ToString() =>
        string.Join(",", AllWorn.Select(w => $"{w.Slot.ToString().ToLowerInvariant()}:{w.Id}")) + "|" + string.Join(",", _backpack);
}

/// <summary>
/// The sum of a hero's worn artifacts (and complete sets): what the rules read instead of looking at the artifacts
/// (ADR-061). The hero works it out when it is read after a change (<see cref="Heroes.Hero.Bonus"/>).
/// </summary>
public sealed record ArtifactBonuses
{
    public static ArtifactBonuses None { get; } = new();

    public int Attack { get; init; }

    public int Defense { get; init; }

    public int SpellPower { get; init; }

    public int Knowledge { get; init; }

    public int Morale { get; init; }

    public int Luck { get; init; }

    public int MovementPercent { get; init; }

    public int MovementFlat { get; init; }

    public int BattleSpeed { get; init; }

    public int MeleePercent { get; init; }

    public int RangedPercent { get; init; }

    public int DamageTakenReductionPercent { get; init; }

    public int RangedDamageTakenReductionPercent { get; init; }

    public ResourceSet Income { get; init; }

    public int TerrainPenaltyReductionPercent { get; init; }

    public int AllSkills { get; init; }

    /// <summary>Levels added to the hero's best magic skill (<see cref="Heroes.Hero.BestMagicSkill"/>).</summary>
    public int BestMagicSkill { get; init; }

    /// <summary>
    /// The hero's own town, where the ring order of <see cref="BestMagicSkill"/>'s tie starts; found by the hero's game (<see cref="Heroes.Hero.JoinedGame"/>),
    /// which knows the roster (null: the ring starts at its first town).
    /// </summary>
    public Common.TownTypeId? HomeTown { get; init; }

    public IReadOnlySet<TerrainType> NativeTerrains { get; init; } = new HashSet<TerrainType>();

    public IReadOnlyDictionary<string, int> Skills { get; init; } = new Dictionary<string, int>();

    public int Sight { get; init; }

    public int ManaADay { get; init; }

    public int ManaMax { get; init; }

    public int CreatureHealthPercent { get; init; }

    public bool NoRetreat { get; init; }

    public int NecromancyPercent { get; init; }

    public int GrowthPercent { get; init; }

    /// <summary>Spell tags the army is immune to.</summary>
    public IReadOnlySet<string> Immunities { get; init; } = new HashSet<string>();

    /// <summary>Percent more effect of the hero's spells by element (lower-case: <c>fire</c>).</summary>
    public IReadOnlyDictionary<string, int> ElementPercent { get; init; } = new Dictionary<string, int>();

    /// <summary>The spell levels known while worn (every school), none when empty.</summary>
    public IReadOnlySet<int> SpellLevels { get; init; } = new HashSet<int>();

    /// <summary>The spells of the worn scrolls (ADR-136), by id.</summary>
    public IReadOnlySet<Common.SpellId> ScrollSpells { get; init; } = new HashSet<Common.SpellId>();

    /// <summary>The highest spell level either side may cast in the hero's battles, or null.</summary>
    public int? SpellLevelCap { get; init; }

    /// <summary>Mana full at the start of each turn (the Wizard's Well).</summary>
    public bool FullMana { get; init; }

    /// <summary>No morale loss for mixed factions (the Angelic Alliance).</summary>
    public bool NoFactionPenalty { get; init; }

    /// <summary>Levels the artifacts add to one skill (not counting <see cref="AllSkills"/>).</summary>
    public int SkillBonus(SkillId skill) => Skills.GetValueOrDefault(skill.Value);

    /// <summary>The percent the artifacts add to spells of the element (none for Magic Arrow's "all" or a bound element).</summary>
    public int ElementBonus(Magic.SpellElement element) => ElementPercent.GetValueOrDefault(element.ToString().ToLowerInvariant());

    /// <summary>Adds up the effects of everything worn, and the bonus of every set whose pieces are all worn.</summary>
    public static ArtifactBonuses Compute(ArtifactCatalog catalog, HeroArtifacts artifacts)
    {
        var effects = new List<ArtifactEffect>();
        var wornIds = new HashSet<Common.ArtifactId>();
        foreach (var (_, id) in artifacts.AllWorn)
        {
            if (catalog.TryGet(id, out var artifact))
            {
                effects.AddRange(catalog.EffectsOf(artifact));
                wornIds.Add(id);
            }
        }

        foreach (var set in catalog.Sets)
        {
            if (catalog.PiecesOf(set.Id).All(p => wornIds.Contains(p.Id)))
            {
                effects.AddRange(set.Bonus);
            }
        }

        return Of(effects);
    }

    public static ArtifactBonuses Of(IEnumerable<ArtifactEffect> effects)
    {
        var list = effects.ToList();
        int Sum(ArtifactEffectKind kind) => list.Where(e => e.Kind == kind).Sum(e => e.Value);

        var income = ResourceSet.Empty;
        var terrains = new HashSet<TerrainType>();
        var skills = new Dictionary<string, int>(StringComparer.Ordinal);
        var immunities = new HashSet<string>(StringComparer.Ordinal);
        var elements = new Dictionary<string, int>(StringComparer.Ordinal);
        var spellLevels = new HashSet<int>();
        var scrollSpells = new HashSet<Common.SpellId>();
        int? cap = null;
        foreach (var e in list)
        {
            switch (e.Kind)
            {
                case ArtifactEffectKind.Immune when e.Target is { } tag:
                    immunities.Add(tag);
                    break;
                case ArtifactEffectKind.ElementPower when e.Target is { } element:
                    elements[element] = elements.GetValueOrDefault(element) + e.Value;
                    break;
                case ArtifactEffectKind.Spells when int.TryParse(e.Target, NumberStyles.Integer, CultureInfo.InvariantCulture, out var from):
                    for (var level = from; level <= e.Value; level++)
                    {
                        spellLevels.Add(level);
                    }

                    break;
                case ArtifactEffectKind.Scroll when e.Target is { } spell:
                    scrollSpells.Add(spell);
                    break;
                case ArtifactEffectKind.NoSpellsAbove:
                    cap = Math.Min(cap ?? int.MaxValue, e.Value);
                    break;
                case ArtifactEffectKind.Income when Enum.TryParse<ResourceType>(e.Target, true, out var resource):
                    income += ResourceSet.Of(resource, e.Value);
                    break;
                case ArtifactEffectKind.NativeTerrain when Enum.TryParse<TerrainType>(e.Target, true, out var terrain):
                    terrains.Add(terrain);
                    break;
                case ArtifactEffectKind.Skill when e.Target is { } skill:
                    skills[skill] = skills.GetValueOrDefault(skill) + e.Value;
                    break;
            }
        }

        return new ArtifactBonuses
        {
            Attack = Sum(ArtifactEffectKind.Attack),
            Defense = Sum(ArtifactEffectKind.Defense),
            SpellPower = Sum(ArtifactEffectKind.SpellPower),
            Knowledge = Sum(ArtifactEffectKind.Knowledge),
            Morale = Sum(ArtifactEffectKind.Morale),
            Luck = Sum(ArtifactEffectKind.Luck),
            MovementPercent = Sum(ArtifactEffectKind.Movement),
            MovementFlat = Sum(ArtifactEffectKind.MovementFlat),
            BattleSpeed = Sum(ArtifactEffectKind.BattleSpeed),
            MeleePercent = Sum(ArtifactEffectKind.MeleeDamage),
            RangedPercent = Sum(ArtifactEffectKind.RangedDamage),
            DamageTakenReductionPercent = Math.Min(90, Sum(ArtifactEffectKind.DamageTaken)),
            RangedDamageTakenReductionPercent = Math.Min(90, Sum(ArtifactEffectKind.RangedDamageTaken)),
            Income = income,
            TerrainPenaltyReductionPercent = Math.Min(100, Sum(ArtifactEffectKind.TerrainPenalty)),
            AllSkills = Sum(ArtifactEffectKind.AllSkills),
            BestMagicSkill = Sum(ArtifactEffectKind.BestMagicSkill),
            NativeTerrains = terrains,
            Skills = skills,
            Sight = Sum(ArtifactEffectKind.Sight),
            ManaADay = Sum(ArtifactEffectKind.ManaADay),
            ManaMax = Sum(ArtifactEffectKind.ManaMax),
            CreatureHealthPercent = Sum(ArtifactEffectKind.CreatureHealth),
            NoRetreat = list.Any(e => e.Kind == ArtifactEffectKind.NoRetreat),
            NecromancyPercent = Sum(ArtifactEffectKind.Necromancy),
            GrowthPercent = Sum(ArtifactEffectKind.Growth),
            Immunities = immunities,
            ElementPercent = elements,
            SpellLevels = spellLevels,
            ScrollSpells = scrollSpells,
            SpellLevelCap = cap,
            FullMana = list.Any(e => e.Kind == ArtifactEffectKind.FullMana),
            NoFactionPenalty = list.Any(e => e.Kind == ArtifactEffectKind.NoFactionPenalty),
        };
    }

    /// <summary>A short line for the hero screen: <c>+3 Attack, +1 morale</c>; scroll spells by name when <paramref name="spells"/> is given.</summary>
    public string Describe(Magic.SpellCatalog? spells = null)
    {
        var parts = new List<string>();
        void Add(int value, string line, params (string Name, object? Value)[] more)
        {
            if (value != 0)
            {
                parts.Add(Texts.Line(line, [("amount", value > 0 ? $"+{value.ToString(CultureInfo.InvariantCulture)}" : value.ToString(CultureInfo.InvariantCulture)), .. more]));
            }
        }

        Add(Attack, Texts.Key("bonus.attack"));
        Add(Defense, Texts.Key("bonus.defense"));
        Add(SpellPower, Texts.Key("bonus.spell-power"));
        Add(Knowledge, Texts.Key("bonus.knowledge"));
        Add(Morale, Texts.Key("bonus.morale"));
        Add(Luck, Texts.Key("bonus.luck"));
        Add(MovementPercent, Texts.Key("bonus.movement"));
        Add(MovementFlat, Texts.Key("bonus.movement-points"));
        Add(BattleSpeed, Texts.Key("bonus.battle-speed"));
        Add(MeleePercent, Texts.Key("bonus.melee-damage"));
        Add(RangedPercent, Texts.Key("bonus.ranged-damage"));
        Add(DamageTakenReductionPercent, Texts.Key("bonus.damage-taken"));
        Add(RangedDamageTakenReductionPercent, Texts.Key("bonus.ranged-damage-taken"));
        foreach (var resource in Enum.GetValues<ResourceType>().OrderByDescending(r => r == ResourceType.Gold))
        {
            Add(Income[resource], Texts.Key("bonus.income"), ("resource", resource.NameInSentence()));
        }

        Add(AllSkills, Texts.Key("bonus.every-skill"));
        Add(BestMagicSkill, Texts.Key("bonus.best-magic-skill"));
        Add(Sight, Texts.Key("bonus.sight"));
        Add(ManaADay, Texts.Key("bonus.mana-a-day"));
        Add(ManaMax, Texts.Key("bonus.maximum-mana"));
        Add(CreatureHealthPercent, Texts.Key("bonus.creature-health"));
        Add(NecromancyPercent, Texts.Key("bonus.necromancy"));
        Add(GrowthPercent, Texts.Key("bonus.growth"));
        foreach (var (element, percent) in ElementPercent.OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            Add(percent, Texts.Key("bonus.element-spells"), ("element", element));
        }

        parts.AddRange(Immunities.Order(StringComparer.Ordinal).Select(tag => Texts.Line("bonus.immune", ("tag", tag))));
        if (SpellLevels.Count > 0)
        {
            parts.Add(Texts.Line("bonus.knows-spells", ("low", SpellLevels.Min()), ("high", SpellLevels.Max())));
        }

        if (ScrollSpells.Count > 0)
        {
            var names = ScrollSpells.Order().Select(id => spells is not null && spells.TryGet(id, out var spell) ? Texts.Shown(spell.Name) : id.Value);
            parts.Add(Texts.Line("bonus.scroll", ("spells", string.Join(", ", names))));
        }

        if (SpellLevelCap is { } cap)
        {
            parts.Add(Texts.Line("bonus.spell-cap", ("level", cap)));
        }

        if (NoRetreat)
        {
            parts.Add(Texts.Line("bonus.no-retreat"));
        }

        if (FullMana)
        {
            parts.Add(Texts.Line("bonus.full-mana"));
        }

        if (NoFactionPenalty)
        {
            parts.Add(Texts.Line("bonus.mixed-factions"));
        }

        return parts.Count == 0 ? Texts.Line("bonus.none") : string.Join(", ", parts);
    }
}
