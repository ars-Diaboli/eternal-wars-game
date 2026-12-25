using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Battles;

/// <summary>A part of a town's fortifications in a siege (ADR-099, ADR-106).</summary>
public enum SiegeStructureKind
{
    /// <summary>One of the four wall sections; a destroyed one is a gap the attackers walk through.</summary>
    Wall,

    /// <summary>The gate: the defenders pass, the attackers break it (a war machine in one hit, troops by hitting it, ADR-120).</summary>
    Gate,

    /// <summary>The keep (Citadel): shoots once a round, double damage.</summary>
    Keep,

    /// <summary>One of the two towers (Castle): shoots once a round.</summary>
    Tower,
}

/// <summary>
/// One structure of a siege. Wall sections and the gate stand on the wall line of the field; the keep and the towers stand off the grid (behind
/// the defenders' edge and at the two ends of the wall line), so they block nothing and only the attacker's offensive machine reaches them.
/// </summary>
public sealed class SiegeStructure
{
    internal SiegeStructure(int id, SiegeStructureKind kind, CellRect rect, int health)
    {
        Id = id;
        Kind = kind;
        Rect = rect;
        MaxHealth = health;
        Health = health;
    }

    public int Id { get; }

    public SiegeStructureKind Kind { get; }

    public CellRect Rect { get; }

    public int MaxHealth { get; }

    public int Health { get; internal set; }

    public bool IsStanding => Health > 0;

    /// <summary>Keep and towers shoot at the attackers (ADR-106).</summary>
    public bool Shoots => Kind is SiegeStructureKind.Keep or SiegeStructureKind.Tower;

    /// <summary>Wall sections and the gate stand on the field and block it while they stand.</summary>
    public bool OnField => Kind is SiegeStructureKind.Wall or SiegeStructureKind.Gate;

    internal SiegeStructure Copy() => new(Id, Kind, Rect, MaxHealth) { Health = Health };

    public override string ToString() => $"{Kind} #{Id} {Health}/{MaxHealth}";
}

/// <summary>
/// What a siege is fought at: the town's fort level (1 Fort, 2 Citadel, 3 Castle), its building count (ADR-106) and its town type
/// (<see cref="TownIds"/>), which only sets how the fortifications look (ADR-144); null for an estimate that does not know the town.
/// </summary>
public sealed record SiegeSpec(int FortLevel, int Buildings, Common.TownTypeId? Town = null);

/// <summary>The fortifications of a siege battle (<see cref="BattleState.Siege"/>).</summary>
public sealed class SiegeState
{
    private readonly List<SiegeStructure> _structures;

    internal SiegeState(SiegeSpec spec, IEnumerable<SiegeStructure> structures, IReadOnlyList<CellRect> moat)
    {
        Spec = spec;
        _structures = [.. structures];
        Moat = moat;
    }

    public SiegeSpec Spec { get; }

    public int FortLevel => Spec.FortLevel;

    public IReadOnlyList<SiegeStructure> Structures => _structures;

    /// <summary>The moat's cells in front of the walls (Citadel and Castle); the gate's rows are bridged.</summary>
    public IReadOnlyList<CellRect> Moat { get; }

    /// <summary>The shot of the keep or a tower (<see cref="SiegeRules.ShotDamage"/>).</summary>
    public int ShotDamage(SiegeStructure structure) => SiegeRules.ShotDamage(structure.Kind, Spec.Buildings);

    /// <summary>What entering the moat does to a stack: about two tower shots, 2 × (10 + 2 per building) (ADR-106, placeholder).</summary>
    public int MoatDamage => 2 * (SiegeRules.TowerBaseDamage + (SiegeRules.TowerDamagePerBuilding * Spec.Buildings));

    public SiegeStructure? Find(int id) => _structures.FirstOrDefault(s => s.Id == id);

    /// <summary>The gate (every siege has one).</summary>
    public SiegeStructure Gate => _structures.First(s => s.Kind == SiegeStructureKind.Gate);

    /// <summary>Whether the keep still stands (its shooting stack is safe from melee while it does, ADR-120).</summary>
    public bool KeepStands => _structures.Any(s => s.Kind == SiegeStructureKind.Keep && s.IsStanding);

    /// <summary>Whether a standing wall section or gate blocks the cell for a unit of <paramref name="side"/>: the defenders pass the gate.</summary>
    public bool Blocks(CellPosition cell, BattleSide side) =>
        _structures.Any(s => s.IsStanding && s.OnField && (s.Kind == SiegeStructureKind.Wall || side == BattleSide.Attacker) && s.Rect.Contains(cell));

    /// <summary>Whether the footprint touches the moat (asked on every step of an attacker's search, so a plain walk, ADR-539).</summary>
    public bool InMoat(CellRect rect)
    {
        for (var i = 0; i < Moat.Count; i++)
        {
            if (Moat[i].Intersects(rect))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Where the offensive machine fires by itself (ADR-106): the wall sections, the gate once all four sections are down, then the keep and the
    /// towers (the order after the gate is assumed); null when nothing stands.
    /// </summary>
    public SiegeStructure? AutoTarget()
    {
        var standing = _structures.Where(s => s.IsStanding).ToList();
        return standing.FirstOrDefault(s => s.Kind == SiegeStructureKind.Wall)
               ?? standing.FirstOrDefault(s => s.Kind == SiegeStructureKind.Gate)
               ?? standing.FirstOrDefault(s => s.Kind == SiegeStructureKind.Keep)
               ?? standing.FirstOrDefault(s => s.Kind == SiegeStructureKind.Tower);
    }

    internal SiegeState Copy() => new(Spec, _structures.Select(s => s.Copy()), Moat);
}

/// <summary>
/// Siege rules (ADR-099, ADR-106; numbers are placeholders). Every battle at a town with a Fort is a siege on the 36-wide field: four wall sections
/// and a gate (Fort), the keep and a moat (Citadel), two towers and stronger walls (Castle). There is no free siege catapult: the attacker's
/// offensive machine is the siege engine (<see cref="WarMachines"/>' Ballistics rules). Shots of attacking shooters across a standing wall take the
/// wall's 1/2 cover; the attackers stop in the moat and take its damage.
/// </summary>
public static class SiegeRules
{
    /// <summary>The wall line's column on the 36-wide field: 24 columns for the attackers, 11 behind the walls for the defenders.</summary>
    public const int WallX = BattleState.SiegeWidth - 12;

    /// <summary>The moat is this many columns wide, right in front of the walls.</summary>
    public const int MoatColumns = 2;

    /// <summary>The gate's rows: 4 cells, so that a 4 × 4 creature passes.</summary>
    public const int GateY = 10;

    public const int GateHeight = 4;

    /// <summary>
    /// The gate's hit points (ADR-120, the owner's note): 100, 150 with upgraded fortifications (Citadel and Castle, assumed). A war machine's hit
    /// still breaks it at once; troops wear it down.
    /// </summary>
    public static int GateHealth(int fortLevel) => fortLevel >= 2 ? 150 : 100;

    /// <summary>The gate's Defense against the troops that hit it (ADR-120).</summary>
    public const int GateDefense = 10;

    /// <summary>The most a stack's hit takes off the gate (ADR-120): a big stack needs two or three hits.</summary>
    public const int GateDamageCap = 50;

    /// <summary>Keep and towers have 3 hit points each.</summary>
    public const int TowerHealth = 3;

    public const int TowerBaseDamage = 10;

    public const int TowerDamagePerBuilding = 2;

    /// <summary>The keep's shot is this many times a tower's.</summary>
    public const int KeepShotFactor = 2;

    /// <summary>
    /// A tower's shot (ADR-106, placeholder): <see cref="TowerBaseDamage"/> + <see cref="TowerDamagePerBuilding"/> per building in the town
    /// (<see cref="Buildings"/>); the keep's is <see cref="KeepShotFactor"/> times that.
    /// </summary>
    public static int ShotDamage(SiegeStructureKind kind, int buildings) =>
        (kind == SiegeStructureKind.Keep ? KeepShotFactor : 1) * (TowerBaseDamage + (TowerDamagePerBuilding * buildings));

    /// <summary>A wall section's hit points: 2 (Fort, Citadel), 3 (Castle).</summary>
    public static int WallHealth(int fortLevel) => fortLevel >= 3 ? 3 : 2;

    /// <summary>A town is besieged when it has a Fort (ADR-106); null for a town without one.</summary>
    public static SiegeSpec? SpecOf(Town town) =>
        town.Level(BuiltInBuildings.Fort) is > 0 and var level ? new SiegeSpec(Math.Min(3, level), Buildings(town), town.TownType) : null;

    /// <summary>
    /// The town's buildings for the towers' damage: every built level of every building and dwelling counts as one (an upgrade is a building of its
    /// own, as in HoMM3; assumed).
    /// </summary>
    public static int Buildings(Town town) => town.Buildings.Values.Sum() + town.Dwellings.Values.Sum();

    /// <summary>The fortifications for <paramref name="spec"/> on the siege field.</summary>
    public static SiegeState Create(SiegeSpec spec)
    {
        var wall = WallHealth(spec.FortLevel);
        var height = BattleState.Height;
        var lower = GateY + GateHeight;
        var structures = new List<SiegeStructure>
        {
            new(1, SiegeStructureKind.Wall, new CellRect(WallX, 0, 1, GateY / 2), wall),
            new(2, SiegeStructureKind.Wall, new CellRect(WallX, GateY / 2, 1, GateY - (GateY / 2)), wall),
            new(3, SiegeStructureKind.Wall, new CellRect(WallX, lower, 1, (height - lower) / 2), wall),
            new(4, SiegeStructureKind.Wall, new CellRect(WallX, lower + ((height - lower) / 2), 1, height - lower - ((height - lower) / 2)), wall),
            new(5, SiegeStructureKind.Gate, new CellRect(WallX, GateY, 1, GateHeight), GateHealth(spec.FortLevel)),
        };
        var moat = new List<CellRect>();
        if (spec.FortLevel >= 2)
        {
            structures.Add(new(6, SiegeStructureKind.Keep, new CellRect(BattleState.SiegeWidth, GateY, 2, GateHeight), TowerHealth));
            moat.Add(new CellRect(WallX - MoatColumns, 0, MoatColumns, GateY));
            moat.Add(new CellRect(WallX - MoatColumns, lower, MoatColumns, height - lower));
        }

        if (spec.FortLevel >= 3)
        {
            structures.Add(new(7, SiegeStructureKind.Tower, new CellRect(WallX, -2, 1, 2), TowerHealth));
            structures.Add(new(8, SiegeStructureKind.Tower, new CellRect(WallX, height, 1, 2), TowerHealth));
        }

        return new SiegeState(spec, structures, moat);
    }

    /// <summary>The attacker's offensive machine in a siege.</summary>
    public static bool IsSiegeEngine(BattleState battle, BattleUnit unit) =>
        battle.Siege is not null && unit.Side == BattleSide.Attacker && unit.Machine is { } kind && WarMachines.SlotOf(kind) == WarMachineSlot.Offensive;

    /// <summary>Without Ballistics the siege engine fires by itself, whoever commands its side (ADR-063, ADR-106).</summary>
    public static bool FiresByItself(BattleState battle, BattleUnit unit) =>
        IsSiegeEngine(battle, unit) && WarMachines.FiresAutomatically(battle.Participant(unit.Side).Bonus.Ballistics);

    /// <summary>Why the active unit may not fire at the structure, or null.</summary>
    public static KeyedLine? ShotRefusal(BattleState battle, BattleUnit unit, int structure)
    {
        if (!IsSiegeEngine(battle, unit))
        {
            return KeyedLine.Of("refusal.siege.machine-only");
        }

        return battle.Siege!.Find(structure) is { IsStanding: true } ? null : KeyedLine.Of("refusal.siege.not-standing");
    }

    /// <summary>
    /// Why the active unit may not hit the structure in melee (ADR-120), or null: only the attackers' troops (not war machines) hit, only the
    /// standing gate (wall sections need a war machine or Earthquake).
    /// </summary>
    public static KeyedLine? StructureAttackRefusal(BattleState battle, BattleUnit unit, int structure)
    {
        if (battle.Siege is not { } siege || siege.Find(structure) is not { } target)
        {
            return KeyedLine.Of("refusal.siege.no-structure");
        }

        if (unit.Side != BattleSide.Attacker || unit.IsMachine)
        {
            return KeyedLine.Of("refusal.siege.attackers-only");
        }

        if (target.Kind != SiegeStructureKind.Gate)
        {
            return KeyedLine.Of("refusal.siege.troops-gate-only");
        }

        return target.IsStanding ? null : KeyedLine.Of("refusal.siege.gate-broken");
    }

    /// <summary>
    /// A stack's hit on the gate (ADR-120): its roll × its count, +5 % per point of Attack above the gate's Defense 10 (at most +300 %), −2.5 % per
    /// point below (at most −70 %), halved for a melee penalty, at least 1 and at most <see cref="GateDamageCap"/>.
    /// </summary>
    public static int GateDamage(BattleState battle, BattleUnit unit, int roll)
    {
        var attack = unit.Creature.Attack + battle.Participant(unit.Side).Attack + unit.RageAttack + unit.SpellModifiers.Attack
                     + (battle.IsNative(unit) ? BattleState.NativeAttack : 0);
        long damage = (long)roll * unit.Count;
        damage = attack >= GateDefense
            ? damage * (100 + Math.Min(300, 5 * (attack - GateDefense))) / 100
            : damage * (1000 - Math.Min(700, 25 * (GateDefense - attack))) / 1000;
        if (unit.Creature.Has(Creatures.CapabilityKind.MeleePenalty))
        {
            damage /= 2;
        }

        return (int)Math.Clamp(damage, 1, GateDamageCap);
    }

    /// <summary>Whether a unit of <paramref name="side"/> stops in the moat and takes its damage on entering it (the attackers; assumed).</summary>
    public static bool FearsMoat(BattleState battle, BattleSide side) => battle.Siege is { Moat.Count: > 0 } && side == BattleSide.Attacker;
}
