using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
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
/// monster strength (<see cref="GenerationInfo.Monsters"/>, ADR-420), version 9 an optional <see cref="Replay"/> summary (ADR-679), and version 10
/// a hero's step that passes over its tile (<see cref="StepHeroCommand.Passing"/>, ADR-761). Version 11 adds movement stops and saved routes (ADR-772).
/// </summary>
public sealed record GameRecordDocument
{
    public const int CurrentFormatVersion = 11;

    /// <summary>The first version whose options name the difficulty <c>difficulty</c>, Easy … Master (ADR-225).</summary>
    internal const int DifficultyVersion = 5;

    [JsonPropertyOrder(-2)]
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

    /// <summary>
    /// Whether a refusal met while this record is replayed is passed over, not a divergence: the command would have changed nothing, and the
    /// record was written by a build that still took and logged such a command (before digest version 4, ADR-525). The game it leads to is
    /// the same either way.
    /// </summary>
    public bool PassesOver(CommandResult result) =>
        !result.IsAccepted && result.ChangesNothing && DigestVersion < GameStateDigest.FourthVersion;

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
    [JsonPropertyOrder(-1)]
    public SaveInfo? Save { get; init; }

    /// <summary>Unfinished plans, separate from the replayed commands and final digest.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<HeroRoutePlan>? Routes { get; init; }

    /// <summary>A replay's ending player, date and recorded time, kept apart from the save label; null in ordinary saves.</summary>
    [JsonPropertyOrder(-1)]
    public ReplayInfo? Replay { get; init; }

    /// <summary>How the map was generated, for a game on a random map (RMG-5); null for a hand-made map.</summary>
    [JsonPropertyOrder(-1)]
    public GenerationInfo? Generated { get; init; }

    /// <summary>The campaign this game is a map of (ADR-241), so a loaded save goes on with it once the map is won; null for a single game.</summary>
    [JsonPropertyOrder(-1)]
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

    /// <summary>
    /// A warning when the seed would give another map with this game's generator; null when it gives the same one. It is for the screen, in its
    /// reader's language: a method, so no file holds it.
    /// </summary>
    public string? VersionWarning() => GeneratorVersion == MapGenerator.Version
        ? null
        : Texts.Line("save.generator-version", ("made", GeneratorVersion), ("version", MapGenerator.Version));
}

/// <summary>The label of a saved game: enough to pick it from a list without replaying it.</summary>
/// <param name="Name">The name the player gave the save.</param>
/// <param name="SavedAt">UTC time of saving, ISO 8601.</param>
/// <param name="Date">The game's calendar date.</param>
/// <param name="Player">Whose turn it was.</param>
/// <param name="InBattle">Saved in the middle of a battle.</param>
/// <param name="Map">Name of the map.</param>
public sealed record SaveInfo(string Name, string SavedAt, string Date, string Player, bool InBattle, string Map);

/// <summary>Lightweight selection details for a replay, so its list need not read or replay the command log.</summary>
public sealed record ReplayInfo(string RecordedAt, string Date, string Player, string Map);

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
        Replay = saveName is null
            ? new ReplayInfo(
                "",
                session.State.Date.ToString(),
                session.State.CurrentPlayer.Name,
                initialMap.Name)
            : null,
        Options = session.State.Options,
        Commands = session.CommandLog.ToList(),
        Routes = saveName is not null && session.RoutePlans.Snapshot() is { Length: > 0 } plans ? plans : null,
        FinalDigest = GameStateDigest.Compute(session.State, session.RecordDigestVersion),
        DigestVersion = session.RecordDigestVersion,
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
        var session = GameSession.FromRecord(MapConverter.ToGameState(record.Map, content, record.Options), record.DigestVersion);
        session.Start();
        for (var i = 0; i < record.Commands.Count; i++)
        {
            var result = session.Execute(record.Commands[i]);
            if (!result.IsAccepted && !record.PassesOver(result))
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
        (typeof(SetFormationCommand), "setFormation"),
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

    /// <summary><see cref="Options"/> holding a file to the model's nullable annotations (ADR-526): a save or a replay may come from another player.</summary>
    internal static readonly JsonSerializerOptions ReadOptions = JsonDefaults.Strict(Options);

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

    private static ReadOnlySpan<byte> Utf8Bom => [0xEF, 0xBB, 0xBF];

    private static readonly JsonNodeOptions NodeOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Text to UTF-8 as the JSON reader takes a string: a broken surrogate pair is an error, not a replacement character.</summary>
    private static readonly System.Text.UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// Reads a replay or a save; its map, when older, is upgraded to the current format first (<see cref="MapMigrations"/>, ADR-174), and so are
    /// the options of a record before <see cref="GameRecordDocument.DifficultyVersion"/>.
    /// </summary>
    public static GameRecordDocument Deserialize(string json) => Deserialize(StrictUtf8.GetBytes(json));

    /// <summary>Reads a replay or a save from its UTF-8 JSON (no byte order mark), as <see cref="Deserialize(string)"/> reads its text.</summary>
    public static GameRecordDocument Deserialize(ReadOnlySpan<byte> utf8)
    {
        var (record, map) = VersionsOf(utf8);
        CheckVersion(record);
        var result = (Upgrade(utf8, record, map) is { } upgraded
            ? upgraded.Deserialize<GameRecordDocument>(ReadOptions)
            : JsonSerializer.Deserialize<GameRecordDocument>(utf8, ReadOptions))
            ?? throw new FormatException("Replay file is empty.");
        CheckVersion(result.FormatVersion);
        return result;
    }

    internal static void CheckVersion(int? version)
    {
        if (version > GameRecordDocument.CurrentFormatVersion)
        {
            throw new FormatException($"Game record version {version} requires a newer game.");
        }
    }

    /// <summary>The record's JSON upgraded to the current format; null when it needs nothing (it is then read as it is).</summary>
    private static JsonNode? Upgrade(ReadOnlySpan<byte> utf8, int? record, int map)
    {
        JsonNode? upgraded = null;
        if (map < MapDocument.CurrentFormatVersion)
        {
            var root = JsonNode.Parse(utf8, NodeOptions)!.AsObject();
            MapMigrations.Upgrade(root["map"]!.AsObject(), map);
            upgraded = root;
        }

        if (record is not { } version || version >= GameRecordDocument.DifficultyVersion)
        {
            return upgraded;
        }

        var whole = upgraded ?? JsonNode.Parse(utf8, NodeOptions);
        if (whole is JsonObject document && document["options"] is JsonObject options && options["complexity"] is { } complexity)
        {
            options.Remove("complexity");
            options["difficulty"] = complexity;
            DifficultyNames.Upgrade(options, "difficulty");
        }

        return whole;
    }

    /// <summary>
    /// Both versions of a record, in one pass over its JSON without parsing it into a document: its top-level <c>formatVersion</c> (1 when it
    /// names none; null when the text is no record, or breaks off before it says), and its map's (<see cref="MapMigrations"/>: 1 when it names
    /// none; the current version when there is no map, it names an unreadable one, or the JSON is not well formed, for the reader to refuse).
    /// Names match without case, the first of a name counting, as the reader matches them.
    /// </summary>
    private static (int? Record, int Map) VersionsOf(ReadOnlySpan<byte> utf8)
    {
        int? record = null;
        var recordRead = false;
        try
        {
            var reader = new Utf8JsonReader(utf8);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return (null, MapDocument.CurrentFormatVersion);
            }

            int? map = null;
            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                var name = reader.GetString();
                reader.Read();
                if (!recordRead && string.Equals(name, "formatVersion", StringComparison.OrdinalIgnoreCase))
                {
                    record = reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var version) ? version : null;
                    recordRead = true;
                }
                else if (map is null && string.Equals(name, "map", StringComparison.OrdinalIgnoreCase))
                {
                    map = reader.TokenType == JsonTokenType.StartObject ? MapVersionOf(ref reader) : MapDocument.CurrentFormatVersion;
                }

                reader.Skip();
            }

            if (!recordRead)
            {
                (record, recordRead) = (1, true);
            }

            // Nothing may follow the record (a reader past its end throws on anything but white space).
            reader.Read();
            return (record, map ?? MapDocument.CurrentFormatVersion);
        }
        catch (JsonException)
        {
            return (recordRead ? record : null, MapDocument.CurrentFormatVersion);
        }
    }

    /// <summary>The <c>formatVersion</c> of the map whose start the reader is on, which it reads to the map's end.</summary>
    private static int MapVersionOf(ref Utf8JsonReader reader)
    {
        int? version = null;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var isVersion = version is null && string.Equals(reader.GetString(), "formatVersion", StringComparison.OrdinalIgnoreCase);
            reader.Read();
            if (isVersion)
            {
                version = reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var number) ? number : MapDocument.CurrentFormatVersion;
            }

            reader.Skip();
        }

        return version ?? MapMigrations.UnversionedFormatVersion;
    }

    /// <summary>Writes the record to a file (replacing it) as it serializes, without the whole text in memory first (<see cref="Write"/>).</summary>
    public static void Save(GameRecordDocument record, string path)
    {
        // Written beside the target and moved over it, so a save that fails part way leaves the file at the path as it was.
        AtomicFile.Write(path, stream => Write(record, stream));
    }

    /// <summary>Writes the record to <paramref name="stream"/> as UTF-8 JSON as it serializes: the bytes of <see cref="Serialize"/>'s text, without a byte order mark.</summary>
    public static void Write(GameRecordDocument record, Stream stream) => JsonSerializer.Serialize(stream, record, Options);

    /// <summary>
    /// Reads the record at <paramref name="path"/> from its bytes, read once (<see cref="Deserialize(ReadOnlySpan{byte})"/>). A file in another
    /// encoding than UTF-8 (another byte order mark, a broken sequence) is read as text, as <see cref="File.ReadAllText(string)"/> reads it.
    /// </summary>
    public static GameRecordDocument Load(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var utf8 = bytes.AsSpan();
        if (utf8.StartsWith(Utf8Bom))
        {
            utf8 = utf8[Utf8Bom.Length..];
        }

        if (System.Text.Unicode.Utf8.IsValid(utf8))
        {
            return Deserialize(utf8);
        }

        using var text = new StreamReader(new MemoryStream(bytes), System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return Deserialize(text.ReadToEnd());
    }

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
