using EternalWars.Core.Generation;
using Godot;
using static EternalWars.Godot.UI.Editor.Template.TemplateEditorControls;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>
/// The template editor's Seeds tab, Generate many (ADR-274): a batch of seeds checked off the main thread, as a gallery of thumbnails with
/// each seed's numbers and their spread, and a table of how full each zone is (<see cref="MapDensity"/>) over the maps, a mean off its zone's
/// density target (ADR-422) in the warning colour. A thumbnail pressed shows its map in the preview.
/// </summary>
internal sealed partial class TemplateSeedsTab : VBoxContainer
{
    /// <summary>The density columns: the zone, its obstacle setting, then the measures' means over the batch (smallest and largest in the tooltip).</summary>
    private static readonly string[] DensityColumns =
        ["Zone", "Obstacles", "Tiles", "Fillable", "Scenery", "Pieces", "Objects", "Per 100", "Obelisks", "Guards", "Per 100", "Walk"];

    /// <summary>What each density column's tooltip calls its number.</summary>
    private static readonly string[] DensityNames =
        ["", "", "Tiles", "Fillable ground (%)", "Scenery (% of the fillable)", "Scenery pieces", "Objects", "Objects per 100 tiles", "Obelisks",
         "Guards", "Guards per 100 tiles", "Mean walk"];

    private readonly SpinBox _count = new()
    {
        MinValue = 1, MaxValue = TemplateBatch.MaxCount, Value = TemplateBatch.DefaultCount, TooltipText = "How many seeds, from the seed in the top row up",
    };

    private readonly Label _batchInfo = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Tree _density = new()
    {
        Name = "Density", HideRoot = true, ColumnTitlesVisible = true, Columns = DensityColumns.Length, Visible = false,
        CustomMinimumSize = UiSizes.Height(150), SizeFlagsHorizontal = SizeFlags.ExpandFill,
    };

    private readonly HFlowContainer _gallery = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly List<SeedReport> _batchMaps = [];
    private TemplateEditorSession _session = null!;
    private TemplateEditorHost _host = null!;
    private Func<(MapTemplate Template, int Size, ulong Seed)?> _request = null!;
    private Action<string> _say = null!;
    private WorkerInbox _inbox = null!;
    private Action<ulong> _showSeed = null!;
    private Action<MapTemplate, int, ulong> _preview = null!;
    private Button _runBatch = null!;
    private Button _cancelBatch = null!;
    private CancellationTokenSource? _batch;
    private (MapTemplate Template, int Size, ulong First, int Count)? _batchOf;

    /// <summary>How the last batch stopped early ("Cancelled", "Failed"); null while it runs or when it ran to the end.</summary>
    private string? _batchStopped;

    /// <summary>Whether the numbers shown say the template changed since the batch; null before any are shown.</summary>
    private bool? _shownStale;

    public TemplateSeedsTab()
    {
        Name = "Seeds";
    }

    /// <summary>Whether a batch runs.</summary>
    public bool Running => _batch is not null;

    /// <summary>
    /// Builds the tab: <paramref name="request"/> gives the template, size and first seed; the workers' results come through
    /// <paramref name="inbox"/>; a pressed thumbnail's seed goes to <paramref name="showSeed"/> and its map to <paramref name="preview"/>.
    /// </summary>
    public void Bind(
        TemplateEditorSession session, TemplateEditorHost host, Func<(MapTemplate Template, int Size, ulong Seed)?> request, Action<string> say,
        WorkerInbox inbox, Action<ulong> showSeed, Action<MapTemplate, int, ulong> preview)
    {
        (_session, _host, _request, _say, _inbox, _showSeed, _preview) = (session, host, request, say, inbox, showSeed, preview);
        var top = new HBoxContainer();
        AddChild(top);
        top.AddChild(new Label { Text = "Maps" });
        top.AddChild(_count);
        _runBatch = ToolButton(top, "Generate many", "Generate and check that many seeds from the top row's, at its size", GenerateMany);
        _cancelBatch = ToolButton(top, "Cancel", "Stop the batch; the maps checked stay", () => _batch?.Cancel());
        _cancelBatch.Disabled = true;
        AddChild(_batchInfo);
        _batchInfo.Text = "Generate many checks the template for many seeds, as sim maps does: problems, the same map twice, starts reachable, and how fair the starts are.";
        AddChild(_density);
        for (var column = 0; column < DensityColumns.Length; column++)
        {
            _density.SetColumnTitle(column, DensityColumns[column]);
            _density.SetColumnExpand(column, column == 0);
            _density.SetColumnCustomMinimumWidth(column, column == 0 ? 120 : 64);
        }

        _density.SetColumnTitleTooltipText(3, "The ground scenery may stand on (not under another object, a guard or a road), in percent of the zone's tiles");
        _density.SetColumnTitleTooltipText(4, "The fillable ground under scenery, in percent of it");
        _density.SetColumnTitleTooltipText(6, "Objects other than scenery, guards and obelisks");
        _density.SetColumnTitleTooltipText(7, "Objects per 100 tiles of the zone");
        _density.SetColumnTitleTooltipText(10, "Guards per 100 tiles of the zone");
        _density.SetColumnTitleTooltipText(11, "The mean walk in tiles from an open tile to the nearest object");
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill }.KeepBarRoom();
        AddChild(scroll);
        scroll.AddChild(_gallery);
    }

    /// <summary>The panel is freed: its batch stops (it leaves the tree each time a map opens, and the batch runs on then).</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationPredelete)
        {
            _batch?.Cancel();
        }
    }

    /// <summary>Starts a batch of seeds from the top row's, at its size.</summary>
    private void GenerateMany()
    {
        if (_request() is not var (template, size, seed))
        {
            return;
        }

        var cancel = _batch = new CancellationTokenSource();
        var count = (int)_count.Value;
        _batchOf = (template, size, seed, count);
        _batchStopped = null;
        _batchMaps.Clear();
        foreach (var card in _gallery.GetChildren())
        {
            _gallery.RemoveChild(card); // out now: the new cards are placed by index
            card.QueueFree();
        }

        _runBatch.Disabled = true;
        _cancelBatch.Disabled = false;
        ShowBatchInfo();
        void Later(Action action) => _inbox.Post(() =>
        {
            if (_batch == cancel)
            {
                action();
            }
        });
        _inbox.Wake();

        var run = TemplateBatch.SelectAsync(template, size, seed, count, _host.Content, parallel: null, select: map =>
        {
            var picture = ZonePicture.Of(map.Map); // off the main thread, like the map
            var report = map.Report();
            Later(() => Checked(report, picture));
            return report;
        }, cancel: cancel.Token);
        run.ContinueWith(task => Later(() => BatchEnded(task)), TaskScheduler.Default);
    }

    private void Checked(SeedReport map, ZonePicture picture)
    {
        // In seed order, which counts up from the first seed and may wrap past the largest.
        var first = _batchOf!.Value.First;
        var index = _batchMaps.Count(m => unchecked(m.Seed - first) < unchecked(map.Seed - first));
        _batchMaps.Insert(index, map);
        var card = Card(map, picture);
        _gallery.AddChild(card);
        _gallery.MoveChild(card, index);
        ShowBatchInfo();
    }

    private void BatchEnded(Task<IReadOnlyList<SeedReport>> task)
    {
        _batch?.Dispose();
        _batch = null;
        _batchStopped = task.IsCanceled ? "Cancelled" : task.IsFaulted ? "Failed" : null;
        _runBatch.Disabled = false;
        _cancelBatch.Disabled = true;
        if (task.IsFaulted && task.Exception?.InnerException is { } error and not OperationCanceledException)
        {
            _say(error is ArgumentException ? error.Message : $"The batch failed: {error.Message}");
        }

        ShowBatchInfo();
    }

    /// <summary>
    /// The template changed: the numbers say so when they did not yet. A drag changes the template at every step of the pointer (one undo
    /// step for the whole drag), and the batch's numbers stay what they were, so they are not worked out again for it (ADR-540).
    /// </summary>
    public void ShowStale()
    {
        if (_batchOf is var (template, _, _, _) && !ReferenceEquals(template, _session.Template) != _shownStale)
        {
            ShowBatchInfo();
        }
    }

    /// <summary>The batch's numbers so far: how many passed, and the spread of the attempts and of each measure's imbalance.</summary>
    public void ShowBatchInfo()
    {
        if (_batchOf is not var (template, size, _, count))
        {
            return;
        }

        _shownStale = !ReferenceEquals(template, _session.Template);

        var summary = TemplateBatch.Summarize(_batchMaps);
        var misses = ShowDensity(template, summary.Density);
        var state = _batch is not null ? $"{summary.Maps} of {count} maps checked"
            : _batchStopped is { } stopped ? $"{stopped} after {summary.Maps} of {count} maps"
            : $"{count} maps";
        var stale = ReferenceEquals(template, _session.Template) ? "" : " The template changed since: Generate many again.";
        var mended = summary.Repaired == 0 ? "" : $" {summary.Repaired} repaired.";
        var advised = summary.Advised == 0 ? "" : $" {summary.Advised} with advisory notes.";
        var rules = template.Fairness.Describe() is { Length: > 0 } loose ? $" {loose}" : "";
        var lines = new List<string> { $"{template.Name} {size}×{size}: {state}, {summary.Passed} passed.{mended}{advised}{rules}{stale}" };
        if (summary.Maps > 0)
        {
            lines.Add($"Attempts {Range(summary.Attempts, "")}. How far apart the starts are (smallest, mean, largest over the maps): " +
                string.Join(", ", summary.Imbalance.Select(m => $"{MeasureName(m.Key)} {(template.Fairness.Of(m.Key) == FairnessRule.Off ? "off" : Range(m.Value, "%"))}")) + ".");
            lines.Add(misses.Count == 0 ? "Every zone is on the density target." : $"Off the density target: {string.Join("; ", misses)}.");
        }

        _batchInfo.Text = string.Join("\n", lines);
    }

    /// <summary>
    /// Each zone's density, and the whole map's last, as means over the batch's maps; hidden before the first map. A mean off the zone's
    /// density target (ADR-422) is drawn in the warning colour, and each measured cell's tooltip names its target. Returns the misses.
    /// </summary>
    private IReadOnlyList<DensityMiss> ShowDensity(MapTemplate template, IReadOnlyList<ZoneDensitySpread> zones)
    {
        var misses = DensityTarget.Check(template, zones);
        _density.Clear();
        _density.Visible = zones.Count > 0;
        var root = _density.CreateItem();
        for (var index = 0; index < zones.Count; index++)
        {
            ShowDensityRow(template, zones[index], whole: index == zones.Count - 1, misses, _density.CreateItem(root)); // the whole map last
        }

        return misses;
    }

    /// <summary>A zone's row of the density table, or the whole map's (<paramref name="whole"/>).</summary>
    private static void ShowDensityRow(MapTemplate template, ZoneDensitySpread zone, bool whole, IReadOnlyList<DensityMiss> misses, TreeItem row)
    {
        var obstacles = whole ? "" : template.Zone(zone.Zone)?.Obstacles.ToString().ToLowerInvariant() ?? "";
        string[] cells =
        [
            zone.Zone, obstacles, $"{zone.Tiles.Mean:0}", $"{zone.FillableShare.Mean:0}%", $"{zone.SceneryShare.Mean:0.0}%", $"{zone.SceneryPieces.Mean:0}",
            $"{zone.Objects.Mean:0.#}", $"{zone.ObjectsPer100.Mean:0.00}", $"{zone.Obelisks.Mean:0.#}", $"{zone.Guards.Mean:0.#}", $"{zone.GuardsPer100.Mean:0.00}",
            zone.WalkMaps == 0 ? "-" : $"{zone.MeanWalk.Mean:0.0}",
        ];
        Spread?[] spreads =
        [
            null, null, zone.Tiles, zone.FillableShare, zone.SceneryShare, zone.SceneryPieces, zone.Objects, zone.ObjectsPer100, zone.Obelisks, zone.Guards,
            zone.GuardsPer100, zone.WalkMaps == 0 ? null : zone.MeanWalk,
        ];
        for (var column = 0; column < cells.Length; column++)
        {
            row.SetText(column, cells[column]);
            if (spreads[column] is not { } spread)
            {
                continue;
            }

            row.SetTextAlignment(column, HorizontalAlignment.Right);
            var maps = column == DensityColumns.Length - 1 ? zone.WalkMaps : zone.Maps;
            var target = whole || TargetMeasure(column) is not { } measure || template.Zone(zone.Zone) is not { } templateZone
                ? null : DensityTarget.For(templateZone, measure);
            row.SetTooltipText(column, $"{DensityNames[column]} over {maps} maps (smallest / mean / largest): {spread.Min:0.##} / {spread.Mean:0.##} / {spread.Max:0.##}" +
                (target is { } range ? $"\nTarget: {range}" : ""));
            if (!whole && misses.Any(m => m.Zone == zone.Zone && m.Measure == TargetMeasure(column)))
            {
                row.SetCustomColor(column, UiTheme.IssueWarning);
            }
        }
    }

    /// <summary>The target measure a density column shows, if it has one.</summary>
    private static DensityMeasure? TargetMeasure(int column) => DensityColumns[column] switch
    {
        "Scenery" => DensityMeasure.Scenery,
        "Walk" => DensityMeasure.Walk,
        "Per 100" => column == Array.IndexOf(DensityColumns, "Objects") + 1 ? DensityMeasure.Objects : DensityMeasure.Guards,
        _ => null,
    };

    private static string Range(Spread spread, string unit) =>
        $"{spread.Min:0}{unit} / {spread.Mean:0.#}{unit} / {spread.Max:0}{unit}";

    private static string MeasureName(FairnessMeasure measure) => measure switch
    {
        FairnessMeasure.MineDistance => "mine distance",
        FairnessMeasure.TreasureValue => "treasure",
        _ => "guards",
    };

    /// <summary>A seed's thumbnail and numbers; pressed, the map goes to the preview and its seed to the top row.</summary>
    private Button Card(SeedReport map, ZonePicture thumbnail)
    {
        var card = new Button
        {
            CustomMinimumSize = UiSizes.Size(168, 266),
            ClipContents = true,
            TooltipText = (map.Passed ? $"Seed {map.Seed}: every check passed" : $"Seed {map.Seed}:\n{string.Join("\n", map.Failures)}")
                + string.Concat(map.Advisories.Select(a => $"\nadvisory (kept): {a}")) + string.Concat(map.Repairs.Select(r => $"\nrepaired: {r}")),
        };
        var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        rows.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 4);
        card.AddChild(rows);
        var picture = new ZonePictureView { CustomMinimumSize = UiSizes.Square(160), Resolution = 160, MouseFilter = MouseFilterEnum.Ignore };
        rows.AddChild(picture);
        picture.ShowThumbnail(thumbnail);
        var verdict = !map.Passed ? map.Failures.Count == 1 ? "1 failure" : $"{map.Failures.Count} failures"
            : map.Advisories.Count > 0 ? $"ok, {map.Advisories.Count} advisory" : map.Repairs.Count > 0 ? "ok, repaired" : "ok";
        var fairness = _batchOf?.Template.Fairness ?? new TemplateFairness();
        var density = MapDensity.Total(map.Density);
        card.TooltipText += $"\nScenery {density.SceneryShare:0.0}% of the fillable ground, {density.ObjectsPer100:0.00} objects and {density.GuardsPer100:0.00} guards per 100 tiles";
        var text = new Label
        {
            Text = $"Seed {map.Seed}\n{verdict}{PreviewedMap.Attempt(map.Attempt)}\n" +
                string.Join("  ", Enum.GetValues<FairnessMeasure>().Select(m =>
                    $"{MeasureName(m)[0..1].ToUpperInvariant()} {(fairness.Of(m) == FairnessRule.Off ? "off" : $"{map.Imbalance(m):0}%")}")) +
                $"\nS {density.SceneryShare:0.0}%  O {density.ObjectsPer100:0.00}  G {density.GuardsPer100:0.00}",
            MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
            ClipText = true,
        };
        text.AddThemeFontSizeOverride("font_size", UiFonts.SmallSize);
        if (!map.Passed)
        {
            text.AddThemeColorOverride("font_color", UiTheme.IssueError);
        }
        else if (map.Advisories.Count > 0)
        {
            text.AddThemeColorOverride("font_color", UiTheme.IssueWarning);
        }

        rows.AddChild(text);
        card.Pressed += () =>
        {
            _showSeed(map.Seed);
            if (_batchOf is var (template, size, _, _))
            {
                _preview(template, size, map.Seed);
            }
        };
        return card;
    }
}
