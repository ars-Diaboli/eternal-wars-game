using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Generation;
using Godot;
using static EternalWars.Godot.UI.Editor.Template.TemplateEditorControls;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>A generated map in the preview, and what it was generated from.</summary>
internal sealed record PreviewedMap(MapTemplate Template, int Size, ulong Seed, EditorMap Map)
{
    /// <summary>" (attempt 2)" when the generator needed more than one attempt, else nothing.</summary>
    public static string Attempt(EditorMap map) => Attempt(map.Generation.Attempt);

    public static string Attempt(int attempt) => attempt == 0 ? "" : " " + Texts.Line("editor.generate.attempt", ("attempt", attempt));

    /// <summary>
    /// The advisory gaps the template's rules keep the map with (ADR-550) and how many changes the fairness repairs made (ADR-551), each as a
    /// sentence with a space before it; nothing when there are none.
    /// </summary>
    public static string Notes(EditorMap map) => GenerationNotes.Of(map);
}

/// <summary>
/// A generated map's fairness notes for the editor's status line (ADR-550, ADR-551): the advisory gaps the template's rules keep it with and how
/// many changes the repairs made, each a sentence with a space before it; nothing when there are none. Shared by the template preview and the
/// Generate tab.
/// </summary>
public static class GenerationNotes
{
    public static string Of(EditorMap map) =>
        (map.Generation.Advisories.Count == 0 ? "" : " " + Texts.Line("editor.generate.advisory", ("notes", string.Join(" ", map.Generation.Advisories)))) +
        (map.Generation.Repairs.Count == 0 ? "" : " " + Texts.Line("editor.generate.repairs", ("repairs", map.Generation.Repairs.Count)));
}

/// <summary>
/// What the workers (Generate's and the batch's) hand to the main thread, each action checking it is still wanted: drained each frame by
/// <see cref="TemplateViews"/> while one runs (worker threads calling into Godot at once is not safe).
/// </summary>
internal sealed class WorkerInbox(Node owner)
{
    private readonly ConcurrentQueue<Action> _arrived = new();

    /// <summary>From any thread: runs <paramref name="action"/> on the main thread at the next frame's drain.</summary>
    public void Post(Action action) => _arrived.Enqueue(action);

    /// <summary>From the main thread: the drain runs each frame from now on, until nothing more is awaited.</summary>
    public void Wake() => owner.SetProcess(true);

    /// <summary>Runs what arrived.</summary>
    public void Drain()
    {
        while (_arrived.TryDequeue(out var arrived))
        {
            arrived();
        }
    }
}

/// <summary>
/// The template editor's Graph, Preview and Seeds tabs (ADR-274): Generate makes the map off the main thread and shows it in the Preview tab,
/// "Open in map editor" edits it; the Seeds tab (<see cref="TemplateSeedsTab"/>) checks a batch of seeds.
/// </summary>
internal sealed partial class TemplateViews : TabContainer
{
    private const int GraphTab = 0;
    private const int PreviewTab = 1;
    private const int SeedsTab = 2;

    private readonly ZonePictureView _preview = new()
    {
        Name = "PreviewMap", ShowLabels = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill,
    };

    private readonly Label _previewInfo = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly OptionButton _previewLevel = new() { Visible = false };
    private readonly TemplateSeedsTab _seeds = new();

    /// <summary>
    /// The maps handed to the map editor: the editor's from then on, so opening one again generates a fresh copy. Weak, so a map closed in
    /// the editor is not kept alive by the panel.
    /// </summary>
    private readonly ConditionalWeakTable<EditorMap, object> _handedOver = [];

    private TemplateEditorSession _session = null!;
    private TemplateEditorHost _host = null!;
    private Func<(MapTemplate Template, int Size, ulong Seed)?> _request = null!;
    private Action<string> _say = null!;
    private WorkerInbox _inbox = null!;
    private Button _open = null!;

    /// <summary>The map in the preview, and what it was generated from.</summary>
    private PreviewedMap? _shown;

    /// <summary>The newest Generate: an older one finishing later is dropped.</summary>
    private int _generation;
    private CancellationTokenSource? _previewRun;

    public override void _ExitTree()
    {
        _generation++;
        CancelPreview();
    }

    private void CancelPreview()
    {
        _previewRun?.Cancel();
        _previewRun?.Dispose();
        _previewRun = null;
    }

    /// <summary>Generates whose result has not come back yet.</summary>
    private int _pending;

    public TemplateViews()
    {
        SizeFlagsVertical = SizeFlags.ExpandFill;
    }

    /// <summary>
    /// The tabs, <paramref name="graph"/> (the graph with its tools) the first; <paramref name="request"/> gives the template, size and seed to
    /// generate (null: not now, said why), <paramref name="say"/> takes what happened and <paramref name="showSeed"/> puts a batch map's seed
    /// in the top row.
    /// </summary>
    public void Bind(
        Control graph, TemplateEditorSession session, TemplateEditorHost host, Func<(MapTemplate Template, int Size, ulong Seed)?> request,
        Action<string> say, Action<ulong> showSeed)
    {
        (_session, _host, _request, _say) = (session, host, request, say);
        _inbox = new WorkerInbox(this);
        graph.Name = "Graph";
        AddChild(graph);

        var preview = new VBoxContainer { Name = "Preview" };
        AddChild(preview);
        var row = new HBoxContainer();
        preview.AddChild(row);
        _open = ToolButton(row, Texts.Line("template.views.open"), Texts.Line("template.views.open-tip"), OpenPreview);
        _open.Disabled = true;
        _previewLevel.AddItem(Texts.Line("template.views.surface"));
        _previewLevel.AddItem(Texts.Line("template.views.underground"));
        _previewLevel.ItemSelected += level => _preview.Show(_preview.Picture, (int)level);
        row.AddChild(_previewLevel);
        row.AddChild(_previewInfo);
        _previewInfo.Text = Texts.Key("template.views.preview-tip");
        preview.AddChild(_preview);

        AddChild(_seeds);
        _seeds.Bind(session, host, request, say, _inbox, showSeed, (template, size, seed) =>
        {
            Generate(template, size, seed);
            CurrentTab = PreviewTab;
        });

        SetTabTitle(GraphTab, Texts.Key("template.views.graph"));
        SetTabTitle(PreviewTab, Texts.Key("template.views.preview"));
        SetTabTitle(SeedsTab, Texts.Key("template.views.seeds"));
        this.WithTabIcon(GraphTab, UiIcon.Arrange);
        this.WithTabIcon(PreviewTab, UiIcon.Generate);
        this.WithTabIcon(SeedsTab, UiIcon.Generate);
    }

    public override void _Ready() => SetProcess(false);

    /// <summary>Runs what the workers handed over; idle once no Generate and no batch runs.</summary>
    public override void _Process(double delta)
    {
        _inbox.Drain();
        if (!_seeds.Running && _pending == 0)
        {
            SetProcess(false);
        }
    }

    /// <summary>The template changed: the preview and the batch say so.</summary>
    public void ShowStale()
    {
        ShowPreviewInfo();
        _seeds.ShowStale();
    }

    /// <summary>Generates the template off the main thread and shows the map in the Preview tab; a newer Generate replaces one still running.</summary>
    public void Generate()
    {
        if (_request() is not var (template, size, seed))
        {
            return;
        }

        Generate(template, size, seed);
    }

    private void Generate(MapTemplate template, int size, ulong seed)
    {
        CancelPreview();
        _previewRun = new CancellationTokenSource();
        var cancel = _previewRun.Token;
        var run = ++_generation;
        var content = _host.Content;
        _pending++;
        _inbox.Wake();
        _say(Texts.Line("template.views.generating", ("template", template.Name), ("size", $"{size}×{size}"), ("seed", seed)));
        Task.Run(() =>
        {
            // Nothing may escape the task: the message would say "Generating" for ever.
            EditorMap? map = null;
            ZonePicture? picture = null;
            string? failure = null;
            try
            {
                map = TemplateBatch.GeneratePreview(template, size, seed, content, cancel);
                cancel.ThrowIfCancellationRequested();
                picture = ZonePicture.Of(map);
            }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested)
            {
                // Still post completion to balance the pending count. Only the latest run may draw.
            }
            catch (Exception e)
            {
                failure = e is ArgumentException ? e.Message : Texts.Line("template.views.failed", ("error", e.Message));
            }

            _inbox.Post(() =>
            {
                _pending--;
                if (run == _generation)
                {
                    _previewRun?.Dispose();
                    _previewRun = null;
                    Generated(new PreviewedMap(template, size, seed, map!), picture, failure);
                }
            });
        });
    }

    private void Generated(PreviewedMap shown, ZonePicture? picture, string? failure)
    {
        if (failure is not null)
        {
            _say(failure);
            return;
        }

        ShowPreview(shown, picture!);
        if (CurrentTab != SeedsTab) // not away from a batch being watched
        {
            CurrentTab = PreviewTab;
        }

        var problems = shown.Map.Problems.Count == 0 ? "" : " " + Texts.Line("editor.generate.problems", ("problems", string.Join(" ", shown.Map.Problems)));
        _say(Texts.Line("template.views.generated", ("template", shown.Template.Name), ("size", $"{shown.Size}×{shown.Size}"), ("seed", shown.Seed),
            ("attempt", PreviewedMap.Attempt(shown.Map))) + problems + PreviewedMap.Notes(shown.Map));
    }

    private void ShowPreview(PreviewedMap shown, ZonePicture picture)
    {
        _shown = shown;
        _preview.Show(picture);
        _previewLevel.Visible = picture.Levels > 1;
        _previewLevel.Select(0);
        _open.Disabled = false;
        ShowPreviewInfo();
    }

    /// <summary>What the preview shows, and whether the template changed since.</summary>
    private void ShowPreviewInfo()
    {
        if (_shown is not { } shown)
        {
            return;
        }

        var issues = shown.Map.Issues.Count == 0 ? "" : ", " + Texts.Plural("template.views.issues", shown.Map.Issues.Count);
        var stale = ReferenceEquals(shown.Template, _session.Template) ? "" : " " + Texts.Line("template.views.stale");
        _previewInfo.Text = Texts.Line("template.views.shown", ("template", shown.Template.Name), ("size", $"{shown.Size}×{shown.Size}"),
            ("seed", shown.Seed)) + $"{PreviewedMap.Attempt(shown.Map)}{issues}.{stale}";
    }

    /// <summary>
    /// The previewed map in the map editor; one handed over already is generated again (the same seed makes the same map), off the main
    /// thread like Generate (ADR-540), with the button off until it is open.
    /// </summary>
    private void OpenPreview()
    {
        if (_shown is not { } shown)
        {
            return;
        }

        if (_handedOver.TryAdd(shown.Map, true))
        {
            _host.Open(shown.Template, shown.Size, shown.Seed, shown.Map);
            return;
        }

        var content = _host.Content;
        _open.Disabled = true;
        _pending++;
        _inbox.Wake();
        _say(Texts.Line("template.views.generating-again", ("template", shown.Template.Name), ("size", $"{shown.Size}×{shown.Size}"), ("seed", shown.Seed)));
        Task.Run(() =>
        {
            // Nothing may escape the task: the button would stay off for ever.
            EditorMap? map = null;
            string? failure = null;
            try
            {
                map = TemplateBatch.Generate(shown.Template, shown.Size, shown.Seed, content);
            }
            catch (Exception e)
            {
                failure = e is ArgumentException ? e.Message : Texts.Line("template.views.failed", ("error", e.Message));
            }

            _inbox.Post(() =>
            {
                _pending--;
                _open.Disabled = _shown is null;
                if (failure is not null)
                {
                    _say(failure);
                    return;
                }

                _host.Open(shown.Template, shown.Size, shown.Seed, map!);
            });
        });
    }
}
