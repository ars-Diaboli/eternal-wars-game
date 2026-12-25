using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Battles;

/// <summary>
/// The combat log of a battle: one line of text per battle event, in the order the events come. It is fed every event
/// in order, from <see cref="BattleStarted"/> on, and keeps what later lines name: the sides (heroes, a town's garrison, a
/// guard), the stacks on the field (those of <see cref="BattleStarted"/> and those that join later: summons, copies, raised
/// skeletons, split parts; ADR-120, ADR-152) and a siege's structures (ADR-106). Spell and creature names come from the
/// game's catalogs. Events without a log line give null. Engine-free, so the 3D battle view and headless tools tell a
/// battle the same way.
/// </summary>
public sealed class BattleNarrator(Func<GameState> state)
{
    private readonly Dictionary<BattleSide, KeyedLine> _sides = [];
    private readonly Dictionary<int, string> _units = [];
    private readonly Dictionary<int, SiegeStructureKind> _structures = [];

    /// <summary>The side's name as the log tells it: its hero, a town's garrison, a guard; the side itself before a battle started.</summary>
    public string SideName(BattleSide side) => _sides.TryGetValue(side, out var name) ? name.Text : side.Name();

    /// <summary>The creature name of a stack on the field, or <c>#id</c> for one the log does not know.</summary>
    public string UnitName(int unit) => _units.TryGetValue(unit, out var name) ? name : $"#{unit}";

    /// <summary>
    /// The log line of <paramref name="e"/>, or null for an event the log does not tell. <see cref="BattleStarted"/> starts a new
    /// battle's log (the game's battle must be set up already) and gives its opening line.
    /// </summary>
    public string? Line(IEvent e) => e switch
    {
        BattleStarted started => Start(started),
        BattleRoundStarted round => Texts.Line("battle.log.round", ("round", round.Round)),
        BattleUnitTeleported teleport => Texts.Line("battle.log.teleported", ("spell", SpellName(teleport.Spell)), ("creature", UnitName(teleport.Unit))),
        BattleUnitTurnRegained regained => Texts.Line(
            regained.InPlace ? Texts.Key("battle.log.turn-regained-in-place") : Texts.Key("battle.log.turn-regained"),
            ("spell", SpellName(regained.Spell)), ("creature", UnitName(regained.Unit))),
        BattleDeploymentStarted deployment => Texts.Line("battle.log.deploying", ("side", SideName(deployment.Side)), ("columns", deployment.Columns)),
        BattleDeploymentEnded => Texts.Line("battle.log.deployed"),
        BattleUnitAttacked attack => Attacked(attack),
        BattleUnitHealed healed => Texts.Line("battle.log.healed", ("health", healed.Healed), ("creature", UnitName(healed.Unit))),
        SiegeStructureShot shot => StructureShot(shot),
        SiegeStructureDamaged damaged => StructureDamaged(damaged),
        BattleUnitSiegeDamaged siege => SiegeDamaged(siege),
        BattleUnitSpellDamaged spell => Texts.Line("battle.log.spell-hits",
            ("spell", SpellName(spell.Spell)), ("creature", UnitName(spell.Unit)), ("damage", spell.Damage), ("killed", spell.Killed)),
        BattleMoraleTriggered morale => Morale(morale),
        BattleUnitSummoned summoned => Summoned(summoned),
        BattleUnitCopied copied => Copied(copied),
        BattleCopyVanished vanished => Texts.Line("battle.log.copy-vanished", ("spell", SpellName(vanished.Spell)), ("creature", UnitName(vanished.Unit))),
        BattleUnitRaised raised => Raised(raised),
        BattleUnitSplit split => Split(split),
        BattleUnitShielded shielded => Texts.Line("battle.log.shielded", ("spell", SpellName(shielded.Spell)), ("martyr", UnitName(shielded.Martyr)),
            ("damage", shielded.Damage), ("creature", UnitName(shielded.Unit)), ("killed", shielded.Killed)),
        BattleManaGained or BattleManaStolen or BattleManaChanneled or BattleSpellPowerSapped => PowerLine(e),
        BattleBlindingHit blinding => Texts.Line("battle.log.blinded", ("creature", UnitName(blinding.Unit)), ("target", UnitName(blinding.Target))),
        BattleRubbleFell rubble => Texts.Plural("battle.log.rubble", rubble.Rubble.Count, ("spell", SpellName(rubble.Spell))),
        BattleUnitActsAgain again => Texts.Line("battle.log.acts-again", ("spell", SpellName(again.Spell)), ("creature", UnitName(again.Unit))),
        BattleUnitReborn reborn => Texts.Line("battle.log.reborn", ("creature", UnitName(reborn.Unit)), ("count", reborn.Count)),
        BattleUnitRevived revived => Texts.Line("battle.log.revived",
            ("spell", SpellName(revived.Spell)), ("creature", UnitName(revived.Unit)), ("health", revived.Health), ("count", revived.Count)),
        BattleSpellDispelled dispelled => Texts.Line("battle.log.dispelled",
            ("by", SpellName(dispelled.By)), ("spell", SpellName(dispelled.Spell)), ("creature", UnitName(dispelled.Unit))),
        BattleUnitSpellbound spellbound => Texts.Line("battle.log.spellbound", ("spell", SpellName(spellbound.Spell)), ("creature", UnitName(spellbound.Unit))),
        BattleUnitStunned stunned => Texts.Line("battle.log.stunned", ("spell", SpellName(stunned.Spell)), ("creature", UnitName(stunned.Unit))),
        BattleCreatureCast cast => Texts.Plural("battle.log.creature-cast", cast.CastsLeft, ("creature", UnitName(cast.Unit)), ("spell", SpellName(cast.Spell))),
        BattleUnitLeftKeep left => Texts.Line("battle.log.left-keep", ("creature", UnitName(left.Unit))),
        BattleSpellCast cast => Texts.Line("battle.log.cast",
            ("side", SideName(cast.Side)), ("spell", SpellName(cast.Spell)), ("cost", cast.Cost), ("mana", cast.Mana)),
        BattleZoneCreated zone => Texts.Line("battle.log.zone", ("spell", SpellName(zone.Spell)), ("round", zone.UntilRound)),
        BattleZoneExpired zone => Texts.Line("battle.log.zone-fades", ("spell", SpellName(zone.Spell))),
        BattleSpellApplied applied => applied.Turns is { } turns
            ? Texts.Plural("battle.log.applied-turns", turns, ("spell", SpellName(applied.Spell)), ("creature", UnitName(applied.Unit)))
            : Texts.Line("battle.log.applied-round", ("spell", SpellName(applied.Spell)), ("creature", UnitName(applied.Unit)), ("round", applied.UntilRound)),
        BattleUnitSideChanged changed => Texts.Line("battle.log.side-changed", ("creature", UnitName(changed.Unit)), ("side", SideName(changed.Side))),
        BattleSpellResisted resisted => Texts.Line("battle.log.resisted", ("creature", UnitName(resisted.Unit)), ("spell", SpellName(resisted.Spell))),
        BattleSpellExpired expired => Texts.Line("battle.log.expired", ("spell", SpellName(expired.Spell)), ("creature", UnitName(expired.Unit))),
        BattleRageGained rage => Texts.Line("battle.log.rage", ("creature", UnitName(rage.Unit)), ("attack", rage.Attack)),
        BattleWarcryUsed warcry => WarcryLine(warcry),
        BattleUnitTerrified terrified => Texts.Line("battle.log.terrified", ("creature", UnitName(terrified.Unit))),
        BattleUnitWaited waited => Texts.Line("battle.log.waits", ("creature", UnitName(waited.Unit))),
        BattleUnitDefended defended => Texts.Line("battle.log.defends", ("creature", UnitName(defended.Unit))),
        BattleUnitDied died => Texts.Line("battle.log.perish", ("creature", UnitName(died.Unit))),
        BattleEnded ended => Ended(ended),
        _ => null,
    };

    /// <summary>A siege structure's name in the log.</summary>
    public static string StructureName(SiegeStructureKind kind) => Texts.Line(kind switch
    {
        SiegeStructureKind.Wall => Texts.Key("battle.structure.wall"),
        SiegeStructureKind.Gate => Texts.Key("battle.structure.gate"),
        SiegeStructureKind.Keep => Texts.Key("battle.structure.keep"),
        _ => Texts.Key("battle.structure.tower"),
    });

    /// <summary>A side's mana or Spell Power changed.</summary>
    private string? PowerLine(IEvent e) => e switch
    {
        BattleManaGained mana => Texts.Line("battle.log.mana-gained",
            ("spell", SpellName(mana.Spell)), ("side", SideName(mana.Side)), ("amount", mana.Gained), ("mana", mana.Mana)),
        BattleManaStolen stolen => Texts.Line("battle.log.mana-stolen",
            ("creature", UnitName(stolen.Unit)), ("amount", stolen.Stolen), ("side", SideName(stolen.From)), ("mana", stolen.FromMana)),
        BattleManaChanneled channeled => Texts.Line("battle.log.mana-channeled",
            ("creature", UnitName(channeled.Unit)), ("amount", channeled.Gained), ("side", SideName(channeled.To)), ("mana", channeled.Mana)),
        BattleSpellPowerSapped sapped => Texts.Line("battle.log.power-sapped",
            ("spell", SpellName(sapped.Spell)), ("side", SideName(sapped.Side)), ("amount", sapped.Lost)),
        _ => null,
    };

    private string SiegeDamaged(BattleUnitSiegeDamaged e) =>
        e.Source == SiegeDamageSource.Moat
            ? Texts.Line("battle.log.moat", ("creature", UnitName(e.Unit)), ("damage", e.Damage), ("killed", e.Killed))
            : Texts.Line("battle.log.structure-shoots",
                ("structure", StructureName(e.Structure is { } id && _structures.TryGetValue(id, out var kind) ? kind : SiegeStructureKind.Tower)),
                ("creature", UnitName(e.Unit)), ("damage", e.Damage), ("killed", e.Killed));

    private string Ended(BattleEnded e) => Texts.Line(e.Reason switch
    {
        BattleEndReason.Retreated => Texts.Key("battle.log.retreats"),
        BattleEndReason.Surrendered => Texts.Key("battle.log.surrenders"),
        _ => Texts.Key("battle.log.wins"),
    }, ("loser", SideName(e.Winner.Opponent())), ("winner", SideName(e.Winner)));

    private string Start(BattleStarted e)
    {
        var game = state();
        var battle = game.Battle!;
        _sides.Clear();
        _units.Clear();
        _structures.Clear();
        foreach (var side in new[] { BattleSide.Attacker, BattleSide.Defender })
        {
            _sides[side] = Named(game, battle.Participant(side));
        }

        foreach (var info in e.Units)
        {
            _units[info.Unit] = battle.GetUnit(info.Unit).Creature.Name;
        }

        foreach (var structure in e.Siege?.Structures ?? [])
        {
            _structures[structure.Structure] = structure.Kind;
        }

        return Texts.Line(e.IsAmbush ? Texts.Key("battle.log.ambush") : Texts.Key("battle.log.start"),
            ("attacker", SideName(BattleSide.Attacker)), ("defender", SideName(BattleSide.Defender)));
    }

    private string Attacked(BattleUnitAttacked e)
    {
        var blow = Texts.Line(e.Kind switch
        {
            BattleAttackKind.Ranged => Texts.Key("battle.log.shoots"),
            BattleAttackKind.Retaliation => Texts.Key("battle.log.strikes-back"),
            BattleAttackKind.RangedRetaliation => Texts.Key("battle.log.shoots-back"),
            BattleAttackKind.Area => Texts.Key("battle.log.also-hits"),
            _ => Texts.Key("battle.log.attacks"),
        }, ("attacker", UnitName(e.Attacker)), ("target", UnitName(e.Target)), ("damage", e.Damage), ("killed", e.Killed));
        return e.Luck switch
        {
            HitLuck.Lucky => $"{blow} {Texts.Line("battle.log.lucky")}",
            HitLuck.Unlucky => $"{blow} {Texts.Line("battle.log.unlucky")}",
            _ => blow,
        };
    }

    private string StructureShot(SiegeStructureShot e)
    {
        var machine = UnitName(e.Machine);
        var name = StructureName(_structures.GetValueOrDefault(e.Structure, SiegeStructureKind.Tower));
        return !e.Hit ? Texts.Line("battle.log.machine-misses", ("machine", machine), ("structure", name))
            : e.Health == 0 ? Texts.Line("battle.log.machine-destroys", ("machine", machine), ("structure", name))
            : Texts.Plural("battle.log.machine-hits", e.Health, ("machine", machine), ("structure", name));
    }

    private string StructureDamaged(SiegeStructureDamaged e)
    {
        var name = StructureName(_structures.GetValueOrDefault(e.Structure, SiegeStructureKind.Tower));
        var who = e.Unit is { } unit ? UnitName(unit) : SpellName(e.Spell ?? string.Empty);
        return e.Health == 0
            ? Texts.Line("battle.log.structure-destroyed", ("attacker", who), ("structure", name))
            : Texts.Plural("battle.log.structure-hit", e.Health, ("attacker", who), ("structure", name), ("damage", e.Damage));
    }

    private string Morale(BattleMoraleTriggered e) => e.Effect switch
    {
        MoraleEffect.ExtraAction => Texts.Line("battle.log.morale-extra", ("creature", UnitName(e.Unit))),
        MoraleEffect.Haste => Texts.Line("battle.log.morale-haste", ("creature", UnitName(e.Unit))),
        MoraleEffect.SkipTurn => Texts.Line("battle.log.morale-skip", ("creature", UnitName(e.Unit))),
        MoraleEffect.Slow => Texts.Line("battle.log.morale-slow", ("creature", UnitName(e.Unit))),
        _ => string.Empty,
    };

    /// <summary>The log line of a warcry (ADR-067).</summary>
    private string WarcryLine(BattleWarcryUsed e) => e.Warcry switch
    {
        Warcry.Rally => Texts.Line("battle.log.rally", ("side", SideName(e.Side)), ("morale", PrimalFury.RallyMorale), ("rounds", PrimalFury.RallyRounds)),
        Warcry.Intimidate => Texts.Line("battle.log.intimidate", ("side", SideName(e.Side)), ("rounds", PrimalFury.IntimidateRounds)),
        _ => Texts.Plural("battle.log.terror", e.Affected.Count, ("side", SideName(e.Side))),
    };

    private string Summoned(BattleUnitSummoned e)
    {
        Join(e.Unit);
        return Texts.Line("battle.log.summoned", ("spell", SpellName(e.Spell)), ("count", e.Added), ("creature", UnitName(e.Unit.Unit)));
    }

    private string Copied(BattleUnitCopied e)
    {
        Join(e.Unit);
        return Texts.Line("battle.log.copied", ("spell", SpellName(e.Spell)), ("creature", UnitName(e.Original)), ("round", e.UntilRound));
    }

    private string Raised(BattleUnitRaised e)
    {
        Join(e.Unit);
        return Texts.Line("battle.log.raised", ("spell", SpellName(e.Spell)), ("count", e.Unit.Count),
            ("raised", state().Creatures.Get(e.Unit.Creature).Name), ("creature", UnitName(e.From)));
    }

    private string Split(BattleUnitSplit e)
    {
        Join(e.Unit);
        return Texts.Line("battle.log.split",
            ("spell", SpellName(e.Spell)), ("taken", e.Unit.Count), ("creature", UnitName(e.From)), ("left", e.FromCount));
    }

    /// <summary>A stack that came onto the field during the battle; one already known (a summoned stack that grew) keeps its name.</summary>
    private void Join(BattleUnitInfo info) => _units.TryAdd(info.Unit, state().Creatures.Get(info.Creature).Name);

    private string SpellName(Common.SpellId spell) => state().Spells.TryGet(spell, out var definition) ? definition.Name : spell.Value;

    /// <summary>Who fights for a side: its hero, a town's garrison, a guard; the side itself for neither.</summary>
    public static string NameOf(GameState state, BattleParticipant participant) => Named(state, participant).Text;

    /// <summary><see cref="NameOf"/> as it is kept through the battle: written in the language chosen each time it is told.</summary>
    private static KeyedLine Named(GameState state, BattleParticipant participant)
    {
        if (participant.Hero is { } hero && state.FindHero(hero) is { } found)
        {
            return KeyedLine.Written(found.Name);
        }

        return participant.Guard is { } guard
            ? state.FindObject(guard) switch
            {
                Town town => KeyedLine.Of("battle.side.garrison", ("town", town.Name)),
                MonsterGuard monster => state.Creatures.TryGet(monster.Creature, out var creature)
                    ? KeyedLine.Of("battle.side.neutral-creature", ("creature", creature.Name))
                    : KeyedLine.Of("battle.side.neutral-monsters"),
                Mine or CreatureDwelling or CreatureBank or PandorasBox => KeyedLine.Of("battle.side.guard", ("site", state.GetObject(guard).Definition.Name)),
                _ => KeyedLine.Of("battle.side.neutral"),
            }
            : KeyedLine.Of(EnumNames.Key(participant.Side));
    }
}
