using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class PathScenery
{
    // Replace a tuft or scatter of stones in the same chunk surface. The root stays inside its
    // own road tile, clear of the travelled line even where a spline sways toward the verge.
    private bool Roadside(MapPosition tile, PathCurves.Piece piece, bool snow)
    {
        var links = RoadsideSites.MarkedLinks(map, tile, bed.Visible);
        var centre = new Vector2(tile.X, tile.Y);
        if (links != 0 && MarkerFoot(centre) is { } foot)
        {
            if (PathLinks.IsStraight(links))
            {
                if (map.GetRoad(tile) == RoadType.Cobblestone && BridgeSites.Settled(tile, homes))
                    WaysideShrine(foot, centre, snow);
                else
                    Milestone(foot, centre, snow);
            }
            else
            {
                Signpost(foot, centre, links, snow);
            }

            return true;
        }

        var uphill = RoadsideSites.RetainingSide(map, tile, bed.Visible);
        return uphill != default && Retain(piece, centre, new Vector2(uphill.X, uphill.Y), snow);
    }

    private Vector2? MarkerFoot(Vector2 centre)
    {
        Vector2? best = null;
        var score = 0.295f;
        foreach (var (dx, dy) in PathLinks.Directions)
        {
            var p = centre + (new Vector2(dx, dy) * 0.39f);
            var clearance = roads.Distance(p);
            if (clearance > score && clearance < 0.56f && (!bed.Visible || bed.Distance(p) > 0.55f))
            {
                best = p;
                score = clearance;
            }
        }

        return best;
    }

    // A small roofed niche takes a milestone's slot. No glow or interaction marker.
    private void WaysideShrine(Vector2 foot, Vector2 centre, bool snow)
    {
        var root = Ground(foot);
        var run = new Vector3(centre.Y - foot.Y, 0, foot.X - centre.X).Normalized();
        var front = new Vector3(-run.Z, 0, run.X);
        var pale = _stone.Lightened(.32f);
        Block(root, run, .21f, .16f, -.08f, .07f, _stone);
        Block(root, run, .16f, .12f, .06f, .19f, pale);
        Block(root, run, .19f, .14f, .18f, .21f, _stone);
        Block(root, run, .14f, .048f, .21f, .33f, _stone.Darkened(.54f));
        Block(root, run, .043f, .082f, .21f, .29f, new Color("d7ac62"));
        var ridge = root + Vector3.Up * .42f;
        var roof = snow ? new Color("dae1e2") : new Color("90462e");
        for (var s = -1; s <= 1; s += 2)
        {
            Block(root + run * (s * .07f), run, .032f, .11f, .21f, .33f, pale);
            var eave = root + run * (s * .118f) + Vector3.Up * .315f;
            var lip = front * (s * .096f);
            Quad(ridge - lip, ridge + lip, eave + lip, eave - lip, roof);
            Face(ridge + lip, eave + lip, root + lip + Vector3.Up * .315f, pale);
            Face(ridge - lip, eave - lip, root - lip + Vector3.Up * .315f, pale);
        }
    }

    private void Milestone(Vector2 foot, Vector2 centre, bool snow)
    {
        var root = Ground(foot);
        var run = new Vector3(centre.Y - foot.Y, 0, foot.X - centre.X).Normalized();
        var stone = _stone.Lightened(0.26f);
        Block(root, run, 0.19f, 0.15f, -0.07f, 0.052f, _stone.Darkened(0.18f));
        Block(root, run, 0.145f, 0.11f, 0.046f, 0.203f, stone);
        Block(root, run, 0.13f, 0.10f, 0.2f, 0.228f, _stone.Darkened(0.41f));
        Block(root, run, 0.15f, 0.12f, 0.228f, 0.27f, snow ? new Color("dae1e2") : stone.Lightened(0.13f));
    }

    private void Signpost(Vector2 foot, Vector2 centre, int links, bool snow)
    {
        var root = Ground(foot);
        var run = new Vector3(centre.Y - foot.Y, 0, foot.X - centre.X).Normalized();
        var timber = new Color("69432b");
        Block(root, run, 0.15f, 0.13f, -0.06f, 0.062f, _stone);
        Block(root, run, 0.064f, 0.064f, 0.045f, 0.46f, timber);
        Block(root, run, 0.084f, 0.084f, 0.455f, 0.49f, snow ? new Color("dce5eb") : timber.Lightened(0.24f));

        // Prefer arms pointing into the open space above the road, never an exit the fork lacks.
        for (var board = 0; board < 2; board++)
        {
            var best = float.NegativeInfinity;
            var direction = 0;
            for (var i = 0; i < PathLinks.Directions.Count; i++)
            {
                var (dx, dy) = PathLinks.Directions[i];
                var score = new Vector2(dx, dy).Normalized().Dot(centre - foot);
                if ((links & (1 << i)) != 0 && score > best)
                {
                    best = score;
                    direction = i;
                }
            }

            links &= ~(1 << direction);
            var (x, y) = PathLinks.Directions[direction];
            var timberFace = new Color(board == 0 ? "c49761" : "a87747");
            Finger(root + (Vector3.Up * (0.39f - (0.115f * board))), new Vector3(x, 0, y).Normalized(), timberFace);
        }
    }

    // A tilted board catches a strip of light along its top and shows its point from above.
    private void Finger(Vector3 at, Vector3 along, Color timber)
    {
        var side = new Vector3(-along.Z, 0, along.X);
        var rise = (Vector3.Up * 0.046f) - (side * 0.023f);
        var face = (side * 0.016f) + (Vector3.Up * 0.008f);
        var start = at - (along * 0.046f);
        var end = at + (along * (0.168f + (Next() * 0.035f)));
        var tip = end + (along * 0.057f);
        var edge = timber.Lightened(0.21f);
        Quad(start - rise + face, start + rise + face, end + rise + face, end - rise + face, timber);
        Face(end - rise + face, end + rise + face, tip + face, timber);
        Quad(start + rise - face, start - rise - face, end - rise - face, end + rise - face, timber);
        Face(end + rise - face, end - rise - face, tip - face, timber);
        Quad(start + rise - face, end + rise - face, end + rise + face, start + rise + face, edge);
        Quad(end + rise - face, tip - face, tip + face, end + rise + face, edge);
        Quad(start - rise + face, end - rise + face, end - rise - face, start - rise - face, timber);
        Quad(end - rise + face, tip + face, tip - face, end - rise - face, timber);
        Quad(start - rise - face, start + rise - face, start + rise + face, start - rise + face, timber);
    }

    private bool Retain(PathCurves.Piece piece, Vector2 tile, Vector2 uphill, bool snow)
    {
        // Both half-links share the nearest endpoint and tangent. Follow the road's final bend.
        var centre = new System.Numerics.Vector2(tile.X, tile.Y);
        var index = System.Numerics.Vector2.DistanceSquared(piece.Points[0], centre) <
            System.Numerics.Vector2.DistanceSquared(piece.Points[^1], centre) ? 0 : piece.Points.Count - 1;
        var p = new Vector2(piece.Points[index].X, piece.Points[index].Y);
        var step = new Vector2(piece.Tangents[index].X, piece.Tangents[index].Y) * 0.25f;
        var along = (RoadBed.Bend(p + step) - RoadBed.Bend(p - step)).Normalized();
        var across = new Vector2(-along.Y, along.X);
        across *= Math.Sign(across.Dot(uphill));
        var at = RoadBed.Bend(p) + (across * 0.375f);
        if (!Fits(at) || Ground(at).Y - Ground(RoadBed.Bend(p)).Y < 0.155f)
        {
            return false;
        }

        // Let each end run as far as the verge permits. Keep the low end broken on short cuts.
        var left = Reach(-along);
        var right = Reach(along);
        if (left + right < .43f)
        {
            return false;
        }

        var axis = new Vector3(along.X, 0, along.Y);
        var top = snow ? new Color("c2ced5") : _stone.Lightened(.11f);
        var drain = Math.Min(left, right) > .27f && Next() < .26f && Fits(at - (across * .073f));
        if (drain)
        {
            // A recessed, shadowed outlet, stone sill and lintel between the two runs of masonry.
            Course(-left, -.061f, false);
            Course(.061f, right, false);
            Block(Ground(at), axis, .125f, .068f, -.06f, .09f, _stone.Darkened(.82f));
            Block(Ground(at - (across * .072f)), axis, .124f, .104f, -.072f, .014f, _stone.Darkened(.28f));
            Block(Ground(at), axis, .255f, .167f, .081f, .167f, top);
            Course(-left, -.13f, true);
            Course(.13f, right, true);
        }
        else
        {
            Course(-left, right, false);
            Course(-left + (Next() * .17f), right - (Next() * .15f), true);
        }

        return true;

        void Course(float from, float to, bool cap)
        {
            var count = Math.Max(1, Mathf.RoundToInt((to - from) / (cap ? .24f : .19f)));
            var start = from;
            for (var i = 1; i <= count; i++)
            {
                var end = i == count ? to : Mathf.Lerp(from, to, (i + ((Next() - .5f) * .32f)) / count);
                var point = at + (along * ((start + end) * .5f)) + (across * (Next() * .02f));
                var height = cap ? .108f + (Next() * .055f) : .084f;
                var tint = (cap ? top : _stone).Darkened(Next() * .23f);
                Block(Ground(point), axis, end - start - .004f, cap ? .123f : .15f, cap ? .012f : -.135f, height, tint);
                start = end;
            }
        }

        float Reach(Vector2 direction)
        {
            var d = .454f - (Next() * .081f);
            while (d > 0 && !Fits(at + (direction * d)))
            {
                d -= .064f;
            }

            return Math.Max(0, d);
        }

        bool Fits(Vector2 point) => Math.Max(Math.Abs(point.X - tile.X), Math.Abs(point.Y - tile.Y)) <= 0.47f
            && roads.Distance(point) > 0.292f && (!bed.Visible || bed.Distance(point) > 0.55f);
    }

    private void Block(Vector3 root, Vector3 along, float length, float depth, float low, float high, Color tint)
    {
        var right = along * (length * 0.5f);
        var front = new Vector3(-along.Z, 0, along.X) * (depth * 0.5f);
        var baseAt = root + (Vector3.Up * low);
        var top = root + (Vector3.Up * high);
        var a = top - ((right + front) * 0.9f);
        var b = top + ((right - front) * 0.9f);
        var c = top + ((right + front) * 0.9f);
        var d = top + ((front - right) * 0.9f);
        Quad(a, b, c, d, tint);
        Quad(a, baseAt - right - front, baseAt + right - front, b, tint.Darkened(0.19f));
        Quad(b, baseAt + right - front, baseAt + right + front, c, tint.Darkened(0.28f));
        Quad(c, baseAt + right + front, baseAt - right + front, d, tint.Darkened(0.19f));
        Quad(d, baseAt - right + front, baseAt - right - front, a, tint.Darkened(0.28f));
    }
}
