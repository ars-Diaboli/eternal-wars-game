using Godot;

namespace EternalWars.Godot.UI.Debugging;

public partial class FpsOverlay : CanvasLayer
{
    public override void _Ready()
    {
        Layer = 100;
        ProcessMode = ProcessModeEnum.Always;
        var label = new Label
        {
            Position = new Vector2(12, 56),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            LabelSettings = new LabelSettings
            {
                FontSize = UiFonts.BodySize,
                FontColor = new Color("c6ffce"),
                OutlineSize = 5,
                OutlineColor = Colors.Black,
            },
        };
        AddChild(label);

        var timer = new global::Godot.Timer { WaitTime = 0.5, IgnoreTimeScale = true, Autostart = true };
        timer.Timeout += Refresh;
        AddChild(timer);
        Refresh();

        void Refresh() => label.Text = $"{Engine.GetFramesPerSecond():0} FPS";
    }
}
