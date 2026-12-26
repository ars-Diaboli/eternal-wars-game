using System.Globalization;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Info;

/// <summary>
/// The information windows (ADR-118, UI-3; ADR-154): one sheet per creature, battle stack, hero, skill, spell, artifact, building and map object,
/// as the viewing player may know it (other players' heroes and armies through Scouting, ADR-125; the map under the fog as remembered).
/// <c>detailed</c> is the "Detailed tooltips" setting: it adds the formulas and the raw numbers. Pure functions of the state and the language
/// (ADR-471): every line is one of the text table's, and a number with an icon is an <see cref="InfoPart"/> of its own.
/// </summary>
public static partial class InfoSheets
{
    // Creatures ---------------------------------------------------------------------------------------------------------------

    /// <summary>A creature type, with a known count or the amount Scouting shows (<paramref name="shown"/>) when it is one of an army's stacks.</summary>
    public static InfoSheet Creature(GameState state, Common.CreatureId creature, bool detailed, ShownStack? shown = null)
    {
        var c = state.Creatures.Get(creature);
        var lines = new List<InfoLine>();
        if (shown is not null)
        {
            lines.Add(Texts.Line("info.count", ("count", shown.Count is { } count ? N(count) : shown.Amount)));
        }

        lines.AddRange(CreatureStats(c, state.Spells));
        if (c.Grows || !c.Cost.IsEmpty)
        {
            lines.Add(InfoLine.Of(Texts.Line("info.cost", ("cost", Cost(c.Cost))), Texts.Line("info.growth", ("growth", c.GrowthText))));
        }

        if (c.UpgradesTo is { } up && state.Creatures.TryGet(up, out var upgraded))
        {
            lines.Add(Texts.Line("info.upgrades-to", ("creature", upgraded.Name)));
        }

        if (detailed)
        {
            lines.Add(new InfoLine(
            [
                Texts.Line("info.map-speed", ("speed", c.MapSpeed)),
                Texts.Line("info.size", ("size", c.Size.Name()), ("cells", c.Size.Cells())),
                .. c.Category == CreatureCategory.None ? [] : new InfoPart[] { Texts.Line("info.class", ("class", c.Category.Name())) },
                .. c.Tags.Count == 0 ? [] : new InfoPart[] { Texts.Line("info.tags", ("tags", string.Join(", ", c.Tags.Select(Texts.Shown)))) },
            ]));
            lines.Add(Texts.Line("info.strength", ("strength", c.FightValue)) + (c.IsRanged ? Texts.Line("info.strength-shooter") : "")
                      + (c.MovesFreely ? Texts.Line("info.strength-flyer") : ""));
        }

        return new InfoSheet(c.Name, c.Town is { } town
            ? Texts.Line("info.creature-of-town", ("tier", c.Tier), ("town", town))
            : Texts.Line("info.creature-neutral", ("tier", c.Tier)), lines);
    }

    /// <summary>A stack whose count the viewer knows exactly (its own), for <see cref="Creature"/>.</summary>
    public static ShownStack Known(CreatureStack stack) => new(stack.Creature, stack.Count, stack.Count, stack.Count);

    /// <summary>A stack in the battle as it stands: its count, the top creature's health, what its hero and its spells add, its shots.</summary>
    public static InfoSheet BattleStack(BattleState battle, BattleUnit unit, bool detailed)
    {
        var c = unit.Creature;
        var attack = DamageCalculator.AttackOf(battle, unit);
        var defense = WithBase(c.Defense, DamageCalculator.DefenseOf(battle, unit));
        var lines = new List<InfoLine>
        {
            unit.IsMachine ? Texts.Line("info.war-machine")
                : InfoLine.Of(Texts.Line("info.count", ("count", unit.Count)), Texts.Line("info.top-health", ("health", unit.TopHealth), ("max", c.Health))),
            InfoLine.Of(InfoPart.Of(InfoStat.Attack, WithBase(c.Attack, attack)),
                InfoPart.Of(InfoStat.Defense, unit.IsDefending ? Texts.Line("info.defending", ("defense", defense)) : defense), Damage(c)),
            new(
            [
                InfoPart.Of(InfoStat.Speed, WithBase(c.Speed, battle.SpeedOf(unit))),
                InfoPart.Of(InfoStat.Initiative, WithBase(c.Initiative, battle.InitiativeOf(unit))),
                .. unit.IsMachine ? [] : new[] { InfoPart.Of(InfoStat.Morale, Signed(battle.MoraleOf(unit))), InfoPart.Of(InfoStat.Luck, Signed(battle.LuckOf(unit))) },
            ]),
        };
        if (c.IsRanged)
        {
            lines.Add(battle.HasUnlimitedShots(unit) ? Texts.Line("info.shots-unlimited") : Texts.Line("info.shots-left", ("left", unit.ShotsLeft), ("shots", c.Shots)));
        }

        if (battle.IsNative(unit))
        {
            lines.Add(Texts.Line("info.native-terrain"));
        }

        lines.Add(unit.HasRetaliated && !c.Has(CapabilityKind.UnlimitedRetaliation) ? Texts.Line("info.has-retaliated") : Texts.Line("info.can-retaliate"));
        lines.AddRange(Capabilities(c, battle.Spells));
        foreach (var spell in unit.Spells)
        {
            var name = battle.Spells.TryGet(spell.Spell, out var known) ? known.Name : spell.Spell;
            lines.Add(spell.TurnsLeft is { } turns ? Texts.Plural("info.under-spell-turns", turns, ("spell", name))
                : Texts.Line("info.under-spell-until", ("spell", name), ("round", spell.UntilRound)));
        }

        if (detailed)
        {
            lines.Add(Texts.Line("info.damage-formula"));
            lines.Add(Texts.Line("info.total-health", ("health", unit.TotalHealth)));
        }

        return new InfoSheet(c.Name, unit.IsMachine ? Texts.Line("info.war-machine") : Texts.Line("info.creature", ("tier", c.Tier)), lines);
    }

    /// <summary>The creature's base numbers, as the creature screen and the recruit window show them.</summary>
    private static IEnumerable<InfoLine> CreatureStats(CreatureDefinition c, SpellCatalog spells)
    {
        yield return InfoLine.Of(InfoPart.Of(InfoStat.Attack, N(c.Attack)), InfoPart.Of(InfoStat.Defense, N(c.Defense)), Damage(c), InfoPart.Of(InfoStat.Health, N(c.Health)));
        var more = new List<InfoPart> { InfoPart.Of(InfoStat.Speed, N(c.Speed)), InfoPart.Of(InfoStat.Initiative, N(c.Initiative)) };
        if (c.IsRanged)
        {
            more.Add(InfoPart.Of(InfoStat.Shots, N(c.Shots)));
        }

        if (c.Morale != 0)
        {
            more.Add(InfoPart.Of(InfoStat.Morale, Signed(c.Morale)));
        }

        if (c.Luck != 0)
        {
            more.Add(InfoPart.Of(InfoStat.Luck, Signed(c.Luck)));
        }

        yield return new InfoLine(more);
        foreach (var line in Capabilities(c, spells))
        {
            yield return line;
        }
    }

    private static InfoPart Damage(CreatureDefinition c) => InfoPart.Of(InfoStat.Damage, $"{N(c.MinDamage)}–{N(c.MaxDamage)}");

    private static IEnumerable<InfoLine> Capabilities(CreatureDefinition c, SpellCatalog spells) => c.Capabilities.Select(k => (InfoLine)Capability(k, spells));

    /// <summary>A creature's special rule in words; a caster's spell is named from the game's spell table.</summary>
    public static string Capability(CreatureCapability capability, SpellCatalog spells) => capability.Kind switch
    {
        CapabilityKind.Flying => Texts.Line("capability.flying"),
        CapabilityKind.Teleporting => Texts.Line("capability.teleporting"),
        CapabilityKind.ManaThief => Texts.Line("capability.mana-thief", ("mana", capability.Value)),
        CapabilityKind.MagicChannel => Texts.Line("capability.magic-channel", ("percent", capability.Value)),
        CapabilityKind.BlindOnHit => Texts.Line("capability.blind-on-hit", ("percent", capability.Value)),
        CapabilityKind.DoubleStrike => Texts.Line("capability.double-strike"),
        CapabilityKind.ShootsTwice => Texts.Line("capability.shoots-twice"),
        CapabilityKind.NoEnemyRetaliation => Texts.Line("capability.no-enemy-retaliation"),
        CapabilityKind.UnlimitedRetaliation => Texts.Line("capability.unlimited-retaliation"),
        CapabilityKind.FirstStrike => Texts.Line("capability.first-strike"),
        CapabilityKind.RangedRetaliation => Texts.Line("capability.ranged-retaliation"),
        CapabilityKind.MeleePenalty => Texts.Line("capability.melee-penalty"),
        CapabilityKind.Breath => Texts.Line("capability.breath"),
        CapabilityKind.Cleave => Texts.Line("capability.cleave"),
        CapabilityKind.MultiHead => Texts.Line("capability.multi-head"),
        CapabilityKind.PackHunter => Texts.Line("capability.pack-hunter", ("percent", capability.Value)),
        CapabilityKind.Relentless => Texts.Line("capability.relentless", ("percent", capability.Value)),
        CapabilityKind.SpellImmunity => capability.Parameter == SpellTags.All ? Texts.Line("capability.immune-to-all")
            : Texts.Line("capability.immune-to", ("tag", capability.Parameter)),
        CapabilityKind.SpellResistance => Texts.Line("capability.spell-resistance", ("level", capability.Value)),
        CapabilityKind.Caster => Texts.Plural("capability.caster", capability.Value,
            ("spell", spells.TryGet(capability.Parameter!, out var spell) ? spell.Name : capability.Parameter)),
        _ => capability.Kind.Name(),
    };

    // Heroes ------------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// A hero: one of the viewer's in full, another player's as the viewer's Scouting shows it (ADR-125). <paramref name="battleMana"/>: the hero
    /// fights a battle (ADR-314), so its mana is the battle's, and its movement and army (on the field) are left out.
    /// </summary>
    public static InfoSheet Hero(GameState state, Hero hero, PlayerId viewer, bool detailed, int? battleMana = null)
    {
        var owner = state.GetPlayer(hero.Owner).Name;
        if (hero.Owner != viewer)
        {
            return ScoutedHero(state, AdventureIntel.ScoutHero(state, hero, viewer), owner);
        }

        var lines = new List<InfoLine>
        {
            HeroStats(hero.TotalAttack, hero.TotalDefense, hero.TotalSpellPower, hero.TotalKnowledge),
            new(
            [
                InfoPart.Of(InfoStat.Morale, Signed(hero.TotalMorale)), InfoPart.Of(InfoStat.Luck, Signed(hero.TotalLuck)),
                InfoPart.Of(InfoStat.Mana, $"{N(battleMana ?? hero.Mana)}/{N(hero.MaxMana)}"),
                .. battleMana is null ? new InfoPart[] { Texts.Line("info.movement", ("movement", hero.MovementPoints), ("max", hero.MaxMovementPoints)) } : [],
            ]),
        };
        if (hero.Specialty is { } specialty)
        {
            lines.Add(Texts.Line("info.specialty", ("specialty", specialty.Describe(state.Spells))));
        }

        if (detailed && hero.Biography is { } biography)
        {
            lines.Add(biography); // the map author's story of the hero (ADR-257)
        }

        lines.Add(SkillsText(hero.Skills.Levels) is { } skills ? Texts.Line("info.skills", ("skills", skills)) : Texts.Line("info.no-skills-yet"));
        if (battleMana is null)
        {
            lines.Add(Texts.Line("info.army", ("army", ArmyText(state, hero.Army.Stacks.Select(s => s.Stack)))));
        }

        if (!hero.Artifacts.IsEmpty)
        {
            var worn = string.Join(", ", hero.Artifacts.AllWorn.Select(w => Texts.Shown(state.Artifacts.Get(w.Id).Name)));
            lines.Add(hero.Artifacts.Backpack.Count > 0 ? Texts.Line("info.artifacts-and-backpack", ("artifacts", worn), ("carried", hero.Artifacts.Backpack.Count))
                : Texts.Line("info.artifacts", ("artifacts", worn)));
        }

        if (detailed)
        {
            var bonus = hero.Bonus;
            lines.Add(Texts.Line("info.base-stats", ("attack", $"{N(hero.Attack)} {Signed(bonus.Attack)}"), ("defense", $"{N(hero.Defense)} {Signed(bonus.Defense)}"),
                ("power", $"{N(hero.SpellPower)} {Signed(bonus.SpellPower)}"), ("knowledge", $"{N(hero.Knowledge)} {Signed(bonus.Knowledge)}")));
            lines.Add(InfoLine.Of(Texts.Line("info.experience", ("experience", hero.Experience), ("next", ExperienceTable.For(hero.Level + 1))),
                Texts.Line("info.scouting-radius", ("radius", hero.ScoutingRadius))));
        }

        return new InfoSheet(hero.Name, Texts.Line("info.hero-of", ("level", hero.Level), ("class", hero.Class.DisplayName()), ("player", owner)), lines);
    }

    /// <summary>
    /// The hero on a side of the battle (ADR-314): one of the viewer's in full, another player's as the Scouting of the viewer's hero in the battle
    /// shows it (<see cref="AdventureIntel.ScoutBattleHero"/>); without its army, which stands on the field, and with the battle's mana. Null when
    /// the side has no hero (or its hero is gone from the game).
    /// </summary>
    public static InfoSheet? BattleHero(GameState state, Battles.BattleState battle, Battles.BattleSide side, PlayerId viewer, bool detailed)
    {
        if (battle.Participant(side).Hero is not { } id || state.FindHero(id) is not { } hero)
        {
            return null;
        }

        return hero.Owner == viewer
            ? Hero(state, hero, viewer, detailed, battle.ManaOf(side))
            : ScoutedHero(state, AdventureIntel.ScoutBattleHero(state, battle, side, viewer)!, state.GetPlayer(hero.Owner).Name, army: false);
    }

    /// <summary>
    /// A hero as an information spell or Scouting shows it (<see cref="AdventureIntel.ScoutHero"/>); <paramref name="army"/> false leaves its army
    /// out.
    /// </summary>
    public static InfoSheet ScoutedHero(GameState state, ShownArmy shown, string owner, bool army = true)
    {
        var lines = new List<InfoLine>();
        if (shown.Details is { } d)
        {
            lines.Add(HeroStats(d.Attack, d.Defense, d.SpellPower, d.Knowledge));
            if (d.Skills is { } known)
            {
                lines.Add(SkillsText(known) is { } skills ? Texts.Line("info.skills", ("skills", skills)) : Texts.Line("info.no-skills"));
            }

            if (d.Spells is { } spells)
            {
                lines.Add(spells.Count == 0 ? Texts.Line("info.no-spells")
                    : Texts.Line("info.spells", ("spells", string.Join(", ", spells.Select(s => state.Spells.TryGet(s, out var spell) ? Texts.Shown(spell.Name) : s)))));
            }

            if (d.WarMachines is { } machines)
            {
                lines.Add(Texts.Line("info.war-machines",
                    ("machines", machines.Count == 0 ? Texts.Line("info.none") : string.Join(", ", machines.Select(m => m.Name())))));
            }
        }
        else
        {
            lines.Add(Texts.Line("info.nothing-scouted"));
        }

        if (army)
        {
            lines.Add(Texts.Line(shown.Veiled ? Texts.Key("info.army-veiled") : Texts.Key("info.army"), ("army", ShownArmyText(state, shown.Stacks))));
        }
        else if (shown.Veiled)
        {
            lines.Add(Texts.Line("info.veiled"));
        }

        lines.Add(shown.ArtifactsHidden ? Texts.Line("info.artifacts-hidden") : shown.Artifacts.Count == 0 ? Texts.Line("info.no-artifacts")
            : Texts.Line("info.artifacts", ("artifacts", string.Join(", ", shown.Artifacts.Select(a => Texts.Shown(state.Artifacts.Get(a).Name))))));
        return new InfoSheet(shown.Name, shown.Details is { } level ? Texts.Line("info.hero-level", ("level", level.Level), ("player", owner))
            : Texts.Line("info.hero", ("player", owner)), lines);
    }

    /// <summary>A hero's four primary stats side by side.</summary>
    private static InfoLine HeroStats(int attack, int defense, int spellPower, int knowledge) => InfoLine.Of(
        InfoPart.Of(InfoStat.Attack, N(attack)), InfoPart.Of(InfoStat.Defense, N(defense)),
        InfoPart.Of(InfoStat.SpellPower, N(spellPower)), InfoPart.Of(InfoStat.Knowledge, N(knowledge)));

    /// <summary>The learned skills with their levels ("Scouting Basic, Logistics Expert"); null when there are none.</summary>
    public static string? SkillsText(IEnumerable<KeyValuePair<SkillId, SkillLevel>> levels)
    {
        var learned = levels.Where(s => s.Value > SkillLevel.None).Select(s => SkillAt(BuiltInSkills.Get(s.Key).Name, s.Value)).ToList();
        return learned.Count == 0 ? null : string.Join(", ", learned);
    }

    private static string SkillAt(string skill, SkillLevel level) => Texts.Line("info.skill-at", ("skill", skill), ("level", level.Name()));

    // Skills, spells, artifacts -----------------------------------------------------------------------------------------------

    /// <summary>A skill, with the level a hero has (<see cref="SkillLevel.None"/> for one shown on its own) and, for that hero, its specialty.</summary>
    public static InfoSheet Skill(SkillId skill, SkillLevel level, bool detailed, Hero? hero = null, SkillLevel? learned = null)
    {
        var definition = BuiltInSkills.Get(skill);
        var group = BuiltInSkills.GroupOf(skill);
        var max = definition.MaxLevel.Name();
        var lines = new List<InfoLine>
        {
            level == SkillLevel.None ? Texts.Line("info.skill-up-to", ("max", max))
                : learned is { } l && l != level ? Texts.Line("info.skill-level-learned", ("level", level.Name()), ("max", max), ("learned", l.Name()))
                : Texts.Line("info.skill-level", ("level", level.Name()), ("max", max)),
            Texts.Shown(definition.Description),
        };
        if (hero is not null && SkillEffects.IsSpecialty(hero, skill))
        {
            lines.Add(hero.Specialty!.Amount == 0
                ? Texts.Line("info.skill-specialty-percent", ("hero", hero.Name), ("percent", SkillEffects.SpecialtyPercentPerLevel))
                : Texts.Line("info.skill-specialty", ("hero", hero.Name), ("amount", hero.Specialty.Amount)));
        }

        if (hero is not null)
        {
            var points = Texts.Line("info.skill-group-learned", ("group", group.Name), ("learned", HeroSkillTable.PointsIn(hero, group)), ("points", SkillGroup.Points));
            lines.Add(detailed ? InfoLine.Of(points, Id(definition.Id)) : points); // always: the skill's tooltip does not count them (ADR-757)
        }
        else if (detailed)
        {
            lines.Add(InfoLine.Of(Texts.Line("info.skill-group", ("group", group.Name), ("points", SkillGroup.Points)), Id(definition.Id)));
        }

        return new InfoSheet(definition.Name, Texts.Line("info.skill", ("group", group.Name)), lines);
    }

    /// <summary>A spell at a rank (1–3), with the hero who would cast it: the cost and, detailed, its numbers at the hero's Spell Power.</summary>
    public static InfoSheet Spell(GameState state, Common.SpellId spell, int rank, bool detailed, Hero? hero = null)
    {
        var definition = state.Spells.Get(spell);
        var lines = new List<InfoLine>
        {
            InfoLine.Of(Texts.Line("info.spell-level", ("level", definition.Level)),
                definition.IsAdventure ? Texts.Line("info.adventure-spell") : Texts.Line("info.battle-spell"),
                Texts.Line("info.element", ("element", definition.Element.Name()))),
            InfoLine.Of(InfoPart.Of(InfoStat.Mana, N(hero is not null && definition.IsAdventure ? AdventureMagic.Cost(state, hero, spell) : definition.Mana))),
        };
        if (definition.Notes.Length > 0)
        {
            lines.Add(Texts.Shown(definition.Notes));
        }

        if (hero is not null)
        {
            lines.Add(Texts.Line("info.casts-at-rank", ("hero", hero.Name), ("rank", Roman(rank)), ("max", Roman(MagicRules.MaxRank(hero, definition))),
                ("skill", BuiltInSkills.Get(MagicRules.MasterySkill(definition.School)).Name)));
        }

        if (detailed)
        {
            var power = hero?.TotalSpellPower;
            for (var r = 1; r <= SpellLevels.MaxRank; r++)
            {
                if (definition.EffectAt(r) is { } effect && (r == 1 || !ReferenceEquals(effect, definition.EffectAt(r - 1))))
                {
                    lines.Add(Texts.Line("info.rank", ("rank", Roman(r)), ("effect", EffectText(effect, power))));
                }
            }

            lines.Add(Texts.Line("info.spell-power-formula"));
        }

        return new InfoSheet(MagicRules.NameAtRank(definition, Math.Max(1, rank)), Texts.Line("info.spell", ("school", definition.School)), lines);
    }

    private static string EffectText(SpellEffect effect, int? power)
    {
        var parts = new List<string> { effect.Kind.Name() };
        if (effect.Amount != 0)
        {
            parts.Add(power is { } p
                ? Texts.Line("info.effect-amount-at-power", ("amount", effect.Amount), ("power", p), ("result", (int)((long)effect.Amount * (10 + p) / 10)))
                : Texts.Line("info.effect-amount", ("amount", effect.Amount)));
        }

        parts.Add(Texts.Line("info.effect-reach", ("reach", effect.Reach.Name())));
        if (effect.AreaSize > 0)
        {
            parts.Add(Texts.Line("info.effect-area", ("size", effect.AreaSize)));
        }

        if (effect.Rounds is { } rounds)
        {
            parts.Add(Texts.Plural("info.effect-rounds", rounds));
        }

        if (effect.Targets > 1)
        {
            parts.Add(Texts.Plural("info.effect-targets", effect.Targets));
        }

        return string.Join(", ", parts);
    }

    /// <summary>An artifact: its tier and slot, what it gives, its relic and set.</summary>
    public static InfoSheet Artifact(GameState state, Common.ArtifactId artifact, bool detailed, Hero? hero = null)
    {
        var a = state.Artifacts.Get(artifact);
        var effects = state.Artifacts.EffectsOf(a);
        var lines = new List<InfoLine> { ArtifactBonuses.Of(effects).Describe(state.Spells) };
        if (a.IsAssembled)
        {
            lines.Add(Texts.Line("info.pieces", ("pieces", string.Join(", ", a.Pieces.Select(p => Texts.Shown(state.Artifacts.Get(p).Name))))));
        }

        lines.AddRange(ArtifactWhole(state, a, hero).Select(line => (InfoLine)line));

        if (a.Notes.Length > 0)
        {
            lines.Add(Texts.Shown(a.Notes));
        }

        if (detailed)
        {
            lines.Add(Texts.Line("info.effects", ("effects", string.Join("; ", effects.Select(e => $"{e.Kind.Name()} {N(e.Value)}{(e.Target is { } t ? $" {t}" : "")}")))));
        }

        return new InfoSheet(a.Name, a.IsAssembled ? Texts.Line("info.relic", ("slot", a.Slot.Name()))
            : Texts.Line("info.artifact", ("tier", a.Tier.Name()), ("slot", a.Slot.Name())), lines);
    }

    /// <summary>
    /// What a relic's piece or a set's piece belongs to (ADR-501), for its information window: the relic or set, how many of its pieces
    /// <paramref name="hero"/> wears, what the whole gives (the set's notes too), and each piece, worn, carried or missing for the hero. Nothing
    /// for an artifact that is neither.
    /// </summary>
    public static IReadOnlyList<string> ArtifactWhole(GameState state, ArtifactDefinition artifact, Hero? hero = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(artifact);
        var artifacts = state.Artifacts;
        var lines = new List<string>();
        if (artifacts.RelicOf(artifact.Id) is { } relicId)
        {
            var relic = artifacts.Get(relicId);
            Whole(Texts.Line("info.piece-of", ("relic", relic.Name)),
                Texts.Line("info.joined", ("bonus", ArtifactBonuses.Of(artifacts.EffectsOf(relic)).Describe(state.Spells))), "", relic.Pieces);
        }

        if (artifact.Set is { } setId)
        {
            var set = artifacts.GetSet(setId);
            var bonus = set.Bonus.Count > 0 ? Texts.Line("info.set-bonus", ("bonus", ArtifactBonuses.Of(set.Bonus).Describe(state.Spells))) : "";
            Whole(Texts.Line("info.set", ("set", set.Name)), bonus, set.Notes, [.. artifacts.PiecesOf(setId).Select(p => p.Id)]);
        }

        return lines;

        void Whole(string name, string bonus, string notes, IReadOnlyList<Common.ArtifactId> pieces)
        {
            lines.Add(hero is null ? $"{name}."
                : Texts.Line("info.pieces-worn", ("whole", name), ("worn", pieces.Count(hero.Artifacts.IsWorn)), ("pieces", pieces.Count)));
            if (bonus.Length > 0)
            {
                lines.Add(bonus);
            }

            if (notes.Length > 0)
            {
                lines.Add(notes);
            }

            lines.AddRange(pieces.Select(p => hero is null ? $"· {Texts.Shown(artifacts.Get(p).Name)}" : Texts.Line(
                hero.Artifacts.IsWorn(p) ? Texts.Key("info.piece-worn") : hero.Artifacts.Has(p) ? Texts.Key("info.piece-carried") : Texts.Key("info.piece-missing"),
                ("piece", artifacts.Get(p).Name))));
        }
    }

    /// <summary>
    /// The relic and the set <paramref name="artifact"/> is a piece of, each with how many of its pieces <paramref name="hero"/> wears ("Ring of the
    /// Magi: 2 of 3 worn"), for its tooltip (ADR-757); <see cref="ArtifactWhole"/> tells the rest.
    /// </summary>
    public static IReadOnlyList<string> ArtifactProgress(GameState state, ArtifactDefinition artifact, Hero hero)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(artifact);
        ArgumentNullException.ThrowIfNull(hero);
        var artifacts = state.Artifacts;
        var lines = new List<string>();
        if (artifacts.RelicOf(artifact.Id) is { } relic)
        {
            lines.Add(Progress(artifacts.Get(relic).Name, artifacts.Get(relic).Pieces));
        }

        if (artifact.Set is { } set)
        {
            lines.Add(Progress(artifacts.GetSet(set).Name, [.. artifacts.PiecesOf(set).Select(p => p.Id)]));
        }

        return lines;

        string Progress(string whole, IReadOnlyList<Common.ArtifactId> pieces) =>
            Texts.Line("info.pieces-worn-of", ("whole", whole), ("worn", pieces.Count(hero.Artifacts.IsWorn)), ("pieces", pieces.Count));
    }

    // Buildings ---------------------------------------------------------------------------------------------------------------

    /// <summary>A town building: what is built of it, and each level with its cost, what it needs and what it gives.</summary>
    public static InfoSheet Building(GameState state, Town town, Common.BuildingId building, bool detailed)
    {
        var catalog = TownRules.Buildings(state, town);
        var built = town.Level(building);
        var max = catalog.MaxLevel(building);
        var lines = new List<InfoLine>
        {
            built == 0 ? Texts.Line("info.not-built") : built == max ? Texts.Line("info.fully-built")
                : Texts.Line("info.built", ("building", catalog.Get(building, built).Name), ("level", built), ("max", max)),
        };
        for (var level = 1; level <= max; level++)
        {
            var row = catalog.Get(building, level);
            var parts = new List<string> { $"{(level <= built ? "✓" : "·")} {Texts.Shown(row.Name)}: {Cost(level <= built ? row.Cost : TownRules.BuildCost(state, town, row))}" };
            if (row.Requires.Count > 0)
            {
                parts.Add(Texts.Line("info.building-needs", ("buildings", string.Join(", ", row.Requires.Select(r => RequirementName(catalog, r))))));
            }

            if (!row.Income.IsEmpty)
            {
                parts.Add(Texts.Line("info.building-pays", ("income", Cost(row.Income))));
            }

            if (row.Growth is { } growth)
            {
                parts.Add(Texts.Line("info.building-growth", ("tier", growth.Tier), ("amount", growth.Amount)));
            }

            lines.Add(string.Join("; ", parts));
        }

        if (BuiltInBuildings.SchoolOf(building) is { } school)
        {
            lines.Add(Texts.Line("info.school-spell", ("school", school)));
        }

        if (detailed)
        {
            lines.Add(catalog.Get(building, 1).Town is { } own ? Texts.Line("info.id-of-town", ("id", building), ("town", own)) : Id(building));
        }

        var name = catalog.Get(building, Math.Max(1, built)).Name;
        return new InfoSheet(name, Texts.Line("info.building-of", ("town", town.Name)), lines);
    }

    /// <summary>A dwelling of the town: the creature line, its growth and what waits there.</summary>
    public static InfoSheet Dwelling(GameState state, Town town, CreatureDefinition line, bool detailed)
    {
        var sheet = Creature(state, line.Id, detailed);
        var level = town.DwellingLevel(line.Id);
        return sheet with
        {
            Lines =
            [
                level switch { 0 => Texts.Line("info.dwelling-not-built"), 1 => Texts.Line("info.dwelling-built"), _ => Texts.Line("info.dwelling-upgraded") },
                Texts.Line("info.dwelling-waiting", ("waiting", town.AvailableOf(line.Id)), ("growth", TownRules.NextWeekGrowth(state, town, line))),
                .. sheet.Lines,
            ],
        };
    }

    private static string RequirementName(BuildingCatalog catalog, BuildingRequirement requirement) =>
        BuiltInBuildings.DwellingTier(requirement.Building) is { } tier
            ? Texts.Line(requirement.Level == 1 ? Texts.Key("info.needs-dwelling") : Texts.Key("info.needs-upgraded-dwelling"), ("tier", tier))
            : catalog.Contains(requirement.Building) ? Texts.Shown(catalog.Get(requirement.Building, requirement.Level).Name) : requirement.ToString();

    // Shared ------------------------------------------------------------------------------------------------------------------

    /// <summary>The detailed windows' line of a definition's id.</summary>
    private static string Id(object id) => Texts.Line("info.id", ("id", id));

    private static string ArmyText(GameState state, IEnumerable<CreatureStack> stacks) =>
        ShownArmyText(state, stacks.Select(Known));

    private static string ShownArmyText(GameState state, IEnumerable<ShownStack> stacks)
    {
        var list = stacks.Select(s => $"{(s.Count is { } count ? N(count) : s.Amount)} {Texts.Shown(state.Creatures.Get(s.Creature).Name)}").ToList();
        return list.Count == 0 ? Texts.Line("info.none") : string.Join(", ", list);
    }

    internal static string Cost(ResourceSet cost)
    {
        var parts = Enum.GetValues<ResourceType>().Where(t => cost[t] != 0)
            .Select(t => Texts.Line("info.amount-of", ("amount", cost[t]), ("resource", t.NameInSentence()))).ToList();
        return parts.Count == 0 ? Texts.Line("info.free") : string.Join(", ", parts);
    }

    private static string WithBase(int baseValue, int value) => value == baseValue ? N(value) : $"{N(value)} ({N(baseValue)} {(value > baseValue ? "+" : "−")} {N(Math.Abs(value - baseValue))})";

    internal static string N(int value) => value.ToString(CultureInfo.InvariantCulture);

    internal static string Signed(int value) => value > 0 ? $"+{N(value)}" : N(value);

    private static string Roman(int rank) => rank switch { 1 => "I", 2 => "II", 3 => "III", _ => N(rank) };
}
