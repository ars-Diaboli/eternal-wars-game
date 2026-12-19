using EternalWars.Core.Domain.Settings;
using Godot;

namespace EternalWars.Godot.UI;

/// <summary>Presentation only. Controls keep their focus and their input during the entrance.</summary>
public static class ScreenMotion
{
    public static TransitionMode Mode { get; set; }
    public static bool Full => Mode == TransitionMode.Normal;
    public static double Seconds(double normal) => Mode switch
    {
        TransitionMode.Instant => 0,
        TransitionMode.Reduced => Math.Min(0.08, normal),
        _ => normal,
    };

    public static void Enter(Control control, double duration, bool expand = false, bool rise = false)
    {
        var time = Seconds(duration);
        if (!control.IsInsideTree() || time <= 0)
        {
            return;
        }

        var tween = control.CreateTween().SetParallel().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(control, "modulate:a", 1f, time).From(0.15f);
        if (Full && expand)
        {
            control.PivotOffset = control.Size / 2;
            tween.TweenProperty(control, "scale", Vector2.One, time).From(Vector2.One * 0.98f);
        }

        if (Full && rise)
        {
            tween.TweenProperty(control, "position:y", control.Position.Y, time).From(control.Position.Y + 9);
        }
    }

    /// <summary>A dark reveal over the incoming scene. No previous player's pixels survive a handover.</summary>
    public static void Reveal(Node owner, double duration, bool vignette = false)
    {
        if (Seconds(duration) <= 0)
        {
            return;
        }

        var layer = new CanvasLayer { Layer = 4, Name = "SceneReveal" };
        owner.AddChild(layer);
        var shade = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Texture = new GradientTexture2D
            {
                Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.5f),
                FillTo = Vector2.One,
                Gradient = new Gradient
                {
                    Colors = [new Color(0, 0, 0, vignette && Full ? 0.45f : 0.85f), Colors.Black],
                },
            },
        };
        layer.AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var tween = layer.CreateTween();
        tween.TweenProperty(shade, "modulate:a", 0f, Seconds(duration));
        tween.TweenCallback(Callable.From(layer.QueueFree));
    }

    public static void Dismiss(CanvasLayer dialog)
    {
        var time = Seconds(0.08);
        if (!dialog.IsInsideTree() || time <= 0)
        {
            dialog.QueueFree();
            return;
        }

        dialog.ProcessMode = Node.ProcessModeEnum.Disabled;
        var tween = dialog.CreateTween().SetPauseMode(Tween.TweenPauseMode.Process).SetParallel();
        foreach (var child in dialog.GetChildren().OfType<Control>())
        {
            child.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
            tween.TweenProperty(child, "modulate:a", 0f, time);
        }

        tween.Chain().TweenCallback(Callable.From(dialog.QueueFree));
    }
}
