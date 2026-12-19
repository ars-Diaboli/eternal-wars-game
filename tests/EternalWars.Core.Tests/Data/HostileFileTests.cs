using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EternalWars.Core.Data.Campaigns;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Data.Settings;
using EternalWars.Core.Data.Stamps;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Data;

/// <summary>
/// Files a player did not write (ADR-526, guardrail G9): every format sample in the <c>*Samples</c> folders beside this file, mutated mechanically
/// from its JSON tree (each number to 0, -1, 9999 and the largest int; each string to null, empty and 100,000 characters; each array to null,
/// empty and one element longer, so two levels become three; each object to null; each value to another JSON kind; each property left out; the
/// file cut in half and empty), goes through every public reader of its format. Each mutant loads, or is refused with the format's own
/// exceptions, within <see cref="PerMutant"/> and <see cref="MaxAllocated"/>: anything else would take a whole screen down with one file. The
/// normal run mutates, in an array, its first and last element and the first object of each shape; <c>EW_HOSTILE_FULL=1</c> mutates every element.
/// </summary>
public class HostileFileTests
{
    /// <summary>The longest a reader may take over one mutant (a hang shows as a mutant still running at <see cref="PerSample"/>).</summary>
    private static readonly TimeSpan PerMutant = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan PerSample = TimeSpan.FromMinutes(2);

    /// <summary>The most a reader may allocate over one mutant.</summary>
    private const long MaxAllocated = 256L << 20;

    private static readonly bool Full = Environment.GetEnvironmentVariable("EW_HOSTILE_FULL") == "1";

    /// <summary>About how many mutants of a sample the normal run reads, chosen by a hash of their names so the same ones every run.</summary>
    private const int PerSampleRun = 250;

    private static readonly Type[] MapRefusals = [typeof(FormatException), typeof(NotSupportedException)];

    /// <summary>What a save's or a replay's game throws when it is refused (<see cref="GameSaves.TryLoad"/>).</summary>
    private static readonly Type[] RecordRefusals = [typeof(FormatException), typeof(JsonException), typeof(NotSupportedException), typeof(InvalidOperationException)];

    /// <summary>The formats by the end of their file names: each reader, and the exceptions that refuse a file. No exception may come from a reader with none.</summary>
    private static readonly (string Suffix, (string Reader, Action<string> Read)[] Readers, Type[] Refusals)[] Formats =
    [
        (MapSerializer.FileExtension, [("summary", Summary), ("game and editor", GameAndEditor)], MapRefusals),
        (TemplateSerializer.FileExtension, [("template", Template)], [typeof(FormatException), typeof(NotSupportedException)]),
        (StampSerializer.FileExtension, [("stamp", json => StampSerializer.ToFragment(StampSerializer.Deserialize(json), BlankScenario.Create(12, 12)))], [typeof(FormatException)]),
        (GameRecordSerializer.SaveExtension, [("label", Label), ("game", json => GameReplay.Replay(GameRecordSerializer.Deserialize(json)))], RecordRefusals),
        (GameRecordSerializer.FileExtension, [("label", Label), ("game", json => GameReplay.Replay(GameRecordSerializer.Deserialize(json)))], RecordRefusals),
        (CampaignSerializer.FileExtension, [("campaign", json => CampaignSerializer.Deserialize(json))], [typeof(FormatException)]),
        (ZonePresetFolder.FileExtension, [("preset", json => ZonePresetFolder.Deserialize(json))], [typeof(FormatException)]),
        ("." + SettingsFile.FileName, [("settings", Settings)], []),
        ("." + RankingFile.FileName, [("ranking", RankingRows)], []),
        ("." + ProfileRecordsFile.FileName, [("records", json => ProfileRecordsFile.Read(json))], []),
    ];

    /// <summary>Every sample but the pinned results of an upgrade (<c>*.upgraded.json</c>, a current file like the current sample).</summary>
    public static TheoryData<string> Samples =>
    [
        .. Directory.GetDirectories(Pinned.Folder(), "*Samples").SelectMany(d => Directory.GetFiles(d, "*.json"))
            .Where(f => !f.EndsWith(".upgraded.json", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(Pinned.Folder(), f).Replace('\\', '/')).Order(StringComparer.Ordinal),
    ];

    [Fact]
    public void EveryFormatWithAReader_HasASample()
    {
        var samples = Samples.Select(s => (string)s.Data).ToList();

        Assert.All(Formats, f => Assert.Contains(samples, s => s.EndsWith(f.Suffix, StringComparison.Ordinal)));
    }

    /// <summary>An older map whose size no map has is refused as a map, not by the upgrade that gives it heights (which throws for no map size).</summary>
    [Theory]
    [InlineData(999)]
    [InlineData(0)]
    public void AnOlderMapOfNoMapSize_IsRefusedAsAMap(int width)
    {
        var json = JsonNode.Parse(File.ReadAllText(Path.Combine(Pinned.Folder(), "FormatSamples", "v38" + MapSerializer.FileExtension)))!;
        json["width"] = width;

        Assert.Throws<FormatException>(() => MapConverter.ToGameState(MapSerializer.Deserialize(json.ToJsonString())));
        Assert.Throws<FormatException>(() => MapFileSummary.Of(Encoding.UTF8.GetBytes(json.ToJsonString())));
    }

    [Theory]
    [MemberData(nameof(Samples))]
    public async Task EveryMutantOfASample_Loads_OrIsRefusedByItsFormat(string sample)
    {
        var format = Formats.Where(f => sample.EndsWith(f.Suffix, StringComparison.Ordinal)).ToList();
        Assert.True(format.Count == 1, $"{sample} is of no format this test knows: add its readers to {nameof(Formats)}.");
        var (_, readers, refusals) = format[0];
        var text = await File.ReadAllTextAsync(Path.Combine(Pinned.Folder(), sample), TestContext.Current.CancellationToken);
        var failures = new ConcurrentBag<(string Kind, string Example)>();
        var running = new ConcurrentDictionary<string, byte>();
        var count = 0;

        var total = 0;
        foreach (var _ in Mutants(text, _ => { total++; return false; }))
        {
        }

        var run = Task.Run(() => Parallel.ForEach(Mutants(text, name => Full || total <= PerSampleRun || Hash(name) % (ulong)total < PerSampleRun), new ParallelOptions { MaxDegreeOfParallelism = Math.Min(8, Environment.ProcessorCount) }, mutant =>
        {
            Interlocked.Increment(ref count);
            foreach (var (reader, read) in readers)
            {
                var key = $"{reader}: {mutant.Name}";
                running[key] = 0;
                var allocated = GC.GetAllocatedBytesForCurrentThread();
                var clock = Stopwatch.StartNew();
                try
                {
                    read(mutant.Text);
                }
                catch (Exception e) when (refusals.Any(t => t.IsInstanceOfType(e)))
                {
                    // refused as the format refuses a bad file
                }
                catch (Exception e)
                {
                    var at = e.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains("EternalWars.Core", StringComparison.Ordinal) && !l.Contains("Tests", StringComparison.Ordinal))?.Trim();
                    failures.Add(($"{reader}: {e.GetType().Name} {at}", $"{mutant.Name}: {e.Message}"));
                }

                if (clock.Elapsed > PerMutant)
                {
                    failures.Add(($"{reader}: slow", $"{mutant.Name}: took {clock.Elapsed.TotalSeconds:0.0} s"));
                }

                if (GC.GetAllocatedBytesForCurrentThread() - allocated > MaxAllocated)
                {
                    failures.Add(($"{reader}: allocates", $"{mutant.Name}: {(GC.GetAllocatedBytesForCurrentThread() - allocated) >> 20} MB"));
                }

                running.TryRemove(key, out _);
            }
        }), TestContext.Current.CancellationToken);

        var cancel = TestContext.Current.CancellationToken;
        Assert.True(await Task.WhenAny(run, Task.Delay(PerSample, cancel)) == run, $"{sample}: still reading after {PerSample}: {string.Join("; ", running.Keys.Take(5))}");
        await run;
        // One line per kind of failure (the reader, the exception and where it was thrown), with its first mutant.
        Assert.True(failures.IsEmpty, $"{sample}: {failures.Count} of the readings of {count} mutants failed:\n" + string.Join("\n",
            failures.GroupBy(f => f.Kind).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => $"  {g.Count()} × {g.Key}\n      e.g. {g.Select(f => f.Example).Order(StringComparer.Ordinal).First()}")));
    }

    private sealed record Mutant(string Name, string Text);

    /// <summary>The sample's mutants that <paramref name="take"/> takes by name, made one after another on one tree (each change undone before the next).</summary>
    private static IEnumerable<Mutant> Mutants(string text, Func<string, bool> take)
    {
        if (take("an empty file"))
        {
            yield return new("an empty file", "");
        }

        if (take("the first half of the file"))
        {
            yield return new("the first half of the file", text[..(text.Length / 2)]);
        }

        var root = JsonNode.Parse(text) ?? throw new InvalidOperationException("A sample is null.");
        foreach (var mutant in Within(root, "$"))
        {
            yield return mutant;
        }

        IEnumerable<Mutant> Within(JsonNode node, string path)
        {
            switch (node)
            {
                case JsonObject obj:
                    foreach (var (name, value) in obj.ToList())
                    {
                        var at = obj.IndexOf(name);
                        if (take($"{path}.{name} left out"))
                        {
                            obj.Remove(name);
                            var without = root.ToJsonString();
                            obj.Insert(at, name, value);
                            yield return new($"{path}.{name} left out", without);
                        }

                        foreach (var mutant in Changes(value, $"{path}.{name}", v => obj[name] = v))
                        {
                            yield return mutant;
                        }
                    }

                    break;
                case JsonArray array:
                    foreach (var i in Visited(array))
                    {
                        foreach (var mutant in Changes(array[i], $"{path}[{i}]", v => array[i] = v))
                        {
                            yield return mutant;
                        }
                    }

                    break;
            }
        }

        // Each replacement of the node, then the mutants within it.
        IEnumerable<Mutant> Changes(JsonNode? node, string path, Action<JsonNode?> put)
        {
            foreach (var (what, replacement) in Replacements(node))
            {
                if (take($"{path} {what}"))
                {
                    put(replacement);
                    var mutated = root.ToJsonString();
                    put(node);
                    yield return new($"{path} {what}", mutated);
                }
            }

            if (node is not null)
            {
                foreach (var mutant in Within(node, path))
                {
                    yield return mutant;
                }
            }
        }
    }

    /// <summary>The elements of an array to mutate within: all in a full run, else the first, the last and the first object of each shape.</summary>
    private static IEnumerable<int> Visited(JsonArray array)
    {
        if (Full)
        {
            return Enumerable.Range(0, array.Count);
        }

        var shapes = new HashSet<string>(StringComparer.Ordinal);
        return Enumerable.Range(0, array.Count).Where(i => i == 0 || i == array.Count - 1
            || (array[i] is JsonObject obj && shapes.Add(string.Join(',', obj.Select(p => p.Key)) + (obj["kind"] is JsonValue kind ? kind.ToJsonString() : ""))));
    }

    private static IEnumerable<(string What, JsonNode? Replacement)> Replacements(JsonNode? node)
    {
        if (node is not null)
        {
            yield return ("to null", null);
        }

        switch (node)
        {
            case JsonObject:
                yield return ("to an array", new JsonArray());
                break;
            case JsonArray array:
                yield return ("to empty", new JsonArray());
                yield return ("to an object", new JsonObject());
                if (array.Count > 0)
                {
                    var longer = (JsonArray)array.DeepClone();
                    longer.Add(array[^1]?.DeepClone());
                    yield return ("one element longer", longer);
                }

                break;
            case JsonValue value when value.GetValueKind() == JsonValueKind.Number:
                foreach (var number in new[] { 0, -1, 9999, int.MaxValue })
                {
                    yield return ($"to {number}", JsonValue.Create(number));
                }

                yield return ("to a string", JsonValue.Create("1"));
                break;
            case JsonValue value when value.GetValueKind() == JsonValueKind.String:
                yield return ("to empty", JsonValue.Create(""));
                yield return ("to 100,000 characters", JsonValue.Create(new string('x', 100_000)));
                yield return ("to a number", JsonValue.Create(7));
                break;
            case JsonValue:
                yield return ("to a string", JsonValue.Create("x"));
                break;
            case null:
                yield return ("to a number", JsonValue.Create(1));
                break;
        }
    }

    /// <summary>FNV-1a of the mutant's name: the same in every run (unlike <see cref="string.GetHashCode()"/>).</summary>
    private static ulong Hash(string name)
    {
        var hash = 14695981039346656037UL;
        foreach (var c in name)
        {
            hash = (hash ^ c) * 1099511628211UL;
        }

        return hash;
    }

    /// <summary>The map as the game and as the editor build it (the editor does not check the events), from one reading of the file.</summary>
    private static void GameAndEditor(string json)
    {
        var document = MapSerializer.Deserialize(json);
        try
        {
            MapConverter.ToGameState(document);
        }
        catch (Exception e) when (MapRefusals.Any(t => t.IsInstanceOfType(e)))
        {
            // the game refuses it; the editor may still open it
        }

        MapConverter.ToGameState(document, checkEvents: false);
    }

    private static void Summary(string json) => MapFileSummary.Of(Encoding.UTF8.GetBytes(json));

    private static void Template(string json)
    {
        var template = TemplateSerializer.Deserialize(json);
        if (TemplateValidator.IsValid(template))
        {
            _ = StartSlots.Of(template);
        }
    }

    private static void Label(string json) => GameRecordLabel.Read(new MemoryStream(Encoding.UTF8.GetBytes(json)));

    private static void Settings(string json)
    {
        SettingsFile.Read(json);
        SettingsFile.ReadInterface(json);
        SettingsFile.ReadLayout(json);
        SettingsFile.ReadAudio(json);
    }

    private static void RankingRows(string json)
    {
        var ranking = RankingFile.Read(json);
        RankingText.Rows(ranking.RandomMaps, new HashSet<int>(), TimeZoneInfo.Utc);
        RankingText.Rows(ranking.Maps, new HashSet<int>(), TimeZoneInfo.Utc);
    }
}
