using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Commands;

/// <summary>
/// A player intent: the only way front-ends, AI, tests and replays change a running game (ADR-036).
/// Commands are plain serializable data; <see cref="Game.GameSession.Execute"/> validates and applies them, and
/// every accepted command is appended to the session's command log, so seed + map + log replay the game.
/// </summary>
/// <param name="Player">Who issues the command; checked against whose turn (or battle side) it is.</param>
public abstract record GameCommand(PlayerId Player);

// Play-test cheats (EDIT-5, ADR-267): refused unless the game is a play-test started with cheats (Game.PlayTestRules.Cheats) -----------

/// <summary>Gives the player <paramref name="Amount"/> (no amount negative).</summary>
public sealed record CheatResourcesCommand(PlayerId Player, Economy.ResourceSet Amount) : GameCommand(Player);

/// <summary>Gives the hero the experience of <paramref name="Levels"/> more levels (1 to 10); the level-ups are offered as usual.</summary>
public sealed record CheatLevelsCommand(PlayerId Player, HeroId Hero, int Levels) : GameCommand(Player), IHeroCommand;

/// <summary>Adds <paramref name="Count"/> (1 to 9999) creatures of a kind to the hero's army, merged with a stack of them or in a free slot.</summary>
public sealed record CheatCreaturesCommand(PlayerId Player, HeroId Hero, CreatureId Creature, int Count) : GameCommand(Player), IHeroCommand;

// Adventure map ----------------------------------------------------------------------------------------

/// <summary>
/// One step in a direction: a key's, or the next one of a route the screen walks step by step (ADR-761). <paramref name="Passing"/>: the route
/// goes on past the tile, so a deposit there is not offered (ADR-599).
/// </summary>
public sealed record StepHeroCommand(PlayerId Player, HeroId Hero, Direction Direction, bool Passing = false) : GameCommand(Player), IHeroCommand;

/// <summary>Plan a route to <paramref name="Target"/> and follow it as far as movement points allow.
/// StopAfter requests a stop at that step or the next legal landing (ADR-770).</summary>
public sealed record MoveHeroCommand(PlayerId Player, HeroId Hero, MapPosition Target, int? StopAfter = null) : GameCommand(Player), IHeroCommand;

public sealed record EndTurnCommand(PlayerId Player) : GameCommand(Player);

/// <summary>
/// The computer plays <paramref name="Player"/> from now on, a battle it fights included (a LAN player who left the game, ADR-195). Given by the
/// host at any time; refused for a computer player, one that is out, and the last player a person plays.
/// </summary>
public sealed record HandToComputerCommand(PlayerId Player) : GameCommand(Player);

/// <summary>
/// A person plays <paramref name="Player"/> from now on, a battle it starts included: the replay viewer taking over a battle only the computer
/// fought, in a separate game (ADR-233). Given on the player's own turn; refused for a player a person plays already and for one that is out.
/// </summary>
public sealed record HandToPersonCommand(PlayerId Player) : GameCommand(Player);

/// <summary>
/// Today, a simultaneous day (MP-2, ADR-197), is played turn by turn from its start, and so is every day after it; given by the LAN host at the
/// start of the day after a conflict (<paramref name="Reason"/>, which every player is told) took the day back.
/// </summary>
public sealed record PlayTurnByTurnCommand(PlayerId Player, string Reason) : GameCommand(Player);

// Decisions --------------------------------------------------------------------------------------------

public sealed record ResolveTreasureChestCommand(PlayerId Player, TreasureChestReward Reward) : GameCommand(Player);

/// <summary>Answers a <c>CartographerDecision</c>: buy the map of the level or leave (ADR-079).</summary>
public sealed record AnswerCartographerCommand(PlayerId Player, bool Buy) : GameCommand(Player);

/// <summary>Answers a <c>DepositDecision</c>: pay and turn the deposit into a mine, or leave (ADR-070).</summary>
public sealed record AnswerDepositCommand(PlayerId Player, bool Buy) : GameCommand(Player);

/// <summary>The hero on a map tavern's entrance hires a hero of its pool for 2500 gold (ADR-070, ADR-071).</summary>
public sealed record HireAtMapTavernCommand(PlayerId Player, MapObjectId Tavern, HeroTypeId Hero) : GameCommand(Player);

/// <summary>
/// The owner's hero on a garrison's entrance moves the whole stack in <paramref name="Slot"/> into the garrison (<paramref name="ToGarrison"/>) or
/// out of it into its army, joining a stack of the same creature or a free slot (ADR-070).
/// </summary>
public sealed record MoveGarrisonStackCommand(PlayerId Player, MapObjectId Garrison, int Slot, bool ToGarrison) : GameCommand(Player);

/// <summary>Answers a <c>SphinxDecision</c> with the option at <paramref name="Option"/> (0-based; ADR-079).</summary>
public sealed record AnswerSphinxCommand(PlayerId Player, int Option) : GameCommand(Player);

/// <summary>Answers a <c>PandorasBoxDecision</c>: open the box (fighting its guard first, if any) or leave it (ADR-100).</summary>
public sealed record AnswerPandorasBoxCommand(PlayerId Player, bool Open) : GameCommand(Player);

/// <summary>Answers a <c>MapEventDecision</c> (ADR-115): the answer at <paramref name="Option"/> (0-based), or 0 to close a message.</summary>
public sealed record AnswerMapEventCommand(PlayerId Player, int Option) : GameCommand(Player);

/// <summary>Answers a <c>MapEventArmyDecision</c>: the stacks to keep (indices into its list, one to seven); the rest stay behind (EVT-4 e).</summary>
public sealed record ChooseEventArmyCommand(PlayerId Player, IReadOnlyList<int> Keep) : GameCommand(Player)
{
    public bool Equals(ChooseEventArmyCommand? other) => other is not null && Player == other.Player && Keep.SequenceEqual(other.Keep);

    public override int GetHashCode() => HashCode.Combine(Player, Keep.Count);

    public override string ToString() => $"ChooseEventArmyCommand {{ Player = {Player}, Keep = {string.Join(",", Keep)} }}";
}

/// <summary>Answers a <c>WitchHutDecision</c>: one of its skills, or null to leave without learning (ADR-079).</summary>
public sealed record ChooseWitchHutSkillCommand(PlayerId Player, SkillId? Skill) : GameCommand(Player);

/// <summary>The hero on a University's or War Academy's entrance takes one of its lessons (ADR-139).</summary>
public sealed record TakeLessonCommand(PlayerId Player, MapObjectId School, SkillId Skill) : GameCommand(Player);

/// <summary>The hero digs where it stands with its whole day's movement, for the Grail (ADR-140).</summary>
public sealed record DigCommand(PlayerId Player, HeroId Hero) : GameCommand(Player), IHeroCommand;

/// <summary>The hero on an artifact merchant's entrance buys the artifact in slot <paramref name="Slot"/> (ADR-079).</summary>
public sealed record BuyArtifactCommand(PlayerId Player, MapObjectId Merchant, int Slot) : GameCommand(Player);

/// <summary>The hero on a refugee camp's entrance buys <paramref name="Count"/> of its creatures at the normal price (ADR-079).</summary>
public sealed record RecruitAtRefugeeCampCommand(PlayerId Player, MapObjectId Camp, int Count) : GameCommand(Player);

/// <summary>The hero on a sacrificial altar's entrance sacrifices <paramref name="Count"/> creatures of an army slot (ADR-079).</summary>
public sealed record SacrificeCreaturesCommand(PlayerId Player, MapObjectId Altar, int Slot, int Count) : GameCommand(Player);

/// <summary>The hero on a sacrificial altar's entrance sacrifices an artifact it wears or carries (ADR-079).</summary>
public sealed record SacrificeArtifactCommand(PlayerId Player, MapObjectId Altar, Common.ArtifactId Artifact) : GameCommand(Player);

/// <summary>Answers a <c>TrainingDecision</c>: one of its options, or null to leave without training when the site allows it (ADR-068).</summary>
public sealed record ChooseTrainingCommand(PlayerId Player, Objects.TrainingOption? Option) : GameCommand(Player);

/// <summary>Answers a <c>TownGateDecision</c>: the town to go to, or null to stay (ADR-068).</summary>
public sealed record ChooseTownGateCommand(PlayerId Player, MapObjectId? Town) : GameCommand(Player);

/// <summary>The player's hero on a hill fort's entrance upgrades the stack in <paramref name="Slot"/> (ADR-068).</summary>
public sealed record UpgradeAtHillFortCommand(PlayerId Player, MapObjectId Fort, int Slot) : GameCommand(Player);

/// <summary>The player's hero on a War Machine Factory's entrance buys the machine of <paramref name="Slot"/> (ADR-068).</summary>
public sealed record BuyWarMachineAtFactoryCommand(PlayerId Player, MapObjectId Factory, Battles.WarMachineSlot Slot) : GameCommand(Player);

/// <summary>Closes the exchange screen.</summary>
public sealed record CompleteExchangeCommand(PlayerId Player) : GameCommand(Player);

/// <summary>Puts both heroes of the open exchange back as they stood when it opened (HXS-5, ADR-407); refused when nothing has changed.</summary>
public sealed record RevertExchangeCommand(PlayerId Player) : GameCommand(Player);

/// <summary>Opens the exchange of an own town's visiting hero and its garrison hero (HXS-6, ADR-407), the garrison being the garrison hero's army.</summary>
public sealed record OpenTownExchangeCommand(PlayerId Player, MapObjectId Town) : GameCommand(Player);

/// <summary>Answers a <c>LevelUpDecision</c>: raise one of the offered skills.</summary>
public sealed record ChooseSkillCommand(PlayerId Player, SkillId Skill) : GameCommand(Player);

/// <summary>
/// Moves creatures between army slots of one hero, or between two heroes whose exchange is open.
/// <paramref name="Count"/> null = the whole stack (a whole stack onto a different creature swaps them). The acting hero is
/// <paramref name="FromHero"/>; the session also refuses an unknown <paramref name="ToHero"/>.
/// </summary>
public sealed record MoveStackCommand(PlayerId Player, HeroId FromHero, int FromSlot, HeroId ToHero, int ToSlot, int? Count = null)
    : GameCommand(Player), IHeroCommand
{
    HeroId IHeroCommand.Hero => FromHero;
}

/// <summary>
/// One of the army row's quick arrangements (ADR-407) on the stack in <paramref name="Slot"/> of <paramref name="Army"/>: split off one, spread,
/// singles and gather within the army; send the stack (<paramref name="Count"/> null = all of it) or every stack of its creature, give the whole army
/// or swap the armies with <paramref name="Other"/>, which is ignored by the arrangements within one army (as <paramref name="Slot"/> is by giving and
/// swapping). The two armies are two heroes whose exchange is open, or a town's garrison and visiting hero. The rules plan the whole result first
/// (<see cref="Armies.ArmyArrangements"/>), so a refusal changes nothing; the outcome lists the stacks that stayed for want of room.
/// </summary>
public sealed record ArrangeArmyCommand(
    PlayerId Player, Armies.ArmyRef Army, int Slot, Armies.ArmyArrangement Arrangement, Armies.ArmyRef? Other = null, int? Count = null) : GameCommand(Player);

/// <summary>Answer to a <see cref="GuardEncounterDecision"/>: accept the join/flee offer, or decline and fight.</summary>
public sealed record RespondToGuardCommand(PlayerId Player, bool Accept) : GameCommand(Player);

// Towns (the owner's turn, ADR-046) --------------------------------------------------------------------

/// <summary>Builds the next level of a town building (<c>Towns.BuiltInBuildings</c>); one build per town per day.</summary>
public sealed record BuildCommand(PlayerId Player, MapObjectId Town, Common.BuildingId Building) : GameCommand(Player);

/// <summary>Builds the dwelling of a creature line (its base creature id), or upgrades it once built (ADR-030).</summary>
public sealed record BuildDwellingCommand(PlayerId Player, MapObjectId Town, CreatureId Line) : GameCommand(Player);

/// <summary>
/// Buys <paramref name="Count"/> creatures from a dwelling (the base creature, or the upgraded one from an upgraded
/// dwelling) into the garrison, or into the visiting hero <paramref name="Hero"/>.
/// </summary>
public sealed record RecruitCommand(PlayerId Player, MapObjectId Town, CreatureId Creature, int Count, HeroId? Hero = null) : GameCommand(Player);

/// <summary>A hero standing on a map dwelling's entrance buys <paramref name="Count"/> of its creatures into its army (ADR-054).</summary>
public sealed record RecruitAtDwellingCommand(PlayerId Player, MapObjectId Dwelling, int Count) : GameCommand(Player);

/// <summary>Hires <paramref name="Count"/> creatures from an owned map dwelling for a town with a caravan; they travel there (ADR-054).</summary>
public sealed record OrderCaravanCommand(PlayerId Player, MapObjectId Town, MapObjectId Dwelling, int Count) : GameCommand(Player);

/// <summary>Sends a town's caravan for what waits at an own resource provider (ADR-079, TOWN-9); the resources travel to the town.</summary>
public sealed record FetchResourcesCommand(PlayerId Player, MapObjectId Town, MapObjectId Provider) : GameCommand(Player);

/// <summary>Sends troops of a town with a caravan to another own town (<paramref name="Count"/> null = the whole stack, ADR-054).</summary>
public sealed record SendTroopsCommand(PlayerId Player, MapObjectId FromTown, int Slot, MapObjectId ToTown, int? Count = null) : GameCommand(Player);

/// <summary>Upgrades a whole stack of the garrison or the visiting hero for the price difference.</summary>
public sealed record UpgradeStackCommand(PlayerId Player, MapObjectId Town, Towns.TownArmy Army, int Slot) : GameCommand(Player);

/// <summary>One stack for the Undead Transformer (ADR-137): its army and slot, and for a creature without a class the line it becomes (A or B).</summary>
public sealed record TransformOrder(Towns.TownArmy Army, int Slot, Creatures.CreatureCategory Line = Creatures.CreatureCategory.None);

/// <summary>Turns stacks of the garrison and the visiting hero into undead at the town's Undead Transformer (ADR-137), several at a time.</summary>
public sealed record TransformCreaturesCommand(PlayerId Player, MapObjectId Town, IReadOnlyList<TransformOrder> Orders) : GameCommand(Player)
{
    public bool Equals(TransformCreaturesCommand? other) => other is not null && Player == other.Player && Town == other.Town && Orders.SequenceEqual(other.Orders);

    public override int GetHashCode() => HashCode.Combine(Player, Town, Orders.Count);

    public override string ToString() => $"TransformCreaturesCommand {{ Player = {Player}, Town = {Town}, Orders = {string.Join(", ", Orders)} }}";
}

/// <summary>
/// Moves creatures within or between the garrison and the visiting hero, with the rules of <see cref="MoveStackCommand"/>
/// (<paramref name="Count"/> null = the whole stack; the hero keeps one stack).
/// </summary>
public sealed record MoveTownStackCommand(PlayerId Player, MapObjectId Town, Towns.TownArmy From, int FromSlot, Towns.TownArmy To, int ToSlot, int? Count = null)
    : GameCommand(Player);

// Battle -----------------------------------------------------------------------------------------------

/// <summary>The town's visiting hero buys a war machine at its blacksmith (ADR-056).</summary>
public sealed record BuyWarMachineCommand(PlayerId Player, MapObjectId Town, Battles.WarMachineSlot Slot) : GameCommand(Player);

/// <summary>The town's visiting hero buys a spell book in its mage guild for 500 gold and learns the guild's spells it may (ADR-071, ADR-110).</summary>
public sealed record BuySpellBookCommand(PlayerId Player, MapObjectId Town) : GameCommand(Player);

/// <summary>
/// The town's visiting hero moves into its garrison (ADR-112): its army joins the garrison's stacks, it leaves the map and commands the garrison
/// when the town is attacked. Refused when the town already has a garrison hero or the army does not fit.
/// </summary>
public sealed record EnterGarrisonCommand(PlayerId Player, MapObjectId Town) : GameCommand(Player);

/// <summary>
/// The town's garrison hero comes out onto the entrance with the whole garrison as its army (ADR-112). Refused while the entrance is taken, the
/// garrison is empty or the player is at its hero limit (TOWN-8).
/// </summary>
public sealed record LeaveGarrisonCommand(PlayerId Player, MapObjectId Town) : GameCommand(Player);

/// <summary>
/// The town's garrison hero and its visiting hero change places in one step (ADR-294): the garrison hero comes out leading the garrison, the visiting
/// hero goes in and its army becomes the garrison. Refused unless both are there and the garrison has troops to lead out.
/// </summary>
public sealed record SwapTownHeroesCommand(PlayerId Player, MapObjectId Town) : GameCommand(Player);

/// <summary>
/// Recruits several lines at once (Recruit all, ADR-296): every order as <see cref="RecruitCommand"/> would, all or nothing, paid in one sum. The
/// screen sends <c>Towns.TownPlans.Recruit</c>'s orders.
/// </summary>
public sealed record RecruitManyCommand(PlayerId Player, MapObjectId Town, IReadOnlyList<Towns.RecruitOrder> Orders) : GameCommand(Player)
{
    public bool Equals(RecruitManyCommand? other) => other is not null && Player == other.Player && Town == other.Town && Orders.SequenceEqual(other.Orders);

    public override int GetHashCode() => HashCode.Combine(Player, Town, Orders.Count);

    public override string ToString() => $"RecruitManyCommand {{ Player = {Player}, Town = {Town}, Orders = {string.Join(", ", Orders)} }}";
}

/// <summary>Upgrades every stack of the garrison and the visiting hero that <c>Towns.TownPlans.Upgrade</c> lists (Upgrade all, ADR-296).</summary>
public sealed record UpgradeAllCommand(PlayerId Player, MapObjectId Town) : GameCommand(Player);

/// <summary>
/// Dismisses a stack for good (ADR-296): of an own hero on the map (<paramref name="Hero"/>), never its last one, or of an own town's garrison
/// (<paramref name="Town"/>). Exactly one of the two is given.
/// </summary>
public sealed record DismissStackCommand(PlayerId Player, int Slot, HeroId? Hero = null, MapObjectId? Town = null) : GameCommand(Player);

/// <summary>
/// Dismisses an own hero for good (HXS-10, ADR-407), on the map or in a garrison: it leaves with its army, war machines and artifacts, and a
/// roster hero may be offered in the taverns again as a new hire. The refusals are <c>Heroes.HeroDismissal.Check</c>'s.
/// </summary>
public sealed record DismissHeroCommand(PlayerId Player, HeroId Hero) : GameCommand(Player);

/// <summary>Renames an own town (ADR-296): the name is trimmed, one line of 1 to <c>Towns.TownRules.MaxNameLength</c> characters.</summary>
public sealed record RenameTownCommand(PlayerId Player, MapObjectId Town, string Name) : GameCommand(Player);

// Artifacts (the owner's turn; no movement points; ADR-061) -------------------------------------------

/// <summary>Puts an artifact from the hero's backpack on; one worn in that slot goes to the backpack when none is free.</summary>
public sealed record EquipArtifactCommand(PlayerId Player, HeroId Hero, Common.ArtifactId Artifact) : GameCommand(Player);

/// <summary>Takes a worn artifact off into the backpack (which must have room).</summary>
public sealed record UnequipArtifactCommand(PlayerId Player, HeroId Hero, Common.ArtifactId Artifact) : GameCommand(Player);

/// <summary>Joins the pieces the hero wears into the assembled relic (ADR-121); free, any time on the owner's turn.</summary>
public sealed record AssembleRelicCommand(PlayerId Player, HeroId Hero, Common.ArtifactId Relic) : GameCommand(Player);

/// <summary>Takes an assembled relic the hero wears or carries apart into its pieces (ADR-121); free, any time on the owner's turn.</summary>
public sealed record TakeRelicApartCommand(PlayerId Player, HeroId Hero, Common.ArtifactId Relic) : GameCommand(Player);

/// <summary>
/// Gives an artifact to another own hero while their exchange is open: the worn one when <paramref name="Worn"/>, else from the backpack first,
/// else off the body. It goes into the receiver's backpack, or with <paramref name="Wear"/> onto its body (the exchange screen, ADR-153).
/// </summary>
public sealed record GiveArtifactCommand(PlayerId Player, HeroId FromHero, Common.ArtifactId Artifact, HeroId ToHero, bool Worn = false, bool Wear = false) : GameCommand(Player);

/// <summary>Hands a war machine to another own hero that has none in that slot, while their exchange is open (ADR-070, CMB-3).</summary>
public sealed record GiveWarMachineCommand(PlayerId Player, HeroId FromHero, Battles.WarMachineSlot Slot, HeroId ToHero) : GameCommand(Player);

/// <summary>Hands every war machine the receiver lacks to it, while the exchange of the two heroes is open (ADR-407).</summary>
public sealed record GiveWarMachinesCommand(PlayerId Player, HeroId FromHero, HeroId ToHero) : GameCommand(Player);

/// <summary>
/// Moves artifacts between two own heroes whose exchange is open, all at once (ADR-407): everything (worn ones worn by the receiver where it has room,
/// the rest carried), the backpack only, or the two worn sets swapped. Nothing changes when the receiver's backpack cannot take its part.
/// </summary>
public sealed record TransferArtifactsCommand(PlayerId Player, HeroId FromHero, HeroId ToHero, Artifacts.ArtifactTransfer Kind) : GameCommand(Player);

/// <summary>Sets how the hero's army stands when a battle starts (ADR-462): loose or tight.</summary>
public sealed record SetFormationCommand(PlayerId Player, HeroId Hero, Heroes.ArmyFormation Formation) : GameCommand(Player), IHeroCommand;

/// <summary>Takes off everything the hero wears into its backpack (ADR-407), when the backpack has room for all of it.</summary>
public sealed record UnequipAllCommand(PlayerId Player, HeroId Hero) : GameCommand(Player);

/// <summary>Hires a hero the town's tavern offers (roster id) for the owner; it appears on the town's entrance (ADR-060).</summary>
public sealed record HireHeroCommand(PlayerId Player, MapObjectId Town, HeroTypeId Hero) : GameCommand(Player);

/// <summary>Appoints an own hero with Stewardship governor of an own town (ADR-063); it stops governing any other town.</summary>
public sealed record AppointGovernorCommand(PlayerId Player, MapObjectId Town, HeroId Hero) : GameCommand(Player);

/// <summary>Dismisses the governor of an own town.</summary>
public sealed record DismissGovernorCommand(PlayerId Player, MapObjectId Town) : GameCommand(Player);

/// <summary>
/// Trades <paramref name="Amount"/> units of a resource against gold at a marketplace (ADR-067), in the owner's turn, with no cap and no
/// hero needed. Without <paramref name="MapMarketplace"/> the player's marketplace towns set the rate; with it one of the player's
/// heroes must stand on that map marketplace, which trades at a fixed rate.
/// </summary>
public sealed record TradeResourceCommand(
    PlayerId Player, Economy.ResourceType Resource, Economy.TradeDirection Direction, int Amount, MapObjectId? MapMarketplace = null)
    : GameCommand(Player);

/// <summary>
/// Trades one resource for another, gold on neither side (ADR-296): <paramref name="Amount"/> units of <paramref name="Get"/> for what they cost in
/// <paramref name="Give"/> at <c>Economy.MarketplaceRules.ExchangeCost</c>, the rate of the player's marketplace towns or of the map marketplace
/// one of its heroes stands on.
/// </summary>
public sealed record ExchangeResourcesCommand(
    PlayerId Player, Economy.ResourceType Give, Economy.ResourceType Get, int Amount, MapObjectId? MapMarketplace = null)
    : GameCommand(Player);

/// <summary>Sends resources to a teammate (ADR-296): the sender needs a town with a marketplace; enemies and itself are refused.</summary>
public sealed record SendResourcesCommand(PlayerId Player, PlayerId To, Economy.ResourceSet Amount) : GameCommand(Player);

public sealed record ChooseBattleWidthCommand(PlayerId Player, int Width) : GameCommand(Player), IBattleCommand;

/// <summary>Deployment step (ADR-072): put the own stack <paramref name="Unit"/> at <paramref name="To"/> within the deployment zone.</summary>
public sealed record BattleDeployCommand(PlayerId Player, int Unit, CellPosition To) : GameCommand(Player), IBattleCommand;

/// <summary>Ends the deployment step ("Start battle").</summary>
public sealed record BattleStartCommand(PlayerId Player) : GameCommand(Player), IBattleCommand;

public sealed record BattleMoveCommand(PlayerId Player, CellPosition To) : GameCommand(Player), IBattleCommand;

/// <summary>Melee attack; <paramref name="From"/> is where to stand (null = closest placement next to the target).</summary>
public sealed record BattleAttackCommand(PlayerId Player, int Target, CellPosition? From = null) : GameCommand(Player), IBattleCommand;

public sealed record BattleShootCommand(PlayerId Player, int Target) : GameCommand(Player), IBattleCommand;

/// <summary>The siege engine, controlled from Basic Ballistics, fires at a wall section, the gate, the keep or a tower (ADR-106).</summary>
public sealed record BattleShootStructureCommand(PlayerId Player, int Structure) : GameCommand(Player), IBattleCommand;

/// <summary>The active stack hits the gate in melee (ADR-120); <paramref name="From"/> is where to stand.</summary>
public sealed record BattleAttackStructureCommand(PlayerId Player, int Structure, CellPosition? From = null) : GameCommand(Player), IBattleCommand;

/// <summary>The active creature caster casts <paramref name="Spell"/> (its first spell when null, ADR-514) at a stack or a cell (ADR-120).</summary>
public sealed record BattleCreatureCastCommand(PlayerId Player, int? Target = null, CellPosition? Cell = null, string? Spell = null)
    : GameCommand(Player), IBattleCommand;

/// <summary>The player's hero uses a warcry (Stronghold, ADR-067): no mana, and the active unit keeps its action.</summary>
public sealed record BattleWarcryCommand(PlayerId Player, Battles.Warcry Warcry) : GameCommand(Player), IBattleCommand;

/// <summary>
/// The hero casts a spell at a stack or a cell, as the spell needs (ADR-110); the active unit keeps its action. A move (ADR-151) takes the stack
/// <paramref name="Target"/> to <paramref name="Cell"/> (its footprint's top-left); a drain heals the own stack <paramref name="Second"/>.
/// </summary>
public sealed record BattleCastCommand(PlayerId Player, Common.SpellId Spell, int? Target = null, CellPosition? Cell = null, int? Second = null) : GameCommand(Player), IBattleCommand;

public sealed record BattleWaitCommand(PlayerId Player) : GameCommand(Player), IBattleCommand;

public sealed record BattleDefendCommand(PlayerId Player) : GameCommand(Player), IBattleCommand;

/// <summary>The player's hero flees: its army is lost and it leaves the map for the player's taverns (ADR-038, ADR-081).</summary>
public sealed record BattleRetreatCommand(PlayerId Player) : GameCommand(Player), IBattleCommand;

/// <summary>
/// The player's hero surrenders to the other player (ADR-070, ADR-081): half the gold cost of its surviving creatures goes to that player, and
/// the hero leaves the map with its army for the player's taverns. Not against neutrals.
/// </summary>
public sealed record BattleSurrenderCommand(PlayerId Player) : GameCommand(Player), IBattleCommand;

/// <summary>Quick combat: the AI fights the rest of the battle for both sides.</summary>
public sealed record AutoResolveBattleCommand(PlayerId Player) : GameCommand(Player), IBattleCommand;

/// <summary>A human player's auto combat setting (ADR-090, CMB-10); allowed at any time, also outside the player's turn.</summary>
public sealed record SetAutoCombatCommand(PlayerId Player, Battles.AutoCombatMode Mode) : GameCommand(Player);

/// <summary>Outcome of <see cref="Game.GameSession.Execute"/>.</summary>
/// <param name="IsAccepted">False when the command was refused; then nothing changed and it was not logged.</param>
/// <param name="Refusal">Why it was refused.</param>
/// <param name="Outcome">Command-specific result: <see cref="Heroes.MoveResult"/> for steps, <see cref="Heroes.MovementOutcome"/> for moves.</param>
public sealed record CommandResult(bool IsAccepted, KeyedLine? Refusal = null, object? Outcome = null)
{
    /// <summary>Why it was refused, in the language chosen: for screens, logs and tests.</summary>
    public string? Error => Refusal?.Text;

    public static CommandResult Accepted(object? outcome = null) => new(true, null, outcome);

    public static CommandResult Rejected(KeyedLine refusal) => new(false, refusal);

    /// <summary>
    /// A command a LAN client has sent to the host (<see cref="ICommandRoute"/>, ADR-192): not run yet; the game changes when the host has run
    /// it and sends it back, and the host's refusal comes back on its own.
    /// </summary>
    public static CommandResult Sent() => new(true) { IsSent = true };

    /// <summary>Sent to the host rather than run here (<see cref="Sent"/>); <see cref="Outcome"/> is then null.</summary>
    public bool IsSent { get; init; }

    /// <summary>Refused only because it would have changed nothing (<see cref="CommandRefusedException.ChangesNothing"/>, ADR-525).</summary>
    public bool ChangesNothing { get; init; }

    /// <summary>Throws <see cref="InvalidOperationException"/> for a refused command; returns the result otherwise.</summary>
    public CommandResult ThrowIfRejected() => IsAccepted ? this : throw new InvalidOperationException(Error);
}

/// <summary>A hero casts an adventure spell (ADR-120); <paramref name="Target"/> is the tile for Dimension Door.</summary>
public sealed record CastAdventureSpellCommand(PlayerId Player, HeroId Hero, Common.SpellId Spell, MapPosition? Target = null) : GameCommand(Player), IHeroCommand;
