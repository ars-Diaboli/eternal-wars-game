using System.Globalization;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Game;
using EternalWars.Tools.Maps;

// dotnet run --project tools/EternalWars.Tools.Maps -- <command>
//   compose <map key | all> [--out <folder>] [--pictures <folder>]   composes maps from their recipes and reports on them; writes the map files
//                                                                    (only those without problems) and an overview of each (PNG)
//   lots <map key | all> [count]                                     stocks each map that many ways and names the lots whose starts are most alike
//   report <map file>... [--pictures <folder>]                       the same report on map files, whoever made them
//   views <folder of map files> <out folder> <view>...               copies of maps without their opening messages and each view on a free tile,
//                                                                    for map-pictures.ps1; a view is <file name>:x,y[,level][:wheel steps out]

// The recipes' seeds are hashes of texts with numbers in them, so these are written the same way on every computer.
CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
var options = new Dictionary<string, string>();
var words = new List<string>();
for (var i = 0; i < args.Length; i++)
{
    if (args[i].StartsWith("--", StringComparison.Ordinal) && i + 1 < args.Length)
    {
        options[args[i]] = args[++i];
    }
    else
    {
        words.Add(args[i]);
    }
}

switch (words)
{
    case ["compose", _, ..] when Named(words.Skip(1)) is { Count: > 0 } maps:
        return Compose(maps);
    case ["lots", _, ..] when Named(words.Skip(1)) is { Count: > 0 } maps:
        Lots(maps, words.Select(w => int.TryParse(w, CultureInfo.InvariantCulture, out var n) ? n : 0).Max() is > 0 and var count ? count : 24);
        return 0;
    case ["report", _, ..]:
        return Report(words[1..]);
    case ["views", var folder, var copies, _, ..]:
        Views.Prepare(folder, copies, words[3..]).ForEach(Console.WriteLine);
        return 0;
    default:
        Console.Error.WriteLine($"Usage: compose <map key | all> [--out <folder>] [--pictures <folder>] | lots <map key | all> [count] | report <map file>... [--pictures <folder>] | views <folder> <out folder> <view>...{Environment.NewLine}Map keys: {string.Join(", ", Atlas.Maps.Select(m => m.Key))}");
        return 2;
}

static List<ShippedMap> Named(IEnumerable<string> keys) => Atlas.Maps.Where(m => keys.Contains("all") || keys.Contains(m.Key)).ToList();

int Compose(List<ShippedMap> maps)
{
    var wrong = 0;
    Parallel.ForEach(maps, map =>
    {
        var composer = map.Recipe();
        composer.Lot = map.Lot;
        var state = composer.Compose();
        var problems = Tell(map.Key, state, composer.Problems);
        Interlocked.Add(ref wrong, problems);
        if (options.TryGetValue("--out", out var folder) && problems == 0)
        {
            Directory.CreateDirectory(folder);
            MapSerializer.Save(MapConverter.ToDocument(state), Path.Combine(folder, map.Key + MapSerializer.FileExtension));
        }
    });
    return wrong == 0 ? 0 : 1;
}

static void Lots(List<ShippedMap> maps, int count)
{
    foreach (var map in maps)
    {
        // The scenery takes half the time and changes the ways only a little, so only the better half is compared with it.
        var better = Uneven(Enumerable.Range(0, count), bare: true).Take((count + 1) / 2).Select(t => t.Lot);
        Console.WriteLine($"{map.Key}: now {map.Lot}, best {string.Join(", ", Uneven(better, bare: false).Take(5).Select(t => $"{t.Lot} ({t.Uneven:0.00})"))}");

        List<(int Lot, double Uneven)> Uneven(IEnumerable<int> tried, bool bare) => [.. tried.ToList().AsParallel().Select(lot =>
        {
            var composer = map.Recipe();
            composer.Lot = lot;
            var state = composer.Compose(bare, compareLots: true);
            return (Lot: lot, Uneven: MapNumbers.Uneven(state) + (100 * composer.Problems.Count));
        }).OrderBy(t => t.Uneven).ThenBy(t => t.Lot)];
    }
}

int Report(List<string> files)
{
    var wrong = 0;
    Parallel.ForEach(files, file =>
        Interlocked.Add(ref wrong, Tell(Path.GetFileName(file).Replace(MapSerializer.FileExtension, string.Empty, StringComparison.Ordinal), MapConverter.ToGameState(MapSerializer.Load(file)), [])));
    return wrong == 0 ? 0 : 1;
}

// The report on a map, and its overview when --pictures asks for one; how many problems it has.
int Tell(string key, GameState state, IEnumerable<string> found)
{
    var problems = found.ToList();
    var report = MapNumbers.Of(state, problems);
    if (options.TryGetValue("--pictures", out var folder))
    {
        Directory.CreateDirectory(folder);
        Overview.Write(state, Path.Combine(folder, key + ".png"));
    }

    Console.WriteLine($"== {key}{Environment.NewLine}{report}");
    return problems.Count;
}
