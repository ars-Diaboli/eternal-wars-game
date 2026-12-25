using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Editing;

/// <summary>Places and removes heroes and edits their stats, type, army, war machines, artifacts and spells.</summary>
public sealed class HeroEditor
{
    private readonly EditorContext _context;

    private readonly MapMover _mover;

    internal HeroEditor(EditorContext context, MapMover mover) => (_context, _mover) = (context, mover);

    private Game.GameState Scenario => _context.Scenario;

    public EditResult Place(PlayerId owner, MapPosition position, string name, out HeroId id)
    {
        id = default;
        var check = CanPlace(owner, position);
        if (check != EditResult.Ok)
        {
            return check;
        }

        var hero = new Hero(Scenario.NextHeroId(), name, owner, position);
        id = hero.Id;
        _context.RunPlacement(Texts.Line("edit.hero.place", ("hero", name)), () => _context.AddHero(hero), () => _context.RemoveHero(hero));
        return EditResult.Ok;
    }

    /// <summary>Whether a new hero of <paramref name="owner"/> may stand on <paramref name="position"/>: what <see cref="Place"/> checks.</summary>
    public EditResult CanPlace(PlayerId owner, MapPosition position)
    {
        if (!Scenario.HasPlayer(owner))
        {
            return EditResult.UnknownPlayer;
        }

        if (Scenario.HighestHeroId >= Game.GameState.MaxHeroId)
        {
            return EditResult.HeroLimit;
        }

        return PlacementRules.FitsHero(Scenario, position, owner) is var fits and not EditResult.Ok ? fits
            : Scenario.HeroLimitReached(owner) ? EditResult.HeroLimit
            : EditResult.Ok;
    }

    /// <summary>Moves a hero to <paramref name="position"/> on its level, under placement's rules (<see cref="MapMover"/>).</summary>
    public EditResult Move(HeroId id, MapPosition position) =>
        _context.Hero(id) is not { } hero ? EditResult.InvalidTarget
        : position.Level != hero.Position.Level ? EditResult.InvalidValue
        : _mover.Move(Texts.Line("edit.hero.move", ("hero", hero.Name)), [], [hero], position.X - hero.Position.X, position.Y - hero.Position.Y);

    public EditResult Remove(HeroId id)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        var index = -1;
        _context.Run(Texts.Line("edit.hero.remove", ("hero", hero.Name)), () => index = _context.RemoveHero(hero), () => _context.AddHero(hero, index));
        return EditResult.Ok;
    }

    /// <summary>Sets primary stats and Tactics; Spell Power and Knowledge stay as they are when omitted.</summary>
    public EditResult SetStats(HeroId id, int attack, int defense, SkillLevel tactics, int? spellPower = null, int? knowledge = null)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        if (attack < 0 || defense < 0 || spellPower < 0 || knowledge < 0 || !Enum.IsDefined(tactics) || tactics > BuiltInSkills.Get(BuiltInSkills.Tactics).MaxLevel)
        {
            return EditResult.InvalidValue;
        }

        Edit(hero, Texts.Line("edit.hero.edit", ("hero", hero.Name)), () => (hero.Attack, hero.Defense, hero.Tactics, hero.SpellPower, hero.Knowledge),
            value => (hero.Attack, hero.Defense, hero.Tactics, hero.SpellPower, hero.Knowledge) = value,
            (attack, defense, tactics, spellPower ?? hero.SpellPower, knowledge ?? hero.Knowledge));
        return EditResult.Ok;
    }

    /// <summary>Renames a hero (ADR-257): trimmed, 1 to <see cref="Hero.NameLength"/> characters, not only digits (a number is a hero's id).</summary>
    public EditResult SetName(HeroId id, string name)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > Hero.NameLength || name.Trim().All(char.IsAsciiDigit))
        {
            return EditResult.InvalidValue;
        }

        Edit(hero, Texts.Line("edit.hero.rename", ("hero", hero.Name)), () => hero.Name, value => hero.Name = value, name.Trim());
        return EditResult.Ok;
    }

    /// <summary>A hero's biography (ADR-257), at most <see cref="Hero.BiographyLength"/> characters; blank takes it away.</summary>
    public EditResult SetBiography(HeroId id, string? biography)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        var next = string.IsNullOrWhiteSpace(biography) ? null : biography.Trim();
        if (next?.Length > Hero.BiographyLength)
        {
            return EditResult.InvalidValue;
        }

        Edit(hero, Texts.Line("edit.hero.biography", ("hero", hero.Name)), () => hero.Biography, value => hero.Biography = value, next);
        return EditResult.Ok;
    }

    /// <summary>The roster hero whose portrait a hero shows (ADR-257); null = its own roster entry's. Refused for a hero not in the roster.</summary>
    public EditResult SetPortrait(HeroId id, HeroTypeId? rosterHero)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        if (rosterHero is { } portrait && !Scenario.HeroRoster.Contains(portrait))
        {
            return EditResult.InvalidValue;
        }

        Edit(hero, Texts.Line("edit.hero.portrait", ("hero", hero.Name)), () => hero.Portrait, value => hero.Portrait = value, rosterHero);
        return EditResult.Ok;
    }

    /// <summary>
    /// A hero's level in one skill (ADR-257's starting skills), <see cref="SkillLevel.None"/> to unlearn it. Refused for an unknown skill, a level
    /// above the skill's maximum, or a new group when the hero already has <see cref="HeroSkills.MaxGroups"/>.
    /// </summary>
    public EditResult SetSkill(HeroId id, SkillId skill, SkillLevel level)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        if (!BuiltInSkills.Contains(skill) || !Enum.IsDefined(level) || level > BuiltInSkills.Get(skill).MaxLevel)
        {
            return EditResult.InvalidValue;
        }

        var group = BuiltInSkills.Get(skill).Group;
        if (level != SkillLevel.None && hero.Skills.Level(skill) == SkillLevel.None && !hero.Skills.Groups.Contains(group)
            && hero.Skills.Groups.Count() >= HeroSkills.MaxGroups)
        {
            return EditResult.InvalidValue;
        }

        Edit(hero, Texts.Line("edit.hero.skill", ("hero", hero.Name), ("skill", BuiltInSkills.Get(skill).Name)), () => hero.Skills.Level(skill),
            value => hero.Skills.Set(skill, value), level);
        return EditResult.Ok;
    }

    /// <summary>Sets which war machines a hero owns (ADR-056).</summary>
    public EditResult SetWarMachines(HeroId id, IReadOnlySet<WarMachineSlot> machines)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        if (machines.Any(m => !Enum.IsDefined(m)))
        {
            return EditResult.InvalidValue;
        }

        IReadOnlyList<WarMachineSlot> next = machines.ToList();
        Edit(hero, Texts.Line("edit.hero.war-machines", ("hero", hero.Name)), () => hero.WarMachines.ToList(), value => hero.SetWarMachines(value), next,
            EditorContext.SameItems<WarMachineSlot>);
        return EditResult.Ok;
    }

    /// <summary>
    /// Sets what a hero wears (ids; each goes to the slot its definition names) and carries (ADR-061). Refused when an
    /// artifact is unknown, does not fit its slots, or the backpack would overflow.
    /// </summary>
    public EditResult SetArtifacts(HeroId id, IReadOnlyList<Common.ArtifactId> worn, IReadOnlyList<Common.ArtifactId> backpack)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        var next = (Worn: worn.ToList(), Backpack: backpack.ToList());
        if (!Artifacts.HeroArtifacts.CanEquip(next.Worn, next.Backpack, Scenario.Artifacts))
        {
            return EditResult.InvalidValue;
        }

        _context.Edit(
            Texts.Line("edit.hero.artifacts", ("hero", hero.Name)),
            () => (Worn: hero.Artifacts.AllWorn.Select(w => w.Id).ToList(), Backpack: hero.Artifacts.Backpack.ToList()),
            set =>
            {
                hero.Artifacts.ReplaceWith(set.Worn, set.Backpack, Scenario.Artifacts);
                _context.Publish(new HeroArtifactsChanged(hero.Id));
            },
            next,
            (a, b) => a.Worn.SequenceEqual(b.Worn) && a.Backpack.SequenceEqual(b.Backpack));
        return EditResult.Ok;
    }

    /// <summary>Sets a hero's morale and luck (−5…+5, ADR-053).</summary>
    public EditResult SetMoraleAndLuck(HeroId id, int morale, int luck)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        if (Math.Abs(morale) > MoraleAndLuck.Limit || Math.Abs(luck) > MoraleAndLuck.Limit)
        {
            return EditResult.InvalidValue;
        }

        Edit(hero, Texts.Line("edit.hero.morale-luck", ("hero", hero.Name)), () => (hero.Morale, hero.Luck),
            value => (hero.Morale, hero.Luck) = value, (morale, luck));
        return EditResult.Ok;
    }

    /// <summary>
    /// Makes a hero one of the roster (<see cref="Game.GameState.HeroRoster"/>), taking over its name, class, preferred
    /// creature, specialty, stats and starting skills; null turns it back into a custom hero (identity cleared, stats kept).
    /// </summary>
    public EditResult SetType(HeroId id, HeroTypeId? type)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        if (type is { } roster && !Scenario.HeroRoster.Contains(roster))
        {
            return EditResult.InvalidValue;
        }

        var before = Snapshot(hero);
        _context.Run(type is { } made ? Texts.Line("edit.hero.type", ("hero", hero.Name), ("type", Scenario.HeroRoster.Get(made).Name))
            : Texts.Line("edit.hero.custom", ("hero", hero.Name)), () => Apply(type), () => Restore(before));
        return EditResult.Ok;

        void Apply(HeroTypeId? newType)
        {
            if (newType is not { } typed)
            {
                (hero.Definition, hero.Class, hero.PreferredCreature, hero.Specialty) = (null, HeroClass.Warrior, null, null);
            }
            else
            {
                hero.Apply(Scenario.HeroRoster.Get(typed));
            }

            StatsChanged(hero);
            _context.Publish(new HeroSpellsChanged(hero.Id));
        }

        // A roster type also sets the spell book and spells (a mage's specialty spell), so the snapshot keeps them too.
        void Restore((HeroTypeId? Definition, string Name, HeroClass Class, Common.CreatureId? Preferred, HeroSpecialty? Specialty, int Attack, int Defense,
            int SpellPower, int Knowledge, Dictionary<SkillId, SkillLevel> Skills, bool SpellBook, Dictionary<Common.SpellId, int> Spells) snapshot)
        {
            (hero.Definition, hero.Name, hero.Class, hero.PreferredCreature, hero.Specialty, hero.Attack, hero.Defense, hero.SpellPower, hero.Knowledge) =
                (snapshot.Definition, snapshot.Name, snapshot.Class, snapshot.Preferred, snapshot.Specialty, snapshot.Attack, snapshot.Defense,
                 snapshot.SpellPower, snapshot.Knowledge);
            hero.Skills.ReplaceWith(snapshot.Skills);
            hero.SetSpells(snapshot.SpellBook, snapshot.Spells);
            StatsChanged(hero);
            _context.Publish(new HeroSpellsChanged(hero.Id));
        }

        static (HeroTypeId?, string, HeroClass, Common.CreatureId?, HeroSpecialty?, int, int, int, int, Dictionary<SkillId, SkillLevel>, bool,
            Dictionary<Common.SpellId, int>) Snapshot(Hero h) =>
            (h.Definition, h.Name, h.Class, h.PreferredCreature, h.Specialty, h.Attack, h.Defense, h.SpellPower, h.Knowledge,
             h.Skills.Levels.ToDictionary(s => s.Key, s => s.Value), h.HasSpellBook, h.Spells.ToDictionary(s => s.Key, s => s.Value));
    }

    /// <summary>
    /// Makes a hero a placeholder or a hero of its own again (ADR-126): a placeholder becomes a random roster hero of its owner's faction when the
    /// game starts, keeping its place, army and artifacts; what the editor sets on its type, stats, skills and spells is replaced then.
    /// </summary>
    public EditResult SetPlaceholder(HeroId id, bool placeholder)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        var description = placeholder ? Texts.Line("edit.hero.placeholder", ("hero", hero.Name)) : Texts.Line("edit.hero.own", ("hero", hero.Name));
        Edit(hero, description, () => hero.IsPlaceholder, value => hero.IsPlaceholder = value, placeholder);
        return EditResult.Ok;
    }

    /// <summary>Puts a stack into (or, with null, clears) one of a hero's army slots.</summary>
    public EditResult SetArmySlot(HeroId id, int slot, CreatureStack? stack)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        if (!Army.IsValidSlot(slot))
        {
            return EditResult.InvalidValue;
        }

        if (stack is not null && !Scenario.Creatures.Contains(stack.Creature))
        {
            return EditResult.UnknownCreature;
        }

        _context.Edit(Texts.Line("edit.hero.army", ("hero", hero.Name)), () => hero.Army[slot], value =>
        {
            hero.Army.Set(slot, value);
            _context.Publish(ArmyChanged.Of(hero));
        }, stack);
        return EditResult.Ok;
    }

    /// <summary>A hero's spell book and the spells in it (ADR-120): known spell ids, none without a book.</summary>
    public EditResult SetSpells(HeroId id, bool spellBook, IReadOnlyList<Common.SpellId> spells)
    {
        if (_context.Hero(id) is not { } hero)
        {
            return EditResult.InvalidTarget;
        }

        if ((!spellBook && spells.Count > 0) || spells.Any(s => !Scenario.Spells.Contains(s)) || spells.Distinct().Count() != spells.Count)
        {
            return EditResult.InvalidValue;
        }

        _context.Edit(
            Texts.Line("edit.hero.spells", ("hero", hero.Name)),
            () => (Book: hero.HasSpellBook, Spells: hero.Spells.Keys.ToList()),
            set =>
            {
                hero.SetSpellBook(set.Book, set.Spells);
                _context.Publish(new HeroSpellsChanged(hero.Id));
            },
            (Book: spellBook, Spells: spells.ToList()),
            (a, b) => a.Book == b.Book && a.Spells.SequenceEqual(b.Spells));
        return EditResult.Ok;
    }

    /// <summary>An undoable edit of one of the hero's values that publishes <see cref="HeroStatsChanged"/>.</summary>
    private void Edit<T>(Hero hero, string description, Func<T> get, Action<T> set, T next, Func<T, T, bool>? equals = null) =>
        _context.Edit(description, get, value =>
        {
            set(value);
            StatsChanged(hero);
        }, next, equals);

    private void StatsChanged(Hero hero) => _context.Publish(new HeroStatsChanged(hero.Id, hero.Attack, hero.Defense, hero.Tactics));
}
