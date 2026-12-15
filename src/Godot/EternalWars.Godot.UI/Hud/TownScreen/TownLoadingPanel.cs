using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// The town screen's loading panel (ADR-558): while a town's layout that the memory setting did not keep is loaded and built, a panel in the
/// middle of the main area, over the screen's backdrop, says the town is loading. The layout loads on the game's thread in the frame after the
/// panel is first drawn (the loader's threads finish a layout a frame at a time, several times slower), so the panel stands for that wait.
/// </summary>
public partial class TownLoadingPanel : PanelContainer
{
    private readonly Label _label = new() { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };

    internal void SetTown(string name) => _label.Text = Texts.Line("town.loading-name", ("town", name));

    public TownLoadingPanel()
    {
        Name = "TownLoading";
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        UiFrames.Bevel(this, BevelKind.Panel, padding: UiSpacing.Padding);
        AddChild(_label);
    }
}
