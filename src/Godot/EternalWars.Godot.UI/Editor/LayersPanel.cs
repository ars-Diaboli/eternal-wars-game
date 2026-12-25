using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// The editor's layers (ADR-262), a tab of the right region: per kind a box to show it and, where something selects or erases it, a box to
/// lock it. What is hidden or locked cannot be selected or erased (<see cref="MapLayers"/>). The grid is shown or hidden here too.
/// </summary>
public partial class LayersPanel : VBoxContainer
{
    private static readonly (string Text, MapLayer Layer)[] Rows =
    [
        (Texts.Key("editor.layers.terrain"), MapLayer.Terrain), (Texts.Key("editor.layers.roads"), MapLayer.Roads),
            (Texts.Key("editor.layers.rivers"), MapLayer.Rivers), (Texts.Key("editor.layers.objects"), MapLayer.Objects),
        (Texts.Key("editor.layers.scenery"), MapLayer.Scenery), (Texts.Key("editor.layers.monsters"), MapLayer.Monsters),
            (Texts.Key("editor.layers.heroes"), MapLayer.Heroes), (Texts.Key("editor.layers.events"), MapLayer.Events),
        (Texts.Key("editor.layers.start-zones"), MapLayer.StartZones),
    ];

    private readonly Dictionary<MapLayer, (CheckBox Shown, CheckBox? Locked)> _boxes = [];
    private readonly CheckBox _grid = new() { Name = "Grid", Text = Texts.Key("editor.layers.grid"), TooltipText = Texts.Key("editor.layers.grid-tip") };
    private MapLayers _layers = null!;

    /// <summary>The session's layers; <paramref name="showGrid"/> switches the grid, which <see cref="ShowGrid"/> then shows.</summary>
    public void Bind(MapEditorSession editor, bool gridShown, Action<bool> showGrid)
    {
        _layers = editor.Layers;
        AddChild(new Label
        {
            Text = Texts.Key("editor.layers.tip"), AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        var table = new GridContainer { Columns = 2 };
        AddChild(table);
        foreach (var (text, layer) in Rows)
        {
            var shown = new CheckBox { Name = $"Show{layer}", Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill,
                TooltipText = Texts.Line("editor.layers.show", ("layer", EnumNames.InSentence(Texts.Line(text)))) };
            shown.Toggled += on =>
            {
                _layers.Show(layer, on);
                shown.Icon = EyeIcon(on);
            };
            table.AddChild(shown);
            CheckBox? locked = null;
            if ((MapLayers.Lockable & layer) != 0)
            {
                locked = new CheckBox { Name = $"Lock{layer}", Text = Texts.Key("editor.layers.locked"),
                    TooltipText = Texts.Line("editor.layers.lock-tip", ("layer", EnumNames.InSentence(Texts.Line(text)))) };
                locked.Toggled += on => _layers.Lock(layer, on);
                table.AddChild(locked);
            }
            else
            {
                table.AddChild(new Control()); // only shown or hidden: nothing selects or erases it
            }

            _boxes[layer] = (shown, locked);
            shown.Icon = EyeIcon(shown.ButtonPressed);
        }

        _grid.ButtonPressed = gridShown;
        _grid.Toggled += on => showGrid(on);
        table.AddChild(_grid);
        table.AddChild(new Control());

        var reset = new Button { Text = Texts.Key("editor.layers.show-all"), SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        reset.Pressed += () =>
        {
            _layers.Show(MapLayer.All, true);
            _layers.Lock(MapLayer.All, false);
        };
        AddChild(reset);

        this.SubscribeWhileInTree<MapLayersChanged>(editor.Events, _ => Refresh());
        Refresh();
    }

    /// <summary>The grid was switched elsewhere (the View menu, the toolbar).</summary>
    public void ShowGrid(bool on) => _grid.SetPressedNoSignal(on);

    private void Refresh()
    {
        foreach (var (layer, (shown, locked)) in _boxes)
        {
            shown.SetPressedNoSignal(_layers.IsShown(layer));
            shown.Icon = EyeIcon(shown.ButtonPressed);
            locked?.SetPressedNoSignal(_layers.IsLocked(layer));
        }
    }

    /// <summary>The open eye before a shown kind, the closed one before a hidden kind.</summary>
    private static Texture2D? EyeIcon(bool shown) => UiIcons.Get(shown ? UiIcon.Eye : UiIcon.EyeOff);
}
