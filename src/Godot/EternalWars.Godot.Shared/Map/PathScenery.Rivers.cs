using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class PathScenery
{
    // On narrow reaches the branch can catch on the far lip. Keep the fork thin and diagonal.
    private void Driftwood(Vector2 centre, Vector2 along, Vector2 side)
    {
        var root = centre + (side * .369f) - (along * .23f);
        var tip = centre - (side * .153f) + (along * .22f);
        if (bed.Distance(root) < .285f || bed.Distance(tip) > .21f ||
            (roads.Visible && Math.Min(roads.Distance(root), roads.Distance(tip)) < .87f))
        {
            return;
        }

        var a = Ground(root) + (Vector3.Up * .027f);
        var b = Ground(tip) + (Vector3.Up * .078f);
        var lip = centre - (side * .342f) + (along * .315f);
        if (bed.Distance(lip) is > .28f and < .375f && (!roads.Visible || roads.Distance(lip) > .87f))
        {
            b = Ground(lip) + (Vector3.Up * .019f);
        }
        if (Math.Abs(b.Y - a.Y) > .23f)
        {
            return;
        }

        var elbow = a.Lerp(b, .57f) + (Vector3.Up * .045f);
        var arm = new Vector3(along.X, 0, along.Y);
        var bark = new Color("69432a");
        Taper(a, elbow, .058f, .039f, bark);
        Taper(elbow, b, .039f, .015f, bark.Darkened(.16f));
        Taper(elbow, elbow + (arm * .205f) + (Vector3.Up * .033f), .023f, .009f, bark.Lightened(.11f));
        Taper(a, a - (arm * .109f) + (Vector3.Up * .078f), .029f, .008f, bark);
    }

    private void IceCurtain(Vector2 centre, Vector2 run, Vector2 side, float drop)
    {
        for (var sign = -1; sign <= 1; sign += 2)
        {
            var edge = centre + (side * sign * (.206f + (.069f * Next())));
            var anchor = Ground(edge + (run * .23f));
            var lip = anchor + (new Vector3(run.X, 0, run.Y) * (.28f + (.073f * Next()))) - (Vector3.Up * .032f);
            var frost = new Color("b0dae5");
            Taper(anchor, lip, .059f, .035f, frost);
            for (var i = 0; i < 6; i++)
            {
                var shift = (side * ((i - 2.5f) * .035f)) + (run * .064f * Next());
                var top = lip + new Vector3(shift.X, .034f * Next(), shift.Y);
                var length = Math.Min(1.13f, drop * .84f) * (.29f + (.65f * Next()));
                var point = top + (Vector3.Down * length);
                Taper(top, point, .033f, .004f, frost.Darkened(.24f * Next()));
            }
        }
    }

    private void Taper(Vector3 start, Vector3 end, float wide, float thin, Color colour)
    {
        var axis = (end - start).Normalized();
        var side = axis.Cross(Math.Abs(axis.Y) > .8f ? Vector3.Right : Vector3.Up).Normalized();
        var above = axis.Cross(side);
        var last = side;
        for (var i = 1; i <= 6; i++)
        {
            var angle = i * Mathf.Tau / 6f;
            var rim = i == 6 ? side : (side * Mathf.Cos(angle)) + (above * Mathf.Sin(angle));
            var a = start + (last * wide);
            var b = start + (rim * wide);
            Quad(a, end + (last * thin), end + (rim * thin), b, colour);
            Face(start, a, b, colour.Darkened(.21f));
            last = rim;
        }
    }
}
