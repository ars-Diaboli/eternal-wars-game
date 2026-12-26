using EternalWars.Core.Domain.Localisation;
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
    [
        Texts.Key("template.seeds.column-zone"), Texts.Key("template.seeds.column-obstacles"), Texts.Key("template.seeds.column-tiles"),
        Texts.Key("template.seeds.column-fillable"), Texts.Key("template.seeds.column-scenery"), Texts.Key("template.seeds.column-pieces"),
        Texts.Key("template.seeds.column-objects"), Texts.Key("template.seeds.column-per-100"), Texts.Key("template.seeds.column-obelisks"),
        Texts.Key("template.seeds.column-guards"), Texts.Key("template.seeds.column-per-100"), Texts.Key("template.seeds.column-walk"),
    ];

    /// <summary>What each density column's tooltip calls its number.</summary>
    private static readonly string[] DensityNames =
    [
        "", "", Texts.Key("template.seeds.column-tiles"), Texts.Key("template.seeds.fillable"), Texts.Key("template.seeds.scenery"),
        Texts.Key("template.seeds.pieces"), Texts.Key("template.seeds.column-objects"), Texts.Key("template.seeds.objects-per-100"),
        Texts.Key("template.seeds.column-obelisks"), Texts.Key("template.seeds.column-guards"), Texts.Key("template.seeds.guards-per-100"),
        Texts.Key("template.seeds.walk"),
    ];

    /// <summary>What each density column measures against its target (ADR-422); null for the columns without one.</summary>
    private static readonly DensityMeasure?[] DensityTargets =
    [
        null, null, null, null, DensityMeasure.Scenery, null, null, DensityMeasure.Objects, null, null, DensityMeasure.Guards, DensityMeasure.Walk,
    ];

    private readonly SpinBox _count = new()
    {
        MinValue = 1, MaxValue = TemplateBatch.MaxCount, Value = TemplateBatch.DefaultCount, TooltipText = Texts.Key("template.seeds.count-tip"),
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

    /// <summary>The key of the line that says how the last batch stopped early; null while it runs or when it ran to the end.</summary>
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
        top.AddChild(new Label { Text = Texts.Key("template.seeds.maps") });
        top.AddChild(_count);
        _runBatch = ToolButton(top, Texts.Line("template.seeds.run"), Texts.Line("template.seeds.run-tip"), GenerateMany);
        _cancelBatch = ToolButton(top, Texts.Line("common.cancel"), Texts.Line("template.seeds.cancel-tip"), () => _batch?.Cancel());
        _cancelBatch.Disabled = true;
        AddChild(_batchInfo);
        _batchInfo.Text = Texts.Key("template.seeds.tip");
        AddChild(_density);
        for (var column = 0; column < DensityColumns.Length; column++)
        {
            _density.SetColumnTitle(column, DensityColumns[column]);
            _density.SetColumnExpand(column, column == 0);
            _density.SetColumnCustomMinimumWidth(column, column == 0 ? 120 : 64);
        }

        _density.SetColumnTitleTooltipText(3, Texts.Line("template.seeds.fillable-tip"));
        _density.SetColumnTitleTooltipText(4, Texts.Line("template.seeds.scenery-tip"));
        _density.SetColumnTitleTooltipText(6, Texts.Line("template.seeds.objects-tip"));
        _density.SetColumnTitleTooltipText(7, Texts.Line("template.seeds.objects-per-100-tip"));
        _density.SetColumnTitleTooltipText(10, Texts.Line("template.seeds.guards-per-100-tip"));
        _density.SetColumnTitleTooltipText(11, Texts.Line("template.seeds.walk-tip"));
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
        _batchStopped = task.IsCanceled ? Texts.Key("template.seeds.cancelled-after") : task.IsFaulted ? Texts.Key("template.seeds.failed-after") : null;
        _runBatch.Disabled = false;
        _cancelBatch.Disabled = true;
        if (task.IsFaulted && task.Exception?.InnerException is { } error and not OperationCanceledException)
        {
            _say(error is ArgumentException ? error.Message : Texts.Line("template.seeds.failed", ("error", error.Message)));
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
        var state = _batch is not null ? Texts.Line("template.seeds.checked", ("maps", summary.Maps), ("count", count))
            : _batchStopped is { } stopped ? Texts.Line(stopped, ("maps", summary.Maps), ("count", count))
            : Texts.Plural("template.seeds.all-maps", count);
        var stale = ReferenceEquals(template, _session.Template) ? "" : " " + Texts.Line("template.seeds.stale");
        var mended = summary.Repaired == 0 ? "" : " " + Texts.Line("template.seeds.repaired", ("maps", summary.Repaired));
        var advised = summary.Advised == 0 ? "" : " " + Texts.Line("template.seeds.advised", ("maps", summary.Advised));
        var rules = template.Fairness.Describe() is { Length: > 0 } loose ? $" {loose}" : "";
        var lines = new List<string> { Texts.Line("template.seeds.summary", ("template", template.Name), ("size", $"{size}×{size}"), ("state", state),
            ("passed", summary.Passed)) + mended + advised + rules + stale };
        if (summary.Maps > 0)
        {
            lines.Add(Texts.Line("template.seeds.attempts", ("attempts", Range(summary.Attempts, ""))) + " " +
                string.Join(", ", summary.Imbalance.Select(m => $"{MeasureName(m.Key)} {(template.Fairness.Of(m.Key) == FairnessRule.Off ? Texts.Line("template.seeds.off") : Range(m.Value, "%"))}")) + ".");
            lines.Add(misses.Count == 0 ? Texts.Line("template.seeds.on-target") : Texts.Line("template.seeds.off-target", ("zones", string.Join("; ", misses))));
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
        var obstacles = whole ? "" : template.Zone(zone.Zone)?.Obstacles.NameInSentence() ?? "";
        string[] cells =
        [
            zone.Zone, obstacles, $"{zone.Tiles.Mean:0}", $"{zone.FillableShare.Mean:0}%", Texts.Number(zone.SceneryShare.Mean, "0.0") + "%", $"{zone.SceneryPieces.Mean:0}",
            Texts.Number(zone.Objects.Mean, "0.#"), Texts.Number(zone.ObjectsPer100.Mean, "0.00"),
            Texts.Number(zone.Obelisks.Mean, "0.#"), Texts.Number(zone.Guards.Mean, "0.#"), Texts.Number(zone.GuardsPer100.Mean, "0.00"),
            zone.WalkMaps == 0 ? "-" : Texts.Number(zone.MeanWalk.Mean, "0.0"),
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
            var target = whole || DensityTargets[column] is not { } measure || template.Zone(zone.Zone) is not { } templateZone
                ? null : DensityTarget.For(templateZone, measure);
            row.SetTooltipText(column, Texts.Line("template.seeds.spread", ("measure", Texts.Line(DensityNames[column])), ("maps", Texts.Plural("template.seeds.all-maps", maps)),
                ("low", Texts.Number(spread.Min, "0.##")), ("mean", Texts.Number(spread.Mean, "0.##")), ("high", Texts.Number(spread.Max, "0.##"))) +
                (target is { } range ? "\n" + Texts.Line("template.seeds.target", ("range", range)) : ""));
            if (!whole && misses.Any(m => m.Zone == zone.Zone && m.Measure == DensityTargets[column]))
            {
                row.SetCustomColor(column, UiTheme.IssueWarning);
            }
        }
    }


    private static string Range(Spread spread, string unit) =>
        $"{spread.Min:0}{unit} / {Texts.Number(spread.Mean, "0.#")}{unit} / {spread.Max:0}{unit}";

    private static string MeasureName(FairnessMeasure measure) => measure switch
    {
        FairnessMeasure.MineDistance => Texts.Line("template.seeds.mine-distance"),
        FairnessMeasure.TreasureValue => Texts.Line("template.seeds.treasure"),
        _ => Texts.Line("template.seeds.monsters"),
    };

    /// <summary>A seed's thumbnail and numbers; pressed, the map goes to the preview and its seed to the top row.</summary>
    private Button Card(SeedReport map, ZonePicture thumbnail)
    {
        var card = new Button
        {
            CustomMinimumSize = UiSizes.Size(168, 266),
            ClipContents = true,
            TooltipText = (map.Passed ? Texts.Line("template.seeds.seed-passed", ("seed", map.Seed))
                : Texts.Line("template.seeds.seed", ("seed", map.Seed)) + ":\n" + string.Join("\n", map.Failures))
                + string.Concat(map.Advisories.Select(a => "\n" + Texts.Line("template.seeds.advisory",
                    ("note", a)))) + string.Concat(map.Repairs.Select(r => "\n" + Texts.Line("template.seeds.repair", ("repair", r)))),
        };
        var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        rows.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 4);
        card.AddChild(rows);
        var picture = new ZonePictureView { CustomMinimumSize = UiSizes.Square(160), Resolution = 160, MouseFilter = MouseFilterEnum.Ignore };
        rows.AddChild(picture);
        picture.ShowThumbnail(thumbnail);
        var verdict = !map.Passed ? Texts.Plural("template.seeds.failures", map.Failures.Count)
            : map.Advisories.Count > 0 ? Texts.Plural("template.seeds.ok-advisory", map.Advisories.Count)
            : map.Repairs.Count > 0 ? Texts.Line("template.seeds.ok-repaired") : Texts.Line("template.seeds.ok");
        var fairness = _batchOf?.Template.Fairness ?? new TemplateFairness();
        var density = MapDensity.Total(map.Density);
        card.TooltipText += "\n" + Texts.Line("template.seeds.density", ("scenery", Texts.Number(density.SceneryShare, "0.0")),
            ("objects", Texts.Number(density.ObjectsPer100, "0.00")), ("guards", Texts.Number(density.GuardsPer100, "0.00")));
        var text = new Label
        {
            Text = Texts.Line("template.seeds.seed", ("seed", map.Seed)) + $"\n{verdict}{PreviewedMap.Attempt(map.Attempt)}\n" +
                string.Join("  ", Enum.GetValues<FairnessMeasure>().Select(m =>
                    $"{MeasureName(m)[0..1].ToUpperInvariant()} {(fairness.Of(m) == FairnessRule.Off ? Texts.Line("template.seeds.off") : $"{map.Imbalance(m):0}%")}")) +
                "\n" + Texts.Line("template.seeds.density-short", ("scenery", Texts.Number(density.SceneryShare, "0.0")),
                    ("objects", Texts.Number(density.ObjectsPer100, "0.00")), ("guards", Texts.Number(density.GuardsPer100, "0.00"))),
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
