using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Data.Records;

/// <summary>
/// A replayable game (<c>*.ewreplay.json</c>) or a saved game (<c>*.ewsave.json</c>, ADR-058): the map as it was at the
/// start, the game options (incl. the seed) and every accepted command. <see cref="FinalDigest"/> lets a replay prove it
/// reached the same state. Version 2 adds <see cref="Save"/>, version 3 <see cref="Generated"/>, version 4 <see cref="DigestVersion"/>, version 5
/// names the options' <c>difficulty</c> HoMM3's way (was <c>complexity</c>, one step lower; ADR-225), version 6 adds <see cref="Campaign"/> and the
/// options' carried heroes (ADR-241), version 7 the options' play-test rules and the cheat commands (ADR-267), version 8 the generated map's
/// monster strength (<see cref="GenerationInfo.Monsters"/>, ADR-420); older files still load.
/// </summary>
public sealed record GameRecordDocument
{
    public const int CurrentFormatVersion = 8;

    /// <summary>The first version whose options name the difficulty <c>difficulty</c>, Easy … Master (ADR-225).</summary>
    internal const int DifficultyVersion = 5;

    public int FormatVersion { get; init; } = CurrentFormatVersion;

    public required MapDocument Map { get; init; }

    public required GameOptions Options { get; init; }

    public required IReadOnlyList<GameCommand> Commands { get; init; }

    /// <summary><see cref="GameStateDigest"/> after the last command, if recorded.</summary>
    public string? FinalDigest { get; init; }

    /// <summary>
    /// The <see cref="GameStateDigest"/> version <see cref="FinalDigest"/> was computed with (ADR-213); a file without one was made before digests
    /// had versions (<see cref="GameStateDigest.FirstVersion"/>).
    /// </summary>
    public int DigestVersion { get; init; } = GameStateDigest.FirstVersion;

    /// <summary>Throws <see cref="InvalidOperationException"/> when <paramref name="state"/> is not the state <see cref="FinalDigest"/> records.</summary>
    public void CheckFinalDigest(GameState state)
    {
        if (FinalDigest is not null && DigestVersion is < GameStateDigest.FirstVersion or > GameStateDigest.CurrentVersion)
        {
            throw new InvalidOperationException($"The record's digest version {DigestVersion} is unknown to this game (it knows {GameStateDigest.FirstVersion} to {GameStateDigest.CurrentVersion}).");
        }

        if (FinalDigest is { } expected && GameStateDigest.Compute(state, DigestVersion) is var actual && actual != expected)
        {
            throw new InvalidOperationException($"Replay ended in state {actual}, the record says {expected}.");
        }
    }

    /// <summary>What the save menu shows; present in saved games.</summary>
    public SaveInfo? Save { get; init; }

    /// <summary>How the map was generated, for a game on a random map (RMG-5); null for a hand-made map.</summary>
    public GenerationInfo? Generated { get; init; }

    /// <summary>The campaign this game is a map of (ADR-241), so a loaded save goes on with it once the map is won; null for a single game.</summary>
    public CampaignRecord? Campaign { get; init; }
}

/// <summary>
/// A campaign map's place in its campaign (ADR-241): where the campaign comes from (<see cref="Source"/>, the front-end's name for it: a shipped
/// campaign or a campaign file) and where it stood when this map began (<see cref="Progress"/>: the map's index, the difficulty, what it carried in).
/// </summary>
public sealed record CampaignRecord(string Source, Domain.Campaigns.CampaignProgress Progress);

/// <summary>
/// The inputs of a generated map (the map itself is in <see cref="GameRecordDocument.Map"/>): template, size, seed, the attempt the generator kept,
/// the generator version (<see cref="MapGenerator.Version"/>), shown with the seed so a seed shared with another version can be warned about, and
/// the map's monster strength (RMG-17, ADR-420; normal in files before format 8).
/// </summary>
public sealed record GenerationInfo(string Template, int Size, ulong Seed, int Attempt, int GeneratorVersion, MapMonsterStrength Monsters = MapMonsterStrength.Normal)
{
    /// <summary>This version of the game's generator.</summary>
    public static GenerationInfo Of(string template, int size, ulong seed, int attempt, MapMonsterStrength monsters = MapMonsterStrength.Normal) =>
        new(template, size, seed, attempt, MapGenerator.Version, monsters);

    /// <summary>A warning when the seed would give another map with this game's generator; null when it gives the same one.</summary>
    public string? VersionWarning => GeneratorVersion == MapGenerator.Version
        ? null
        : $"This map was generated by generator version {GeneratorVersion}; this game has version {MapGenerator.Version}, so the same seed may give another map.";
}

/// <summary>The label of a saved game: enough to pick it from a list without replaying it.</summary>
/// <param name="Name">The name the player gave the save.</param>
/// <param name="SavedAt">UTC time of saving, ISO 8601.</param>
/// <param name="Date">The game's calendar date.</param>
/// <param name="Player">Whose turn it was.</param>
/// <param name="InBattle">Saved in the middle of a battle.</param>
/// <param name="Map">Name of the map.</param>
public sealed record SaveInfo(string Name, string SavedAt, string Date, string Player, bool InBattle, string Map);

/// <summary>Records and replays games from their command logs (ADR-036).</summary>
public static class GameReplay
{
    /// <summary>
    /// Captures a finished or ongoing session. <paramref name="initialMap"/> must be the map document the
    /// session was created from (save it before starting: the live state has changed since).
    /// </summary>
    public static GameRecordDocument Record(
        MapDocument initialMap, GameSession session, string? saveName = null, GenerationInfo? generated = null, CampaignRecord? campaign = null) => new()
    {
        Map = initialMap,
        Generated = generated,
        Campaign = campaign,
        Options = session.State.Options,
        Commands = session.CommandLog.ToList(),
        FinalDigest = GameStateDigest.Compute(session.State),
        DigestVersion = GameStateDigest.CurrentVersion,
        Save = saveName is null
            ? null
            : new SaveInfo(
                saveName,
                DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                session.State.Date.ToString(),
                session.State.CurrentPlayer.Name,
                session.State.OpenBattles.Count > 0,
                initialMap.Name),
    };

    /// <summary>
    /// Rebuilds the game from the record: same map, options and commands. Throws <see cref="InvalidOperationException"/>
    /// if a command is refused or the final digest differs (the game is not deterministic, or content changed). <paramref name="content"/> is
    /// the game's content tables (the built-in tables when left out).
    /// </summary>
    public static GameSession Replay(GameRecordDocument record, ContentCatalogs? content = null)
    {
        var session = new GameSession(MapConverter.ToGameState(record.Map, content, record.Options));
        session.Start();
        for (var i = 0; i < record.Commands.Count; i++)
        {
            var result = session.Execute(record.Commands[i]);
            if (!result.IsAccepted)
            {
                throw new InvalidOperationException($"Replay diverged at command {i} ({record.Commands[i]}): {result.Error}");
            }
        }

        record.CheckFinalDigest(session.State);
        return session;
    }
}

public static class GameRecordSerializer
{
    public const string FileExtension = ".ewreplay.json";

    /// <summary>Saved games use the same document under their own extension (ADR-058).</summary>
    public const string SaveExtension = ".ewsave.json";

    /// <summary>Every concrete command and its name in records and LAN messages; a name, once saved, never changes (<c>RecordCommandTypesTests</c>).</summary>
    internal static readonly IReadOnlyList<(Type Type, string Name)> CommandTypes =
    [
        (typeof(StepHeroCommand), "step"),
        (typeof(MoveHeroCommand), "move"),
        (typeof(EndTurnCommand), "endTurn"),
        (typeof(HandToComputerCommand), "handToComputer"),
        (typeof(HandToPersonCommand), "handToPerson"),
        (typeof(PlayTurnByTurnCommand), "turnByTurn"),
        (typeof(CheatResourcesCommand), "cheatResources"),
        (typeof(CheatLevelsCommand), "cheatLevels"),
        (typeof(CheatCreaturesCommand), "cheatCreatures"),
        (typeof(ResolveTreasureChestCommand), "chest"),
        (typeof(ChooseTrainingCommand), "training"),
        (typeof(AnswerCartographerCommand), "cartographer"),
        (typeof(AnswerSphinxCommand), "sphinx"),
        (typeof(AnswerPandorasBoxCommand), "pandorasBox"),
        (typeof(AnswerMapEventCommand), "mapEvent"),
        (typeof(ChooseEventArmyCommand), "eventArmy"),
        (typeof(AnswerDepositCommand), "deposit"),
        (typeof(HireAtMapTavernCommand), "hireAtTavern"),
        (typeof(MoveGarrisonStackCommand), "garrisonStack"),
        (typeof(ChooseWitchHutSkillCommand), "witchHut"),
        (typeof(BuyArtifactCommand), "buyArtifact"),
        (typeof(TakeLessonCommand), "lesson"),
        (typeof(DigCommand), "dig"),
        (typeof(RecruitAtRefugeeCampCommand), "recruitRefugees"),
        (typeof(SacrificeCreaturesCommand), "sacrificeCreatures"),
        (typeof(SacrificeArtifactCommand), "sacrificeArtifact"),
        (typeof(ChooseTownGateCommand), "townGate"),
        (typeof(UpgradeAtHillFortCommand), "hillFort"),
        (typeof(BuyWarMachineAtFactoryCommand), "factory"),
        (typeof(CompleteExchangeCommand), "closeExchange"),
        (typeof(RevertExchangeCommand), "revertExchange"),
        (typeof(OpenTownExchangeCommand), "openTownExchange"),
        (typeof(ChooseSkillCommand), "chooseSkill"),
        (typeof(MoveStackCommand), "moveStack"),
        (typeof(ArrangeArmyCommand), "arrangeArmy"),
        (typeof(RespondToGuardCommand), "guard"),
        (typeof(BuildCommand), "build"),
        (typeof(BuildDwellingCommand), "buildDwelling"),
        (typeof(RecruitCommand), "recruit"),
        (typeof(RecruitAtDwellingCommand), "recruitAtDwelling"),
        (typeof(OrderCaravanCommand), "orderCaravan"),
        (typeof(SendTroopsCommand), "sendTroops"),
        (typeof(FetchResourcesCommand), "fetchResources"),
        (typeof(UpgradeStackCommand), "upgradeStack"),
        (typeof(MoveTownStackCommand), "moveTownStack"),
        (typeof(TransformCreaturesCommand), "transformCreatures"),
        (typeof(BuyWarMachineCommand), "buyWarMachine"),
        (typeof(BuySpellBookCommand), "buySpellBook"),
        (typeof(EnterGarrisonCommand), "enterGarrison"),
        (typeof(LeaveGarrisonCommand), "leaveGarrison"),
        (typeof(SwapTownHeroesCommand), "swapTownHeroes"),
        (typeof(RecruitManyCommand), "recruitMany"),
        (typeof(UpgradeAllCommand), "upgradeAll"),
        (typeof(DismissStackCommand), "dismissStack"),
        (typeof(DismissHeroCommand), "dismissHero"),
        (typeof(RenameTownCommand), "renameTown"),
        (typeof(ExchangeResourcesCommand), "exchangeResources"),
        (typeof(SendResourcesCommand), "sendResources"),
        (typeof(TradeResourceCommand), "tradeResource"),
        (typeof(HireHeroCommand), "hireHero"),
        (typeof(AppointGovernorCommand), "appointGovernor"),
        (typeof(DismissGovernorCommand), "dismissGovernor"),
        (typeof(EquipArtifactCommand), "equipArtifact"),
        (typeof(UnequipArtifactCommand), "unequipArtifact"),
        (typeof(AssembleRelicCommand), "assembleRelic"),
        (typeof(TakeRelicApartCommand), "takeRelicApart"),
        (typeof(GiveArtifactCommand), "giveArtifact"),
        (typeof(GiveWarMachineCommand), "giveWarMachine"),
        (typeof(GiveWarMachinesCommand), "giveWarMachines"),
        (typeof(TransferArtifactsCommand), "transferArtifacts"),
        (typeof(UnequipAllCommand), "unequipAll"),
        (typeof(ChooseBattleWidthCommand), "battleWidth"),
        (typeof(BattleDeployCommand), "battleDeploy"),
        (typeof(BattleStartCommand), "battleStart"),
        (typeof(BattleMoveCommand), "battleMove"),
        (typeof(BattleAttackCommand), "battleAttack"),
        (typeof(BattleShootCommand), "battleShoot"),
        (typeof(BattleShootStructureCommand), "battleShootStructure"),
        (typeof(BattleAttackStructureCommand), "battleAttackStructure"),
        (typeof(BattleCreatureCastCommand), "battleCreatureCast"),
        (typeof(CastAdventureSpellCommand), "castAdventureSpell"),
        (typeof(BattleWarcryCommand), "battleWarcry"),
        (typeof(BattleCastCommand), "battleCast"),
        (typeof(BattleWaitCommand), "battleWait"),
        (typeof(BattleDefendCommand), "battleDefend"),
        (typeof(BattleRetreatCommand), "battleRetreat"),
        (typeof(BattleSurrenderCommand), "battleSurrender"),
        (typeof(AutoResolveBattleCommand), "battleAuto"),
        (typeof(SetAutoCombatCommand), "autoCombat"),
    ];

    /// <summary>Map JSON settings plus the command hierarchy (kept out of Domain) and compact ids.</summary>
    internal static readonly JsonSerializerOptions Options = CreateOptions();

    /// <summary>
    /// The record's JSON settings (commands, maps, compact ids), with <paramref name="modifier"/> for one more type hierarchy: the LAN messages
    /// carry commands and records (ADR-192).
    /// </summary>
    public static JsonSerializerOptions CreateOptions(Action<JsonTypeInfo>? modifier = null)
    {
        var resolver = new DefaultJsonTypeInfoResolver { Modifiers = { AddCommandTypes, Maps.MapConverter.AddObjectTypes, Maps.MapEventJson.AddTypes } };
        if (modifier is not null)
        {
            resolver.Modifiers.Add(modifier);
        }

        return new(JsonDefaults.Options)
        {
            TypeInfoResolver = resolver,
            Converters = { new IdConverter<PlayerId>(v => new(v), id => id.Value), new IdConverter<HeroId>(v => new(v), id => id.Value),
                new IdConverter<MapObjectId>(v => new(v), id => id.Value) },
        };
    }

    public static string Serialize(GameRecordDocument record) => JsonSerializer.Serialize(record, Options);

    /// <summary>
    /// Reads a replay or a save; its map, when older, is upgraded to the current format first (<see cref="MapMigrations"/>, ADR-174), and so are
    /// the options of a record before <see cref="GameRecordDocument.DifficultyVersion"/>.
    /// </summary>
    public static GameRecordDocument Deserialize(string json) =>
        (Upgrade(json) is { } upgraded
            ? upgraded.Deserialize<GameRecordDocument>(Options)
            : JsonSerializer.Deserialize<GameRecordDocument>(json, Options))
        ?? throw new FormatException("Replay file is empty.");

    /// <summary>The record's JSON upgraded to the current format; null when it needs nothing (it is then read as it is).</summary>
    private static JsonNode? Upgrade(string json)
    {
        var upgraded = MapMigrations.Upgrade(json, "map");
        if (VersionOf(json) is not { } version || version >= GameRecordDocument.DifficultyVersion)
        {
            return upgraded;
        }

        var root = upgraded ?? JsonNode.Parse(json, new JsonNodeOptions { PropertyNameCaseInsensitive = true });
        if (root is JsonObject record && record["options"] is JsonObject options && options["complexity"] is { } complexity)
        {
            options.Remove("complexity");
            options["difficulty"] = complexity;
            DifficultyNames.Upgrade(options, "difficulty");
        }

        return root;
    }

    /// <summary>The record's top-level <c>formatVersion</c> (1 when it names none), read without parsing the rest; null when the text is no record.</summary>
    private static int? VersionOf(string json)
    {
        try
        {
            var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(json));
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return null;
            }

            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                var isVersion = string.Equals(reader.GetString(), "formatVersion", StringComparison.OrdinalIgnoreCase);
                reader.Read();
                if (isVersion)
                {
                    return reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var version) ? version : null;
                }

                reader.Skip();
            }

            return 1;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Writes the record to a file (replacing it) as it serializes, without the whole text in memory first (<see cref="Write"/>).</summary>
    public static void Save(GameRecordDocument record, string path)
    {
        // Written beside the target and moved over it, so a save that fails part way leaves the file at the path as it was.
        var temp = path + ".part";
        try
        {
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                Write(record, stream);
            }

            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            File.Delete(temp);
            throw;
        }
    }

    /// <summary>Writes the record to <paramref name="stream"/> as UTF-8 JSON as it serializes: the bytes of <see cref="Serialize"/>'s text, without a byte order mark.</summary>
    public static void Write(GameRecordDocument record, Stream stream) => JsonSerializer.Serialize(stream, record, Options);

    public static GameRecordDocument Load(string path) => Deserialize(File.ReadAllText(path));

    private static void AddCommandTypes(JsonTypeInfo info)
    {
        if (info.Type != typeof(GameCommand))
        {
            return;
        }

        info.PolymorphismOptions = new JsonPolymorphismOptions
        {
            TypeDiscriminatorPropertyName = "type",
            UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization,
        };
        foreach (var (type, name) in CommandTypes)
        {
            info.PolymorphismOptions.DerivedTypes.Add(new JsonDerivedType(type, name));
        }
    }

    /// <summary>Writes strongly typed ids as plain numbers.</summary>
    private sealed class IdConverter<T>(Func<int, T> create, Func<T, int> value) : JsonConverter<T>
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => create(reader.GetInt32());

        public override void Write(Utf8JsonWriter writer, T id, JsonSerializerOptions options) => writer.WriteNumberValue(value(id));
    }
}
