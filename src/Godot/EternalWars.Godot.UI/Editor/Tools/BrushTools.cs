using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Editor.Tools;

/// <summary>Paints a terrain; with Fill on, a click gives it to the whole joined area of the terrain clicked.</summary>
public sealed class TerrainTool(EditorToolContext context) : TileBrushTool(context)
{
    private TerrainType _terrain = TerrainType.Grass;
    private bool _fill;

    public override string Id => "terrain";

    public override string Name => Texts.Line("editor.tool.terrain");

    public override string ClickHint => _fill ? Texts.Line("editor.brush.fill-hint", ("terrain", _terrain))
        : Texts.Line("editor.brush.terrain-hint", ("terrain", _terrain));

    public override UiIcon? Icon => UiIcon.ToolTerrain;

    public override Key? Shortcut => Key.T;

    protected override string StrokeDescription => Texts.Line("editor.brush.paint-terrain", ("terrain", _terrain));

    public override void BuildOptions(ToolOptions options)
    {
        // Swatches in the map's colours, not names: the terrains by name take seven rows of the panel and leave the object browser under
        // them three, so a newcomer never sees its Towns. A swatch's name is its tooltip, and the picked one's stands after them.
        var group = new ButtonGroup();
        var picked = new Label { Text = _terrain.Name() };
        foreach (var terrain in Enum.GetValues<TerrainType>())
        {
            var name = terrain.Name();
            var swatch = new Button
            {
                ToggleMode = true, ButtonGroup = group, ButtonPressed = terrain == _terrain, TooltipText = name,
                CustomMinimumSize = UiSizes.Square(UiSizes.TerrainSwatch), FocusMode = Control.FocusModeEnum.None,
            };
            swatch.SetMeta(AutoInput.LabelMeta, name); // what scripts call it (click:@Dirt)
            var colour = Palette.ForTerrain(terrain);
            swatch.AddThemeStyleboxOverride("normal", UiTheme.Box(colour, UiTheme.BorderDim, 0));
            swatch.AddThemeStyleboxOverride("hover", UiTheme.Box(colour.Lightened(0.2f), UiTheme.Border, 0));
            swatch.AddThemeStyleboxOverride("pressed", UiTheme.Box(colour, UiTheme.BorderBright, 0, borderWidth: 3));
            swatch.AddThemeStyleboxOverride("hover_pressed", UiTheme.Box(colour.Lightened(0.2f), UiTheme.BorderBright, 0, borderWidth: 3));
            swatch.Pressed += () =>
            {
                _terrain = terrain;
                picked.Text = name;
            };
            options.Add(swatch);
        }

        options.Add(picked);
        BrushOptions(options);
        var fill = new CheckBox
        {
            Text = Texts.Key("editor.brush.fill"), Icon = UiIcons.Get(UiIcon.ToolFill), ButtonPressed = _fill,
            TooltipText = Texts.Key("editor.brush.fill-tip"),
        };
        fill.Toggled += on =>
        {
            _fill = on;
            RefreshOutline();
        };
        options.Add(fill);
        AutoHeight(options);
    }

    public override void Press(MapPosition tile)
    {
        if (_fill)
        {
            Context.Say(Texts.Plural("editor.brush.filled", Editor.Terrain.Fill(tile, _terrain), ("terrain", _terrain)));
        }
        else
        {
            base.Press(tile);
        }
    }

    protected override IEnumerable<MapPosition> Outline(MapPosition tile) => _fill ? [tile] : base.Outline(tile);

    protected override void Paint(IEnumerable<MapPosition> tiles) => Editor.Terrain.Paint(tiles, _terrain);
}

/// <summary>Paints a road.</summary>
public sealed class RoadTool(EditorToolContext context) : TileBrushTool(context)
{
    private RoadType _road = RoadType.Dirt;

    public override string Id => "road";

    public override string Name => Texts.Line("editor.tool.road");

    public override Key? Shortcut => Key.R;

    public override string ClickHint => Texts.Line("editor.brush.road-hint");

    public override UiIcon? Icon => UiIcon.ToolRoad;

    protected override string StrokeDescription => Texts.Line("editor.brush.paint-road");

    public override void BuildOptions(ToolOptions options)
    {
        options.Choice(Texts.Line("editor.brush.road"), Enum.GetValues<RoadType>().Select(r => (r.Name(), r)), _road, r => _road = r);
        BrushOptions(options);
    }

    protected override void Paint(IEnumerable<MapPosition> tiles) => Editor.Terrain.PaintRoad(tiles, _road);
}

/// <summary>Paints a river of one kind (ADR-079).</summary>
public sealed class RiverTool(EditorToolContext context) : TileBrushTool(context)
{
    private RiverType _river = RiverType.Clear;

    public override string Id => "river";

    public override string Name => Texts.Line("editor.tool.river");

    public override Key? Shortcut => Key.I;

    public override string ClickHint => Texts.Line("editor.brush.river-hint");

    public override UiIcon? Icon => UiIcon.ToolRiver;

    protected override string StrokeDescription => Texts.Line("editor.brush.paint-river");

    public override void BuildOptions(ToolOptions options)
    {
        options.Choice(Texts.Line("editor.brush.river"), Enum.GetValues<RiverType>().Select(r => (r.Name(), r)), _river, r => _river = r);
        BrushOptions(options);
    }

    protected override void Paint(IEnumerable<MapPosition> tiles) => Editor.Terrain.PaintRiver(tiles, _river);
}

/// <summary>Paints a player's start zone, or erases zones (MP-4, ADR-197).</summary>
public sealed class StartZoneTool(EditorToolContext context) : TileBrushTool(context)
{
    /// <summary>Whose zone is painted; null erases.</summary>
    private PlayerId? _zone = context.Editor.Scenario.Players[0].Id;

    public override string Id => "startzone";

    public override string Name => Texts.Line("editor.tool.startzone");

    public override Key? Shortcut => Key.Z;

    public override string ClickHint => _zone is null
        ? Texts.Line("editor.brush.start-zone-erase-hint")
        : Texts.Line("editor.brush.start-zone-hint");

    public override UiIcon? Icon => UiIcon.ToolStartZone;

    protected override string StrokeDescription => _zone is null ? Texts.Line("editor.brush.erase-start-zone") : Texts.Line("editor.brush.paint-start-zone");

    public override void BuildOptions(ToolOptions options)
    {
        options.Choice(
            Texts.Line("editor.brush.zone"), Editor.Scenario.Players.Select(pl => (pl.Name,
                (PlayerId?)pl.Id)).Append((Texts.Line("editor.brush.erase"), (PlayerId?)null)), _zone, z => _zone = z);
        BrushOptions(options);
        options.Hint(Texts.Line("editor.brush.start-zone-tip"));
    }

    protected override void Paint(IEnumerable<MapPosition> tiles) => Editor.Terrain.PaintStartZone(tiles, _zone);
}

/// <summary>What the Height tool does where it is dragged (<see cref="HeightEditor"/>).</summary>
public enum HeightAction
{
    Raise,
    Lower,

    /// <summary>Towards the height where the stroke started.</summary>
    Level,
    Smooth,

    /// <summary>The terrains' own height (a selection of the map; the whole map is a button).</summary>
    FromTerrain,
}

/// <summary>Shapes the ground's height with a round brush (ADR-182 g).</summary>
public sealed class HeightTool(EditorToolContext context) : BrushTool(context)
{
    private HeightAction _action = HeightAction.Raise;

    /// <summary>Eighths of a cell width per dab, 1 … <see cref="HeightEditor.MaxStrength"/>.</summary>
    private int _strength = 2;

    /// <summary>The tiles past the brush's full circle over which its strength fades, 0 … <see cref="HeightEditor.MaxFalloff"/>.</summary>
    private int _falloff = HeightEditor.DefaultFalloff;

    /// <summary>Level's target: the ground's height (eighths) where the stroke started.</summary>
    private int _levelTo;

    public override string Id => "height";

    public override string Name => Texts.Line("editor.tool.height");

    public override Key? Shortcut => Key.G;

    public override string ClickHint => _action == HeightAction.FromTerrain
        ? Texts.Line("editor.brush.height-terrain-hint")
        : Texts.Line("editor.brush.height-hint", ("action", EnumNames.InSentence(StrokeDescription)));

    public override UiIcon? Icon => UiIcon.ToolHeight;

    protected override string StrokeDescription => _action switch
    {
        HeightAction.Raise => Texts.Line("editor.brush.raise"),
        HeightAction.Lower => Texts.Line("editor.brush.lower"),
        HeightAction.Level => Texts.Line("editor.brush.level"),
        HeightAction.Smooth => Texts.Line("editor.brush.smooth"),
        _ => Texts.Line("editor.brush.heights-from-terrain"),
    };

    public override void BuildOptions(ToolOptions options)
    {
        options.Choice(
            Texts.Line("editor.brush.do"), Enum.GetValues<HeightAction>().Select(h => (h == HeightAction.FromTerrain
                ? Texts.Line("editor.brush.from-terrain") : h.Name(), h)), _action, h => _action = h,
            h => h switch
            {
                HeightAction.Raise => UiIcon.HeightRaise,
                HeightAction.Lower => UiIcon.HeightLower,
                HeightAction.Level => UiIcon.HeightLevel,
                HeightAction.Smooth => UiIcon.HeightSmooth,
                _ => null,
            });
        Radius(options);
        var strength = new SpinBox
        {
            MinValue = 1, MaxValue = HeightEditor.MaxStrength, Value = _strength,
            TooltipText = Texts.Line("editor.brush.strength-tip", ("most", HeightEditor.MaxStrength)),
        };
        strength.ValueChanged += v => _strength = (int)v;
        options.Labelled(Texts.Line("editor.brush.strength"), strength);
        var falloff = new SpinBox
        {
            MinValue = 0, MaxValue = HeightEditor.MaxFalloff, Value = _falloff,
            TooltipText = Texts.Key("editor.brush.falloff-tip"),
        };
        falloff.ValueChanged += v => _falloff = (int)v;
        options.Labelled(Texts.Line("editor.brush.falloff"), falloff);
        var whole = new Button { Text = Texts.Key("editor.brush.heights-from-terrain"), TooltipText = Texts.Key("editor.brush.whole-map-tip") };
        whole.Pressed += () => Editor.Heights.FromTerrain();
        options.Add(whole);
        AutoHeight(options);
    }

    protected override bool DabsInPlace => true;

    protected override IEnumerable<MapPosition> Outline(MapPosition tile) => new Brush((2 * Context.Radius) + 1, BrushShape.Round).Tiles(tile);

    protected override void StartStroke(MapPosition tile) => _levelTo = Editor.Heights.HeightAt(tile);

    protected override void Paint(MapPosition tile)
    {
        var radius = Context.Radius;
        _ = _action switch
        {
            HeightAction.Raise => Editor.Heights.Raise(tile, radius, _strength, _falloff),
            HeightAction.Lower => Editor.Heights.Lower(tile, radius, _strength, _falloff),
            HeightAction.Level => Editor.Heights.Level(tile, radius, _strength, _levelTo, _falloff),
            HeightAction.Smooth => Editor.Heights.Smooth(tile, radius, _strength, _falloff),
            _ => Editor.Heights.FromTerrain(tile, radius),
        };
    }
}
