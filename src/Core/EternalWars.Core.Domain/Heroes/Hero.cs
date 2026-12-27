using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>Skill levels (ADR-048): skills stop at Advanced, Expert or Master (<see cref="SkillDefinition.MaxLevel"/>).</summary>
public enum SkillLevel
{
    None,
    Basic,
    Advanced,
    Expert,
    Master,
}

public sealed class Hero(
    HeroId id,
    string name,
    PlayerId owner,
    MapPosition position,
    Army? army = null,
    int attack = 0,
    int defense = 0,
    SkillLevel tactics = SkillLevel.None)
{
    public const int DefaultScoutingRadius = 5;

    /// <summary>Other players see the map figure and combat profile, without the spell list, inventory or private progression.</summary>
    public Hero ForViewer(PlayerId viewer) => viewer == Owner ? this : new Hero(Id, Name, Owner, Position, Army, Attack, Defense)
    {
        Definition = Definition,
        Portrait = Portrait,
        Class = Class,
        Level = Level,
        SpellPower = SpellPower,
        Knowledge = Knowledge,
        Morale = Morale,
        Luck = Luck,
        IsPlaceholder = IsPlaceholder,
    };

    internal Hero ForEstimate(bool siege)
    {
        var leader = new Hero(new HeroId(1), "Attacker", new PlayerId(0), new MapPosition(0, 0), new Army(Army.Slots), TotalAttack, TotalDefense);
        if (siege)
        {
            // Without its offensive machine a hero breaks no walls.
            leader.SetWarMachines(WarMachines);
        }

        return leader;
    }

    public HeroId Id { get; } = id;

    public string Name { get; internal set; } = name;

    public PlayerId Owner { get; internal set; } = owner;

    public MapPosition Position
    {
        get => _position;
        internal set
        {
            AdjacentVisit = null;
            _position = value;
            MoveCounter?.Add();
        }
    }

    private MapPosition _position = position;

    /// <summary>The paid adjacent service or sanctuary. Moving or visiting another site ends the visit.</summary>
    public MapObjectId? AdjacentVisit { get; internal set; }

    /// <summary>
    /// The moves counter of the game the hero was last added to (<see cref="Game.GameState.AddHero"/>), told whenever <see cref="Position"/>
    /// is set, so that game knows when its hero-by-tile index and route caches may be out of date without the hero knowing its game.
    /// </summary>
    [field: NonSerialized]
    internal HeroMoveCounter? MoveCounter { get; set; }

    /// <summary>Up to seven creature stacks. Speed (<see cref="Creatures.CreatureDefinition.MapSpeed"/>) drives movement.</summary>
    public Army Army { get; } = army ?? new Army();

    /// <summary>Primary stat added to every stack's Attack in battle; grows with levels (<see cref="StatGrowth"/>).</summary>
    public int Attack { get; internal set; } = attack;

    /// <summary>Primary stat added to every stack's Defense in battle.</summary>
    public int Defense { get; internal set; } = defense;

    /// <summary>Primary stat: strength of the hero's spells (magic, Phase 5).</summary>
    public int SpellPower { get; internal set; }

    /// <summary>Primary stat: the hero's mana (magic, Phase 5).</summary>
    public int Knowledge { get; internal set; }

    public int Stat(PrimaryStat stat) => stat switch
    {
        PrimaryStat.Attack => Attack,
        PrimaryStat.Defense => Defense,
        PrimaryStat.SpellPower => SpellPower,
        _ => Knowledge,
    };

    private int? _mana;

    /// <summary>
    /// Mana on hand (ADR-063); a hero that has not spent any has a full pool. Only a Mana Vortex takes it above <see cref="MaxMana"/>, to at most
    /// twice that, until it is spent (ADR-070).
    /// </summary>
    public int Mana
    {
        get => Math.Min(ManaRules.MostMana(MaxMana), _mana ?? MaxMana);
        internal set => _mana = Math.Max(0, value);
    }

    public int MaxMana => ManaRules.MaxMana(this);

    private readonly SortedDictionary<Common.SpellId, int> _spells = new();

    /// <summary>Whether the hero has a spell book (ADR-071): mages of the magic towns start with one, others buy it in a mage guild.</summary>
    public bool HasSpellBook { get; internal set; }

    /// <summary>Spells in the hero's book with their rank (1–3, ADR-072): learned at rank 1, raised by Mastery in guilds (ADR-122).</summary>
    public IReadOnlyDictionary<Common.SpellId, int> Spells => _spells;

    /// <summary>
    /// The highest war lodge level the hero has visited (0–3, ADR-071; placeholder): it may use the warcries up to that level
    /// (<see cref="Battles.PrimalFury.LevelOf"/>) that its Warcry skill allows.
    /// </summary>
    public int WarcriesLearned { get; internal set; }

    /// <summary>Puts a spell in the book at rank 1; false when the hero already knows it.</summary>
    internal bool Learn(Common.SpellId spell) => _spells.TryAdd(spell, 1);

    /// <summary>Raises a known spell to <paramref name="rank"/>; false when the hero does not know it or knows it at that rank or higher.</summary>
    internal bool RaiseSpell(Common.SpellId spell, int rank)
    {
        if (!_spells.TryGetValue(spell, out var now) || now >= rank)
        {
            return false;
        }

        _spells[spell] = rank;
        return true;
    }

    internal bool AddWarMachine(Battles.WarMachineSlot slot) => _warMachines.Add(slot);

    internal bool RemoveWarMachine(Battles.WarMachineSlot slot) => _warMachines.Remove(slot);

    internal void SetWarMachines(IEnumerable<Battles.WarMachineSlot> slots)
    {
        _warMachines.Clear();
        _warMachines.UnionWith(slots);
    }

    internal void Raise(PrimaryStat stat)
    {
        switch (stat)
        {
            case PrimaryStat.Attack: Attack++; break;
            case PrimaryStat.Defense: Defense++; break;
            case PrimaryStat.SpellPower: SpellPower++; break;
            default: Knowledge++; break;
        }
    }

    /// <summary>Added to the morale of every stack in battle, −5…+5 (ADR-053). Map data until skills and artifacts add to it.</summary>
    public int Morale { get; internal set; }

    /// <summary>Added to the luck of every stack in battle, −5…+5 (ADR-053).</summary>
    public int Luck { get; internal set; }

    private readonly HashSet<Battles.WarMachineSlot> _warMachines = [.. Battles.WarMachines.StartingSet];

    /// <summary>War machines the hero owns (ADR-056); a new hero has its town's offensive machine.</summary>
    public IReadOnlySet<Battles.WarMachineSlot> WarMachines => _warMachines;

    /// <summary>Skill levels by skill id (ADR-048); artifacts may add to them (<see cref="SkillLevelOf"/>).</summary>
    public HeroSkills Skills { get; } = HeroSkillsWith(tactics);

    /// <summary>What the hero wears and carries (ADR-061).</summary>
    public HeroArtifacts Artifacts { get; } = new();

    /// <summary>
    /// What the worn artifacts add (and complete sets), with the hero's own town: worked out from <see cref="Artifacts"/>, the hero's identity
    /// (<see cref="Definition"/>, <see cref="PreferredCreature"/>) and its <see cref="JoinedGame"/>'s artifact catalog and roster the first time it is read
    /// after any of them changed, else kept. The check is one compare of <see cref="HeroArtifacts.Version"/>; a change of identity or game forgets
    /// the kept one. A hero of no game reads the shipped catalog and has no own town.
    /// </summary>
    public ArtifactBonuses Bonus
    {
        get
        {
            var kept = _bonus;
            return kept is not null && kept.Version == Artifacts.Version ? kept.Bonus : WorkOutBonus();
        }
    }

    // One object, so a reader never pairs a version with another version's bonus. A hero no game took in and that holds nothing reads None.
    // Not part of the hero's state: a LAN view works it out itself (null after the state codec made or filled the hero).
    [NonSerialized]
    private KeptBonus? _bonus = new(0, ArtifactBonuses.None);

    private Game.GameState? _game;

    /// <summary>
    /// The game the hero was last taken in (<see cref="Game.GameState.AddHero"/>), whose artifact catalog and roster (the hero's own town)
    /// <see cref="Bonus"/> reads; nothing else. A LAN view's copy of a hero reads its own game (the state codec fills a game field so).
    /// </summary>
    internal Game.GameState? JoinedGame
    {
        get => _game;
        set
        {
            _game = value;
            ForgetBonus();
        }
    }

    private ArtifactBonuses WorkOutBonus()
    {
        var version = Artifacts.Version;
        var bonus = _game is { } game
            ? ArtifactBonuses.Compute(game.Artifacts, Artifacts) with { HomeTown = ProgressionService.TownOf(game, this) }
            : ArtifactBonuses.Compute(ArtifactCatalog.Default, Artifacts);
        _bonus = new KeptBonus(version, bonus);
        return bonus;
    }

    private void ForgetBonus() => _bonus = KeptBonus.Forgotten;

    private sealed record KeptBonus(int Version, ArtifactBonuses Bonus)
    {
        /// <summary>Matches no version (they start at 0 and only go up).</summary>
        public static KeptBonus Forgotten { get; } = new(-1, ArtifactBonuses.None);
    }

    public int TotalAttack => Attack + Bonus.Attack;

    public int TotalDefense => Defense + Bonus.Defense;

    public int TotalSpellPower => SpellPower + Bonus.SpellPower;

    public int TotalKnowledge => Knowledge + Bonus.Knowledge;

    /// <summary>Morale: the hero's own, artifacts, Leadership (ADR-067) and temporary statuses (ADR-068).</summary>
    public int TotalMorale => MoraleWith(Bonus);

    public int TotalLuck => LuckWith(Bonus);

    /// <summary><see cref="TotalMorale"/> as it would be with <paramref name="bonus"/> worn (<see cref="Artifacts.ArtifactWearPreview"/>).</summary>
    internal int MoraleWith(ArtifactBonuses bonus) =>
        Morale + bonus.Morale + SkillEffects.LeadershipMorale(SkillLevelWith(BuiltInSkills.Leadership, bonus)) + StatusTotal(HeroStatusKind.Morale);

    /// <summary><see cref="TotalLuck"/> as it would be with <paramref name="bonus"/> worn.</summary>
    internal int LuckWith(ArtifactBonuses bonus) => Luck + bonus.Luck + StatusTotal(HeroStatusKind.Luck);

    private readonly List<HeroStatus> _statuses = [];

    /// <summary>Temporary effects from map objects, in the order they were gained (ADR-068).</summary>
    public IReadOnlyList<HeroStatus> Statuses => _statuses;

    public bool IsFlying => _statuses.Exists(s => s.Kind == HeroStatusKind.Flight);

    /// <summary>The sum of the statuses of one kind.</summary>
    public int StatusTotal(HeroStatusKind kind) => _statuses.Where(s => s.Kind == kind).Sum(s => s.Value);

    /// <summary>Adds a status; one of the same source and kind is replaced (the new one keeps its place at the end).</summary>
    internal void AddStatus(HeroStatus status)
    {
        _statuses.RemoveAll(s => s.Source == status.Source && s.Kind == status.Kind);
        _statuses.Add(status);
    }

    /// <summary>Removes and returns the statuses of one source and kind (a spell's status used up early, Grave Whisper).</summary>
    internal IReadOnlyList<HeroStatus> RemoveStatuses(string source, HeroStatusKind kind)
    {
        var ended = _statuses.Where(s => s.Source == source && s.Kind == kind).ToList();
        _statuses.RemoveAll(s => s.Source == source && s.Kind == kind);
        return ended;
    }

    /// <summary>Removes and returns the statuses that end with <paramref name="expiry"/>.</summary>
    internal IReadOnlyList<HeroStatus> RemoveStatuses(StatusExpiry expiry)
    {
        var ended = _statuses.Where(s => s.Expires == expiry).ToList();
        _statuses.RemoveAll(s => s.Expires == expiry);
        return ended;
    }

    /// <summary>
    /// The skill level the rules use: learned levels plus what artifacts add to it (and to every started skill), up to the
    /// skill's maximum. A skill an artifact adds to counts even if the hero has not learned it.
    /// </summary>
    public SkillLevel SkillLevelOf(SkillId skill) => SkillLevelWith(skill, Bonus);

    /// <summary><see cref="SkillLevelOf"/> as it would be with <paramref name="worn"/> worn.</summary>
    internal SkillLevel SkillLevelWith(SkillId skill, ArtifactBonuses worn)
    {
        var learned = Skills.Level(skill);
        var bonus = worn.SkillBonus(skill) + (learned > SkillLevel.None ? worn.AllSkills : 0)
            + (worn.BestMagicSkill != 0 && BestMagicSkillWith(worn) == BuiltInSkills.Resolve(skill) ? worn.BestMagicSkill : 0);
        return bonus == 0 ? learned : (SkillLevel)Math.Min((int)BuiltInSkills.Get(skill).MaxLevel, (int)learned + bonus);
    }

    /// <summary>
    /// The hero's best magic skill (the Crown of the Waning Eye, ADR-147): the "magic" skill (spell levels) of the school whose three skills have
    /// the most learned levels; on a tie, the first school in the ring order (<see cref="Towns.TavernRules.Ring"/>) from the hero's own town,
    /// or from the ring's first town for a hero of a town without a school. Null while the hero has no school started.
    /// </summary>
    public SkillId? BestMagicSkill() => BestMagicSkillWith(Bonus);

    private SkillId? BestMagicSkillWith(ArtifactBonuses worn)
    {
        var ring = Towns.TavernRules.Ring;
        var start = worn.HomeTown is { } home ? Math.Max(0, ring.ToList().IndexOf(home)) : 0;
        TownTypeId? best = null;
        var most = 0;
        for (var i = 0; i < ring.Count; i++)
        {
            var school = ring[(start + i) % ring.Count];
            var points = BuiltInSkills.SkillsOf(BuiltInSkills.SchoolGroup(school)).Sum(s => (int)Skills.Level(s.Id));
            if (points > most)
            {
                (best, most) = (school, points);
            }
        }

        return best is { } top ? Magic.MagicRules.MagicSkill(top) : (SkillId?)null;
    }

    /// <summary>Tactics skill (<see cref="BuiltInSkills.Tactics"/>): lets the hero pick the battlefield width (ADR-033).</summary>
    public SkillLevel Tactics
    {
        get => Skills.Level(BuiltInSkills.Tactics);
        internal set => Skills.Set(BuiltInSkills.Tactics, value);
    }

    /// <summary>Roster entry (<see cref="HeroDefinition"/>) the hero was made from; null for a custom map hero.</summary>
    public HeroTypeId? Definition
    {
        get => _definition;
        internal set
        {
            _definition = value;
            ForgetBonus(); // the own town (ArtifactBonuses.HomeTown)
        }
    }

    private HeroTypeId? _definition;

    /// <summary>
    /// A hero placeholder (ADR-126): it becomes a random roster hero of its owner's faction when the game starts (<see cref="Game.PlaceholderRules"/>),
    /// keeping its place, army, artifacts and level; until then it stands for that hero.
    /// </summary>
    public bool IsPlaceholder { get; internal set; }

    /// <summary>The hero's story as the map's author wrote it (ADR-257), shown on the hero screen; null = none.</summary>
    public string? Biography { get; internal set; }

    /// <summary>The longest a hero's name may be, in characters.</summary>
    public const int NameLength = 40;

    /// <summary>The longest a biography may be, in characters.</summary>
    public const int BiographyLength = 2000;

    /// <summary>The roster hero whose portrait the hero shows (ADR-257); null = its own roster entry's (<see cref="Definition"/>).</summary>
    public HeroTypeId? Portrait { get; internal set; }

    /// <summary>The roster hero whose portrait is shown: <see cref="Portrait"/>, else <see cref="Definition"/>; null = none.</summary>
    public HeroTypeId? PortraitHero => Portrait ?? Definition;

    public HeroClass Class { get; internal set; }

    /// <summary>Base id of the creature line (base and upgrade) that gets the preferred-creature bonus in battle.</summary>
    public Common.CreatureId? PreferredCreature
    {
        get => _preferredCreature;
        internal set
        {
            _preferredCreature = value;
            ForgetBonus(); // the own town of a hero of no roster entry
        }
    }

    private Common.CreatureId? _preferredCreature;

    public HeroSpecialty? Specialty { get; internal set; }

    /// <summary>Levels gained and chosen so far; <see cref="ExperienceTable.LevelFor"/> may be higher until the choices are made.</summary>
    public int Level { get; internal set; } = 1;

    /// <summary>How the army stands when a battle starts (ADR-462); the owner sets it on the hero screen.</summary>
    public ArmyFormation Formation { get; internal set; }

    /// <summary>The level the hero last learned at a witch hut (ADR-079, MAP-34): one witch hut upgrade per level.</summary>
    public int? WitchHutLevel { get; internal set; }

    /// <summary>Today's allowance, recomputed at the start of the owner's turn (<see cref="MovementAllowance"/>).</summary>
    public int MaxMovementPoints { get; internal set; } = MovementAllowance.NoArmyBase;

    public int MovementPoints { get; internal set; } = MovementAllowance.NoArmyBase;

    /// <summary>Percentage movement bonus from skills (e.g. Logistics +10/20/30).</summary>
    public int MovementBonusPercent { get; internal set; }

    /// <summary>Flat movement bonus from artifacts.</summary>
    public int MovementBonusFlat { get; internal set; }

    private int _baseScoutingRadius = DefaultScoutingRadius;

    /// <summary>
    /// Tiles revealed around the hero, in tiles (rounded circle): 5, plus Scouting's 2 / 4 / 6 (ADR-069), plus artifacts' sight (ADR-111). Setting
    /// it sets the base.
    /// </summary>
    public int ScoutingRadius
    {
        get => ScoutingRadiusWith(Bonus);
        internal set => _baseScoutingRadius = value;
    }

    /// <summary><see cref="ScoutingRadius"/> as it would be with <paramref name="bonus"/> worn.</summary>
    internal int ScoutingRadiusWith(ArtifactBonuses bonus) =>
        _baseScoutingRadius + SkillEffects.WithSpecialty(this, BuiltInSkills.Scouting, SkillEffects.ScoutingRadius(SkillLevelWith(BuiltInSkills.Scouting, bonus))) + bonus.Sight;

    /// <summary>Accumulated experience; each <see cref="ExperienceTable"/> level brings a skill choice.</summary>
    public int Experience { get; internal set; }

    /// <summary>Level-ups earned but not chosen yet.</summary>
    public int PendingLevelUps => Math.Max(0, ExperienceTable.LevelFor(Experience) - Level);

    /// <summary>
    /// Builds a hero for a new game or the editor: the roster entry's identity, stats and starting skills, then whatever the map sets itself
    /// (<paramref name="setup"/>) on top. Artifacts and spells are checked against <paramref name="catalog"/> and its spells.
    /// </summary>
    public static Hero Create(
        HeroId id, PlayerId owner, MapPosition position, Army? army, HeroDefinition? definition, HeroSetup? setup = null, ArtifactCatalog? catalog = null)
    {
        setup ??= HeroSetup.None;
        if ((setup.Name ?? definition?.Name)?.Length > NameLength)
        {
            throw new ArgumentOutOfRangeException(nameof(setup), $"A hero's name has at most {NameLength} characters.");
        }

        if (setup.Biography?.Length > BiographyLength)
        {
            throw new ArgumentOutOfRangeException(nameof(setup), $"A biography has at most {BiographyLength} characters.");
        }

        if (setup.SpellPower < 0 || setup.Knowledge < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(setup), "Spell Power and Knowledge cannot be negative.");
        }

        if (Math.Abs(setup.Morale) > Battles.MoraleAndLuck.Limit || Math.Abs(setup.Luck) > Battles.MoraleAndLuck.Limit)
        {
            throw new ArgumentOutOfRangeException(nameof(setup), $"Morale and luck go from −{Battles.MoraleAndLuck.Limit} to +{Battles.MoraleAndLuck.Limit}.");
        }

        catalog ??= ArtifactCatalog.Default;
        var hero = new Hero(id, setup.Name ?? definition?.Name ?? $"Hero {id.Value}", owner, position, army);
        if (definition is not null)
        {
            hero.Apply(definition);
        }

        hero.Name = setup.Name ?? hero.Name;
        hero.Attack = setup.Attack ?? hero.Attack;
        hero.Defense = setup.Defense ?? hero.Defense;
        hero.SpellPower = setup.SpellPower ?? hero.SpellPower;
        hero.Knowledge = setup.Knowledge ?? hero.Knowledge;
        if (setup.WarMachines is { } machines)
        {
            hero.SetWarMachines(machines);
        }

        if (setup.Artifacts is not null || setup.Backpack is not null)
        {
            hero.Artifacts.ReplaceWith(setup.Artifacts ?? [], setup.Backpack ?? [], catalog);
        }

        hero.Morale = setup.Morale;
        hero.Luck = setup.Luck;
        if (setup.Skills is { } skills)
        {
            hero.Skills.ReplaceWith(skills);
        }

        // The map's spell book and spells (v29, ADR-120) replace the roster's; null keeps them.
        hero.HasSpellBook = setup.SpellBook ?? hero.HasSpellBook;
        if (setup.Spells is { } spells)
        {
            hero._spells.Clear();
            foreach (var spell in spells)
            {
                _ = catalog.Spells.Get(spell);
                hero.Learn(spell);
            }
        }

        hero.IsPlaceholder = setup.Placeholder;
        hero.Biography = string.IsNullOrWhiteSpace(setup.Biography) ? null : setup.Biography;
        hero.Portrait = setup.Portrait;
        return hero;
    }

    /// <summary>
    /// A copy of the hero as it stands, under <paramref name="id"/>: every field of it, in <paramref name="game"/> (whose artifact catalog and roster
    /// its <see cref="Bonus"/> reads) without being one of its heroes. For a look that changes nothing, the tavern's card (ADR-500). A field added to
    /// the hero is added here too (the tavern's test compares every property).
    /// </summary>
    internal Hero Copy(HeroId id, Game.GameState game)
    {
        var copy = new Hero(id, Name, Owner, Position, new Army(Army.Slots), Attack, Defense)
        {
            SpellPower = SpellPower,
            Knowledge = Knowledge,
            HasSpellBook = HasSpellBook,
            WarcriesLearned = WarcriesLearned,
            Morale = Morale,
            Luck = Luck,
            Definition = Definition,
            IsPlaceholder = IsPlaceholder,
            Biography = Biography,
            Portrait = Portrait,
            Class = Class,
            PreferredCreature = PreferredCreature,
            Specialty = Specialty,
            Level = Level,
            Formation = Formation,
            WitchHutLevel = WitchHutLevel,
            MaxMovementPoints = MaxMovementPoints,
            MovementPoints = MovementPoints,
            MovementBonusPercent = MovementBonusPercent,
            MovementBonusFlat = MovementBonusFlat,
            Experience = Experience,
            JoinedGame = game,
        };
        copy._mana = _mana;
        copy._baseScoutingRadius = _baseScoutingRadius;
        foreach (var (spell, rank) in _spells)
        {
            copy._spells[spell] = rank;
        }

        copy.SetWarMachines(_warMachines);
        copy.Skills.ReplaceWith(Skills.Levels);
        copy.Artifacts.ReplaceWith([.. Artifacts.AllWorn.Select(w => w.Id)], Artifacts.Backpack, game.Artifacts);
        copy._statuses.AddRange(_statuses);
        return copy;
    }

    /// <summary>The editor's spell book and spells for a map hero (ADR-120): replaces what it knows; without a book it knows nothing.</summary>
    internal void SetSpellBook(bool book, IEnumerable<Common.SpellId> spells)
    {
        HasSpellBook = book;
        _spells.Clear();
        foreach (var spell in book ? spells : [])
        {
            Learn(spell);
        }
    }

    /// <summary>A carried hero's spell book and spells with their ranks (ADR-241): replaces what it knows; without a book it knows nothing.</summary>
    internal void SetSpells(bool book, IReadOnlyDictionary<Common.SpellId, int> spells)
    {
        HasSpellBook = book;
        _spells.Clear();
        foreach (var (spell, rank) in book ? spells : new Dictionary<Common.SpellId, int>())
        {
            _spells[spell] = Math.Max(1, rank);
        }
    }

    /// <summary>
    /// Takes over a roster entry: identity, class, preferred creature, specialty, and its starting stats and skills. A mage of a magic town starts
    /// with a spell book (ADR-071; Primal Fury mages have no spells, ADR-072) holding one spell: its specialty spell, else the roster's (ADR-511).
    /// </summary>
    internal void Apply(HeroDefinition definition)
    {
        Definition = definition.Id;
        Name = definition.Name;
        Class = definition.Class;
        PreferredCreature = definition.PreferredCreature;
        Specialty = definition.Specialty;
        Attack = definition.Attack;
        Defense = definition.Defense;
        SpellPower = definition.SpellPower;
        Knowledge = definition.Knowledge;
        Skills.ReplaceWith(definition.StartingSkills);
        HasSpellBook = definition.Class == HeroClass.Mage && !BuiltInSkills.IsPrimalFuryTown(definition.Town);
        _spells.Clear();
        if (HasSpellBook && definition.FirstSpell is { } spell)
        {
            Learn(spell);
        }
    }

    private static HeroSkills HeroSkillsWith(SkillLevel tactics)
    {
        var skills = new HeroSkills();
        skills.Set(BuiltInSkills.Tactics, tactics);
        return skills;
    }
}
