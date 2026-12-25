using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Editor.Tools;

/// <summary>
/// Erases by kind under the brush (EDIT-1, ADR-250): a stroke is one undo step. The boxes say which kinds go; a button erases those
/// kinds over the selection instead.
/// </summary>
public sealed class EraseTool(EditorToolContext context) : TileBrushTool(context)
{
    private static readonly (string Text, EraseKinds Kind)[] Kinds =
    [
        (Texts.Key("editor.layers.objects"), EraseKinds.Objects), (Texts.Key("editor.layers.scenery"), EraseKinds.Scenery),
            (Texts.Key("editor.layers.monsters"), EraseKinds.Monsters), (Texts.Key("editor.layers.heroes"), EraseKinds.Heroes),
        (Texts.Key("editor.layers.roads"), EraseKinds.Roads), (Texts.Key("editor.layers.rivers"), EraseKinds.Rivers),
            (Texts.Key("editor.layers.events"), EraseKinds.Events),
    ];

    private EraseKinds _kinds = EraseKinds.Objects | EraseKinds.Scenery | EraseKinds.Monsters | EraseKinds.Heroes;

    public override string Id => "erase";

    public override string Name => Texts.Line("editor.tool.erase");

    public override string ClickHint => Texts.Line("editor.fragment.erase-hint");

    public override UiIcon? Icon => UiIcon.ToolErase;

    public override Key? Shortcut => Key.E;

    protected override string StrokeDescription => Texts.Line("editor.fragment.erase");

    public override void BuildOptions(ToolOptions options)
    {
        foreach (var (text, kind) in Kinds)
        {
            var box = new CheckBox { Text = text, ButtonPressed = _kinds.HasFlag(kind),
                TooltipText = Texts.Line("editor.fragment.erase-tip", ("things", EnumNames.InSentence(Texts.Line(text)))) };
            box.Toggled += on => _kinds = on ? _kinds | kind : _kinds & ~kind;
            options.Add(box);
        }

        BrushOptions(options);
        var selection = new Button { Text = Texts.Key("editor.fragment.erase-selection"), TooltipText = Texts.Key("editor.fragment.erase-selection-tip") };
        selection.Pressed += () => Context.Say(Texts.Plural("editor.fragment.erased", Editor.Erasing.EraseSelection(_kinds)));
        options.Add(selection);
        options.Hint(Texts.Line("editor.fragment.erase-help"));
    }

    protected override void Paint(IEnumerable<MapPosition> tiles) => Editor.Erasing.Erase(tiles, _kinds);
}

/// <summary>
/// Pastes a fragment where clicked (EDIT-4, ADR-250): the clipboard's, a copy of the selection (Duplicate) or a stamp. The fragment's middle
/// follows the pointer as a ghost, red where an object does not fit; every click pastes once more. The boxes say which layers go on the
/// map.
/// </summary>
public sealed class PasteTool(EditorToolContext context) : EditorTool(context)
{
    private static readonly (string Text, FragmentLayers Layer)[] Layers =
    [
        (Texts.Key("editor.layers.terrain"), FragmentLayers.Terrain), (Texts.Key("editor.fragment.heights"), FragmentLayers.Heights),
            (Texts.Key("editor.layers.roads"), FragmentLayers.Roads),
        (Texts.Key("editor.layers.rivers"), FragmentLayers.Rivers), (Texts.Key("editor.layers.objects"), FragmentLayers.Objects),
    ];

    /// <summary>Duplicate or a stamp: a fragment of the tool's own, kept apart from the clipboard. Null: the clipboard is pasted.</summary>
    private MapFragment? _duplicate;
    private MapPosition? _hovered;

    public override string Id => "paste";

    public override string Name => Texts.Line("editor.tool.paste");

    public override Key? Shortcut => Key.P;

    public override string ClickHint => Fragment is null
        ? Texts.Line("editor.fragment.copy-first")
        : Texts.Line("editor.fragment.paste-hint");

    public override UiIcon? Icon => UiIcon.ToolStamp;

    private MapFragment? Fragment => _duplicate ?? Context.Clipboard.Fragment;

    /// <summary>The tool pastes the clipboard (Paste).</summary>
    public void UseClipboard()
    {
        _duplicate = null;
        ShowGhost(_hovered);
    }

    /// <summary>The tool pastes a copy of what is selected now (Duplicate). False when no tile and no object is selected.</summary>
    public bool UseSelection()
    {
        if (Editor.Fragments.Copy() is not { } copy)
        {
            return false;
        }

        _duplicate = copy;
        ShowGhost(_hovered);
        return true;
    }

    /// <summary>The tool pastes <paramref name="fragment"/> (a stamp), leaving the clipboard as it was.</summary>
    public void UseFragment(MapFragment fragment)
    {
        _duplicate = fragment;
        ShowGhost(_hovered);
    }

    public override void BuildOptions(ToolOptions options)
    {
        foreach (var (text, layer) in Layers)
        {
            var box = new CheckBox { Text = text, ButtonPressed = Context.PasteLayers.HasFlag(layer),
                TooltipText = Texts.Line("editor.fragment.paste-tip", ("things", EnumNames.InSentence(Texts.Line(text)))) };
            box.Toggled += on =>
            {
                Context.PasteLayers = on ? Context.PasteLayers | layer : Context.PasteLayers & ~layer;
                ShowGhost(_hovered);
            };
            options.Add(box);
        }

        options.Hint(Texts.Line("editor.fragment.paste-help"));
    }

    public override void Hover(MapPosition? tile)
    {
        if (tile != _hovered)
        {
            ShowGhost(tile);
        }
    }

    public override void Press(MapPosition tile)
    {
        if (Fragment is not { } fragment)
        {
            Context.Say(Texts.Line("editor.fragment.nothing-was-copied"));
            return;
        }

        if (Context.Report(Editor.Fragments.Paste(fragment, Origin(fragment, tile), Context.PasteLayers)))
        {
            Context.Say(EditorToolContext.Describe(Editor.Selection, pasted: true));
        }

        ShowGhost(tile);
    }

    public override void Drag(MapPosition tile) => Hover(tile);

    public override void Refresh() => ShowGhost(_hovered);

    public override void Cancel()
    {
        _duplicate = null;
        ShowGhost(null);
    }

    /// <summary>The fragment's top-left tile when its middle is on <paramref name="tile"/>.</summary>
    private static MapPosition Origin(MapFragment fragment, MapPosition tile) => tile.Offset(-((fragment.Width - 1) / 2), -((fragment.Height - 1) / 2));

    private void ShowGhost(MapPosition? tile)
    {
        _hovered = tile;
        Context.Marks?.ShowMove(tile is { } at && Fragment is { } fragment ? Editor.Fragments.CheckPaste(fragment, Origin(fragment, at), Context.PasteLayers) : null);
    }
}
