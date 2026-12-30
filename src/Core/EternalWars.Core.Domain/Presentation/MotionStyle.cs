using System.Globalization;
using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

public enum Gait { Walk, Run, Lumber, Trot, Bound, Gallop, Prowl, Crawl, Scuttle, Slither, Soar, Flutter, Hover, Float }

public enum Gesture
{
    Watch, Salute, Brace, Aim, Prayer, Chant, Challenge, Prowl, Sniff, Graze, Roar, Preen,
    Ruffle, Hover, Scan, Coil, Sting, Pulse, Drift, Twitch, March, Sway,
}

public enum AttackForm
{
    Slash, Thrust, Bash, Chop, Crush, Punch, Claw, Bite, Ram, Pounce, Dive, Sting, Lash, Sweep,
    Volley, Hurl, Cast, Gaze, Breath,
}

/// <summary>Period in seconds. Lead places the signature gesture within one idle cycle.
/// BladeLift compensates for the weapon's sculpted resting angle, in radians at contact.</summary>
public readonly record struct MotionStyle(Gait Gait, Gesture Gesture, AttackForm Attack,
    float Period, float Energy, float Weight, float Lead, float BladeLift = 0, Habit Habit = Habit.None)
{
    internal MotionRig? Rig { get; private init; }
    internal TravelProfile? Travel { get; init; }
    internal AttackProfile Action { get; init; }
    internal FootLandmark[]? Feet { get; init; }
    public bool PlantsFeet => Rig?.Ground != null;

    /// <summary>Bind once to the global rest pivots in model space. Body_C defines the unit scale.</summary>
    public MotionStyle Bind(IReadOnlyDictionary<string, Vector3> pivots) =>
        this with { Rig = new MotionRig(pivots, Feet) };
}

/// <summary>Sample one joint without allocating a track or storing playback state on the model.</summary>
public interface ICreatureMovement
{
    JointAngles Rotation(CreatureJoint joint, float side, float offset = 0);
}

/// <summary>Decode rig names once. Keep the left/right gait sign separate from the position
/// of a leg in a row or a head in a fan. The GLB exporter and both views use this order.</summary>
public readonly record struct MotionChannel(CreatureJoint Joint, float Side, float Offset)
{
    public static MotionChannel[] Read(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        var channels = new MotionChannel[names.Count];
        var ranks = new int[names.Count];
        var last = new Dictionary<CreatureJoint, int>();
        for (var i = 0; i < names.Count; ++i)
        {
            var parts = names[i].Split('_');
            var joint = Enum.Parse<CreatureJoint>(parts[0]);
            var side = parts[1] switch
            {
                "L" => -1, "C" => 0, "R" => 1,
                _ => throw new InvalidDataException($"Unknown joint side in {names[i]}"),
            };
            channels[i] = new(joint, side, 0);
            // Separate the two arm rows, and the dragon's front and rear ankles.
            if (parts.Length == 3)
                channels[i] = new(joint, side, parts[2] switch
                {
                    "low" or "rear" or "lower" => -1, "high" or "fore" or "front" or "upper" => 1, _ => 0,
                });
            if (parts.Length == 3 && int.TryParse(parts[2], CultureInfo.InvariantCulture, out var rank))
            {
                ranks[i] = rank;
                last[joint] = Math.Max(last.GetValueOrDefault(joint), rank);
            }
        }

        for (var i = 0; i < channels.Length; ++i)
        {
            var channel = channels[i];
            var count = last.GetValueOrDefault(channel.Joint);
            if (count == 0) continue;
            var offset = channel.Joint is CreatureJoint.Neck or CreatureJoint.Skull or CreatureJoint.Jaw
                ? channel.Side * ranks[i] / count
                : 2f * ranks[i] / count - 1f;
            channels[i] = channel with { Offset = offset };
        }
        return channels;
    }
}
