using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor.Shell;

/// <summary>
/// The editor's empty state (ADR-259): over the blank map the editor starts with, a card that offers the new-map wizard, Open and the sample
/// maps, each opened as a new, unsaved map. It goes at the map's first edit, or with its close button; the map
/// under it can be painted on at once.
/// </summary>
public partial class EmptyStateCard : PanelContainer
{
    public void Bind(MapEditorSession editor, Action newMap, Action open, Func<IReadOnlyList<SampleMap>> samples, Action<SampleMap> openSample)
    {
        Name = "EmptyState";
        ThemeTypeVariation = UiTheme.CardPanel;
        var rows = new VBoxContainer();
        AddChild(rows);

        var top = new HBoxContainer();
        rows.AddChild(top);
        top.AddChild(new Label { Text = Texts.Key("editor.empty-state.start"), SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var close = new Button { Text = "×", TooltipText = Texts.Key("common.close"), Flat = true };
        close.Pressed += QueueFree;
        top.AddChild(close);

        var buttons = new HBoxContainer();
        rows.AddChild(buttons);
        var wizard = new Button { Text = Texts.Key("editor.file.new-map"), TooltipText = Texts.Key("editor.empty-state.new-map-tip") };
        wizard.Pressed += newMap;
        buttons.AddChild(wizard);
        var opening = new Button { Text = Texts.Key("editor.empty-state.open") };
        opening.Pressed += open;
        buttons.AddChild(opening);

        // A menu, since the card must stay clear of the panels around it in a small window however many maps ship.
        var maps = new MenuButton { Text = Texts.Key("editor.menu.sample-maps"), Icon = UiIcons.Get(UiIcon.SampleMaps), Flat = false, FocusMode = FocusModeEnum.All };
        var list = maps.GetPopup();
        maps.AboutToPopup += () =>
        {
            list.Clear();
            foreach (var sample in samples())
            {
                list.AddItem(sample.Name);
                list.SetItemTooltip(list.ItemCount - 1, sample.About);
            }
        };
        list.IndexPressed += index => openSample(samples()[(int)index]);
        buttons.AddChild(maps);

        this.SubscribeWhileInTree<UndoHistoryChanged>(editor.Events, _ => QueueFree());
    }
}
