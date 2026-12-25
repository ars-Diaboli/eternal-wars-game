using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Generation;
using Godot;

namespace EternalWars.Godot.UI.Editor.Tools;

/// <summary>
/// Scatters scenery under the brush (EDIT-6, ADR-252), chosen as the generator chooses it (<see cref="ScatterEditor"/>): the density,
/// the kinds and whether ways stay open are the tool's options. A stroke marks the tiles the brush goes over and scatters over all of them
/// when the button comes up, as one undo step: pieces of several tiles fit across the brush's dabs, and what is scattered depends on
/// the tiles alone, not on how the brush was dragged. A button scatters over the selected tiles.
/// </summary>
public sealed class ScatterTool(EditorToolContext context) : TileBrushTool(context)
{
    private readonly HashSet<MapPosition> _marked = [];
    private readonly HashSet<string> _kinds = [.. ScatterEditor.Kinds(context.Editor.Catalog)];
    private int _density = ScatterOptions.DefaultDensity;
    private bool _keepPathsOpen = true;
    private bool _marking;

    public override string Id => "scatter";

    public override string Name => Texts.Line("editor.tool.scatter");

    public override Key? Shortcut => Key.C;

    public override string ClickHint => Texts.Line("editor.scatter.hint");

    public override UiIcon? Icon => UiIcon.ToolScatter;

    protected override string StrokeDescription => Texts.Line("editor.scatter.scatter-scenery");

    private ScatterOptions Options => new(_density, _kinds, _keepPathsOpen);

    public override void BuildOptions(ToolOptions options)
    {
        var density = new SpinBox
        {
            MinValue = 1, MaxValue = 100, Value = _density, Format = "%d %%",
            TooltipText = Texts.Key("editor.scatter.density-tip"),
        };
        density.ValueChanged += v => _density = (int)v;
        options.Labelled(Texts.Line("editor.scatter.density"), density);
        var keep = new CheckBox
        {
            Text = Texts.Key("editor.scatter.keep-paths"), ButtonPressed = _keepPathsOpen,
            TooltipText = Texts.Key("editor.scatter.keep-paths-tip"),
        };
        keep.Toggled += on => _keepPathsOpen = on;
        options.Add(keep);
        BrushOptions(options);

        var boxes = new List<(string Kind, CheckBox Box)>();
        foreach (var kind in ScatterEditor.Kinds(Editor.Catalog))
        {
            var text = kind.Replace('-', ' ');
            var box = new CheckBox
            {
                Text = char.ToUpperInvariant(text[0]) + text[1..], ButtonPressed = _kinds.Contains(kind),
                TooltipText = Texts.Line("editor.scatter.kind-tip", ("kind", text)),
            };
            box.Toggled += on => _ = on ? _kinds.Add(kind) : _kinds.Remove(kind);
            options.Add(box);
            boxes.Add((kind, box));
        }

        var all = new Button { Text = Texts.Key("editor.scatter.all"), TooltipText = Texts.Key("editor.scatter.all-tip") };
        all.Pressed += () => boxes.ForEach(b => b.Box.ButtonPressed = true);
        options.Add(all);
        var none = new Button { Text = Texts.Key("editor.scatter.none"), TooltipText = Texts.Key("editor.scatter.none-tip") };
        none.Pressed += () => boxes.ForEach(b => b.Box.ButtonPressed = false);
        options.Add(none);

        var selection = new Button { Text = Texts.Key("editor.scatter.selection"), TooltipText = Texts.Key("editor.scatter.selection-tip") };
        selection.Pressed += () => Context.Say(
            Editor.Selection.Tiles.Count == 0
                ? Texts.Line("editor.scatter.select-first")
                : Said(ScatterEditor.ScatterSelection(Editor, Options)));
        options.Add(selection);
        options.Hint(
            Texts.Line("editor.scatter.help"));
    }

    public override void Release()
    {
        if (_marking)
        {
            _marking = false;
            Context.Say(Said(ScatterEditor.Scatter(Editor, _marked, Options))); // inside the stroke: its one undo step
            _marked.Clear();
            RefreshOutline();
        }

        base.Release();
    }

    public override void Cancel()
    {
        _marking = false; // dropped: nothing is scattered
        _marked.Clear();
        base.Cancel();
    }

    protected override void StartStroke(MapPosition tile)
    {
        _marked.Clear();
        _marking = true;
    }

    protected override void Paint(IEnumerable<MapPosition> tiles)
    {
        _marked.UnionWith(tiles); // the outline follows: the brush tool shows it again after every dab
    }

    /// <summary>While the button is held: every tile the stroke has marked, with the brush where it is now.</summary>
    protected override IEnumerable<MapPosition> Outline(MapPosition tile) => _marking ? _marked.Union(base.Outline(tile)) : base.Outline(tile);

    private static string Said(int placed) => placed == 0 ? Texts.Line("editor.scatter.nothing-fits") : Texts.Plural("editor.scatter.scattered", placed);
}
