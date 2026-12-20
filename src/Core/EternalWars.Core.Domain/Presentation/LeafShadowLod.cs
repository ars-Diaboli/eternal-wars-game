using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Maximum model-space error for a half-pixel shadow displacement (ADR-711).</summary>
public readonly struct LeafProjection
{
    private readonly Vector3 _eye;
    private readonly Vector3 _forward;
    private readonly float _corner;
    private readonly float _sunSlope;
    private readonly float _allowance;

    public LeafProjection(Vector3 eye, Vector3 forward, Vector3 sunlight, float width, float height, float focalPixels)
    {
        var along = Vector3.Dot(forward, sunlight);
        if (!(width > 0 && height > 0 && focalPixels > 0 && sunlight.Y < 0 && along > 0)) return;
        _eye = eye;
        _forward = forward;
        _corner = MathF.Sqrt(1 + (0.25f * ((width * width) + (height * height)) / (focalPixels * focalPixels)));
        _sunSlope = sunlight.Length() / along;
        // Include the stretch of a shadow on level ground.
        _allowance = 0.5f * -sunlight.Y / (sunlight.Length() * focalPixels);
    }

    public float Budget(Vector3 centre, Vector3 halfSize, float scale)
    {
        var offset = centre - _eye;
        var near = Vector3.Dot(_forward, offset) - Vector3.Dot(Vector3.Abs(_forward), halfSize);
        if (!(near > 0 && scale > 0)) return 0;

        // Perspective can magnify an off-axis displacement by distance / depth.
        // Along a receding sun ray this ratio is bounded by the larger endpoint
        // ratio (tree or ray at infinity), and by the screen corner for visible points.
        var ratio = (offset.Length() + halfSize.Length()) / near;
        var magnification = Math.Min(_corner, Math.Max(ratio, _sunSlope));
        return near * _allowance / (scale * magnification);
    }
}

/// <summary>Keep the outer corners and UVs of each bent leaf. Only the shadow indices change.</summary>
public sealed class LeafShadowLod
{
    private const int Card = 12;
    private readonly float[] _errors;
    private readonly float[] _limits;

    public LeafShadowLod(ReadOnlySpan<Vector3> vertices, ReadOnlySpan<Vector2> uv, ReadOnlySpan<int> indices,
        float baseY, float height, float windReach)
    {
        _errors = [];
        _limits = [];
        if (indices.IsEmpty || indices.Length % Card != 0 || uv.Length != vertices.Length || !(height > 0)) return;

        // W is the largest possible horizontal bend at each height. All vertices
        // of a tree share one gust and rider impulse (foliage.gdshader).
        var points = new Vector4[vertices.Length];
        for (var i = 0; i < vertices.Length; i++)
        {
            var h = Math.Clamp((vertices[i].Y - baseY) / height, 0, 1);
            points[i] = new(vertices[i], h * h * windReach);
        }

        _errors = new float[indices.Length / Card];
        for (var i = 0; i < _errors.Length; i++)
        {
            _errors[i] = Error(points, uv, indices.Slice(i * Card, Card));
        }

        // A bounded set of shared meshes, built lazily. Include small reductions
        // for species where just a few cards have nearly straight edges.
        var sorted = (float[])_errors.Clone();
        Array.Sort(sorted);
        var limits = new List<float>();
        foreach (var divisor in (ReadOnlySpan<int>)[128, 64, 32, 16, 8, 4, 2, 1])
        {
            var limit = sorted[(sorted.Length - 1) / divisor];
            if (float.IsFinite(limit) && (limits.Count == 0 || limit > limits[^1])) limits.Add(limit);
        }

        _limits = limits.ToArray();
    }

    // Enter at 0.45 px, return to finer detail before exceeding 0.5 px.
    public int Select(float budget, int previous)
    {
        if (!(budget > 0) || !float.IsFinite(budget)) return 0;
        for (var i = _limits.Length; i > 0; i--)
        {
            if (_limits[i - 1] < budget * (i <= previous ? 1f : 0.9f)) return i;
        }

        return 0;
    }

    /// <summary>Compact a copy of the imported index buffer. Preserve unchanged cards in their original order.</summary>
    public int Compact(Span<byte> indices, int stride, int level)
    {
        if (level <= 0 || level > _limits.Length || stride is not (2 or 4) || indices.Length != _errors.Length * Card * stride) return indices.Length;
        var end = 0;
        for (var i = 0; i < _errors.Length; i++)
        {
            var card = indices.Slice(i * Card * stride, Card * stride);
            if (_errors[i] <= _limits[level - 1])
            {
                // Copy through a temporary because the result may overlap the source.
                Collapse(card, stride, indices[end..]);
                end += 6 * stride;
            }
            else
            {
                card.CopyTo(indices[end..]);
                end += card.Length;
            }
        }

        return end;
    }

    private static void Collapse(ReadOnlySpan<byte> card, int stride, Span<byte> output)
    {
        Span<byte> quad = stackalloc byte[6 * stride];
        ReadOnlySpan<int> corners = [0, 8, 11, 0, 4, 8];
        for (var i = 0; i < corners.Length; i++) card.Slice(corners[i] * stride, stride).CopyTo(quad[(i * stride)..]);
        quad.CopyTo(output);
    }

    private static float Error(Vector4[] p, ReadOnlySpan<Vector2> uv, ReadOnlySpan<int> card)
    {
        // The importer's two strips run from A,B through L,R to C,D. Reject
        // unfamiliar topology, seams and nonrectangular UVs.
        int a = card[0], b = card[4], l = card[2], r = card[1], c = card[11], d = card[8];
        if (!card.SequenceEqual([a, r, l, a, b, r, l, r, d, l, d, c])) return float.PositiveInfinity;
        foreach (var index in card)
        {
            if ((uint)index >= (uint)p.Length) return float.PositiveInfinity;
        }

        if (uv[a].X == uv[b].X || uv[a].X != uv[l].X || uv[l].X != uv[c].X ||
            uv[b].X != uv[r].X || uv[r].X != uv[d].X || uv[a].Y != uv[b].Y ||
            uv[l].Y != uv[r].Y || uv[c].Y != uv[d].Y) return float.PositiveInfinity;
        var t = (uv[l].Y - uv[a].Y) / (uv[c].Y - uv[a].Y);
        if (!(t > 0 && t < 1)) return float.PositiveInfinity;

        // The difference is piecewise linear in UV. The only new intersection
        // inside the card is the long diagonal A-D crossing the middle edge L-R.
        var left = p[l] - Vector4.Lerp(p[a], p[c], t);
        var right = p[r] - Vector4.Lerp(p[b], p[d], t);
        var centre = Vector4.Lerp(p[l], p[r], t) - Vector4.Lerp(p[a], p[d], t);
        return Math.Max(Deviation(centre), Math.Max(Deviation(left), Deviation(right)));
    }

    private static float Deviation(Vector4 delta) =>
        new Vector3(delta.X, delta.Y, delta.Z).Length() + Math.Abs(delta.W);
}
