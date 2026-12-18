using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>A built-in stamp as shown in the browser. The app supplies the paste action for the current map.</summary>
public sealed record LandscapeChoice(
    string Key, string Title, int Width, int Height, IReadOnlyList<TerrainType> Terrains, string Sites, Action Paste);

/// <summary>One landscape in the object browser. The tooltip shows its game-camera view at full size.</summary>
public partial class LandscapeButton : Button
{
    public void Bind(LandscapeChoice choice, string terrain)
    {
        Text = choice.Title;
        var path = $"res://shared/textures/ui/landscapes/{choice.Key}.webp";
        Icon = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        Alignment = HorizontalAlignment.Left;
        ClipText = true;
        Flat = true;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddThemeConstantOverride("icon_max_width", 36);
        var size = Texts.Line("browser.landscapes.size", ("width", choice.Width), ("height", choice.Height), ("terrain", terrain));
        TooltipText = $"{size}\n{choice.Sites}";
        Pressed += choice.Paste;
    }

    public override GodotObject _MakeCustomTooltip(string forText)
    {
        if (Icon is null)
        {
            return null!;
        }

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", GetThemeStylebox("panel", UiTheme.TilePanel));
        var box = new VBoxContainer();
        panel.AddChild(box);
        box.AddChild(new Label { Text = Text, ThemeTypeVariation = "TooltipLabel" });
        box.AddChild(new TextureRect { Texture = Icon });
        box.AddChild(new Label { Text = forText, ThemeTypeVariation = "TooltipLabel" });
        return panel;
    }
}
