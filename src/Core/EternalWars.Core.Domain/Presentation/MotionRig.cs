using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Lengths in battle units, measured once from the fitted rest pose of this skin.</summary>
internal sealed class MotionRig
{
    internal GroundRig? Ground { get; }
    internal float Reach { get; }
    internal float WingRate { get; }
    internal float HeadTravel { get; }
    internal float ArmTravel { get; }
    internal bool Quadruped { get; }
    internal bool Tentacles { get; }
    internal bool HasFeet { get; }

    internal MotionRig(IReadOnlyDictionary<string, Vector3> pivots, FootLandmark[]? feet)
    {
        ArgumentNullException.ThrowIfNull(pivots);
        var scale = pivots["Body_C"].Y / .39f;
        if (!(scale > 0)) throw new InvalidDataException("Invalid body height");
        Vector3 Point(string name) => pivots[name] / scale;
        float Span(string a, string b, float fallback) =>
            pivots.ContainsKey(a) && pivots.ContainsKey(b) ? Vector3.Distance(Point(a), Point(b)) : fallback;

        HasFeet = pivots.ContainsKey("Thigh_L") && pivots.ContainsKey("Thigh_R") &&
            pivots.ContainsKey("Shin_L") && pivots.ContainsKey("Shin_R") &&
            pivots.ContainsKey("Hoof_L") && pivots.ContainsKey("Hoof_R");
        if (HasFeet || feet is not null)
            Ground = new GroundRig(pivots, scale, feet);
        Tentacles = pivots.ContainsKey("Thigh_L_0") && pivots.ContainsKey("Gaze_C");
        Quadruped = pivots.ContainsKey("Haunch_L") || pivots.ContainsKey("Foreleg_L");
        var support = pivots.Keys.Where(n => n.StartsWith("Haunch_", StringComparison.Ordinal)
            || n.StartsWith("Foreleg_", StringComparison.Ordinal) || n.StartsWith("Thigh_", StringComparison.Ordinal));
        var height = HasFeet ? Ground!.Legs.Average(leg => leg.Length) :
            support.Select(n => Point(n).Y).DefaultIfEmpty(.56f).Average();
        Reach = Math.Clamp(height / .56f, .62f, 1.32f);

        // A longer lever needs less angular travel for the same tip excursion.
        var wing = Span("Wing_L", "Forewing_L", Span("Shoulder_L", "Wrist_L", Span("HaloWing_L", "Forewing_L", .36f)));
        WingRate = Math.Clamp(MathF.Sqrt(.36f / Math.Max(.08f, wing)), .76f, 1.23f);
        var head = Span("Neck_C", "Skull_C", Span("Bite_C", "Skull_C", Span("Spine_C", "Skull_C", .34f)));
        HeadTravel = Math.Clamp(.34f / Math.Max(.12f, head), .62f, 1.16f);
        var arm = Span("UpperArm_R", "Elbow_R", Span("Fist_R", "Forearm_R", .16f));
        ArmTravel = Math.Clamp(.16f / Math.Max(.08f, arm), .74f, 1.22f);
    }
}
