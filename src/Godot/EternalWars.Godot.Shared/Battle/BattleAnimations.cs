using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>
/// The battle view's animation recipes, each adding its tweeners to a step's tween (<see cref="BattleAnimationQueue"/>): lunges, projectiles,
/// hit flashes with the losses floating up, captions and shudders. Projectiles and captions come from <paramref name="field"/>.
/// </summary>
public sealed class BattleAnimations(BattleFieldBuilder field)
{
    private static readonly Color HitColor = new(1.0f, 0.15f, 0.10f);

    public void Travel(Tween t, BattleUnitView view, Vector3 start, Vector3 end, float seconds)
    {
        if (view.Creature.IsTeleporting)
        {
            Transit(t, view, start, end);
            return;
        }

        var delta = end - start;
        var distance = delta.Length();
        var flying = view.Creature.IsFlying;
        var foldsLegs = CreaturePose.Feathered(view.Rig) || view.Rig == CreatureRig.Manticore;
        var cycles = Mathf.Clamp(Mathf.CeilToInt(distance / 1.5f), 1, 4);
        t.TweenMethod(Callable.From<float>(u =>
        {
            var progress = u * u * (3 - (2 * u));
            view.Position = start.Lerp(end, progress);
            var rhythm = foldsLegs ? CreaturePose.Wingbeat(u, seconds) : u == 1 ? 0 : Mathf.Sin(u * Mathf.Tau * cycles);
            var lift = flying ? BattleMotion.Flight(distance, u) : 0.058f * Math.Abs(rhythm);
            var lean = BattleMotion.Arc(u) * 0.11f;
            view.FaceTravel(delta, Mathf.SmoothStep(0, 0.30f, Math.Min(u, 1 - u)));
            view.Pose((Vector3.Up * lift) + (delta.Normalized() * lean),
                (rhythm * 0.14f) + (delta.Normalized().Z * lean), flying ? 0 : rhythm, flying ? rhythm * 0.95f : 0,
                glide: foldsLegs ? BattleMotion.Arc(u) : 0);
        }), 0f, 1f, seconds);
        t.TweenCallback(Callable.From(() => BattleEffects.Footfall(field.Effects!, end, field.Scenery?.Footing(end.X),
            view.Width * BattleSpace.CellSize, flying)));
    }

    public void Transit(Tween t, BattleUnitView view, Vector3 from, Vector3 to)
    {
        t.TweenCallback(Callable.From(() =>
        {
            view.HideReadout();
            BattleEffects.Portal(field.Effects!, from);
        }));
        t.TweenProperty(view, TweenPaths.Scale, new Vector3(0.06f, 1.15f, 0.06f), 0.15f);
        t.TweenCallback(Callable.From(() =>
        {
            view.Position = to;
            BattleEffects.Portal(field.Effects!, to);
        }));
        t.TweenProperty(view, TweenPaths.Scale, Vector3.One, 0.15f);
    }

    private static void Strike(BattleUnitView attacker, Vector3 direction, StrikePose pose) =>
        attacker.PoseAlong(direction, pose.Reach, pose.Turn, pose.Lift, pose.Stroke, pose.Drive, aim: pose.Aim);

    public void Shot(Tween t, Vector3 from, Vector3 to, float duration, BattleUnitView? shooter = null) =>
        BattleMissile.Shoot(t, field.Effects!, from, to, duration, shooter);

    /// <summary>The stack standing at <paramref name="to"/> flashes red while <paramref name="caption"/> (its losses) floats up and fades over it.</summary>
    public void Hit(Tween t, BattleUnitView target, string caption, Vector3 to,
        Vector3? direction = null, BattleUnitView? striker = null)
    {
        var facing = target.Side == Core.Domain.Battles.BattleSide.Attacker ? 1 : -1;
        var push = direction ?? (Vector3.Left * facing);
        var strike = striker is null ? default : BattleMotion.Strike(striker.Creature);
        if (striker is not null)
            t.TweenMethod(Callable.From<float>(u => Strike(striker, push, strike.Approach(u))), 0f, 1f, 0.24f);

        // Contact starts the flash, recoil and recovery together. The original queue duration is unchanged.
        var text = field.FloatingText(caption, to + target.CenterOffset + (BattleView3D.ScreenUp * (target.BodyHeight + 0.56f)));
        t.TweenCallback(Callable.From(() => text.Visible = true));
        t.TweenMethod(Callable.From<Color>(target.TintBody), target.BaseColor, HitColor, 0.08f);
        if (striker is not null)
            t.Parallel().TweenMethod(Callable.From<float>(u => Strike(striker, push, strike.Recover(u))), 0f, 1f, 0.21f);
        t.Parallel().TweenMethod(Callable.From<float>(u =>
        {
            var force = BattleMotion.Arc(u);
            target.PoseAlong(push, force * 0.095f, force * 0.43f, flinch: force);
        }), 0f, 1f, 0.24f);
        t.Parallel().TweenProperty(text, TweenPaths.Position, text.Position + (Vector3.Up * 0.6f), 0.45f);
        t.Parallel().TweenProperty(text, TweenPaths.ModulateAlpha, 0f, 0.45f);
        t.Parallel().TweenMethod(Callable.From<Color>(target.TintBody), HitColor, target.BaseColor, 0.15f).SetDelay(0.08f);
        t.TweenCallback(Callable.From(text.QueueFree));
    }

    /// <summary>The stack flashes red and back, without a caption.</summary>
    public static void Flash(Tween t, BattleUnitView unit)
    {
        t.TweenMethod(Callable.From<Color>(unit.TintBody), unit.BaseColor, HitColor, 0.08f);
        t.TweenMethod(Callable.From<Color>(unit.TintBody), HitColor, unit.BaseColor, 0.15f);
    }

    /// <summary>
    /// <paramref name="caption"/> rises 0.4 from <paramref name="at"/> over <paramref name="duration"/> seconds, fading after
    /// <paramref name="fadeDelay"/>; <paramref name="color"/> tints it.
    /// </summary>
    public void Caption(Tween t, string caption, Vector3 at, float duration, float fadeDelay, Color? color = null)
    {
        var text = field.FloatingText(caption, at);
        if (color is { } tint)
        {
            text.Modulate = tint;
        }

        t.TweenCallback(Callable.From(() => text.Visible = true));
        t.TweenProperty(text, TweenPaths.Position, at + (Vector3.Up * 0.4f), duration);
        t.Parallel().TweenProperty(text, TweenPaths.ModulateAlpha, 0f, duration).SetDelay(fadeDelay);
        t.TweenCallback(Callable.From(text.QueueFree));
    }

    /// <summary>A struck structure squashes to <paramref name="squash"/> and springs back.</summary>
    public static void Shudder(Tween t, Node3D node, Vector3 squash)
    {
        t.TweenProperty(node, TweenPaths.Scale, squash, 0.06f);
        t.TweenProperty(node, TweenPaths.Scale, Vector3.One, 0.08f);
    }
}
