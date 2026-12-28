#:property PublishAot=false
#:project ../../src/Core/EternalWars.Core.Data/EternalWars.Core.Data.csproj
using System.Numerics;
using System.Text.Json;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Presentation;

// Sample the live joint functions for portable clips. The battle still drives these joints
// directly, so the timing can follow distance, facing and the exact instant of impact.
if (args.Length != 1) throw new ArgumentException("Expected a destination path for the pose library.");
var library = CreatureCatalog.Default.All.ToDictionary(c => c.Id.Value,
    c => new { size = c.Size.ToString(), c.IsRanged, c.IsFlying, clips = Clips(c) });
var joints = Enum.GetNames<CreatureJoint>();
File.WriteAllBytes(args[0], JsonSerializer.SerializeToUtf8Bytes(new { joints, library }));

static IEnumerable<object> Clips(CreatureDefinition actor)
{
    var strike = BattleMotion.Strike(actor);
    yield return Clip("idle", 2.4f, 24, u => new(default,
        Lift: actor.Id.Value.StartsWith("haven.", StringComparison.Ordinal) ? 0 : .012f * Wave(u), Breath: Wave(u)));
    yield return Clip("travel", .60f, 24, u =>
    {
        var fly = actor.IsFlying;
        var step = fly ? CreaturePose.Wingbeat(u, .60f) : Wave(u);
        var pose = new CreaturePose(Turn: .14f * step, Stride: fly ? 0 : step,
            Beat: fly ? .95f * step : 0, Glide: fly ? BattleMotion.Arc(u) : 0);
        return new(pose, Lift: fly ? BattleMotion.Flight(1.5f, u) : .058f * Math.Abs(step));
    });
    yield return Clip("strike", .45f, 15, u =>
    {
        // The eighth interval ends at contact, .24 s into the attack.
        var s = u <= 8f / 15 ? strike.Approach(u * 15 / 8) : strike.Recover((u * 15 - 8) / 7);
        return new(new(Turn: s.Turn, Beat: s.Stroke, Strike: s.Drive), s.Reach, s.Lift);
    });
    yield return Clip("hit", .24f, 8, u =>
    {
        var force = BattleMotion.Arc(u);
        return new(new(Turn: -.43f * force, Flinch: force), -.095f * force);
    });
    yield return Clip("defeat", .42f, 14, u => new(new(Fall: u), -.32f * u, -.15f * u * u));
    if (actor.IsRanged)
        yield return Clip("shot", .36f, 18, u =>
        {
            // Six frames to full draw, three for the string to snap forward.
            var release = Math.Max(0, (u * 18 - 6) / 12);
            var aim = release > 0 ? 1 - release : u * 3;
            var brace = release > 0 ? BattleMotion.Arc(release) * .6f - aim : -aim;
            return new(CreaturePose.Shot(aim, release > 0), .055f * brace);
        });
}

static float Wave(float u) => u == 1 ? 0 : MathF.Sin(MathF.Tau * u);

static object Clip(string name, float seconds, int steps, Func<float, Frame> sample)
{
    var frames = Enumerable.Range(0, steps + 1).Select(i => sample((float)i / steps)).ToArray();
    var rotations = new Dictionary<string, float[][]>();
    foreach (var joint in Enum.GetValues<CreatureJoint>())
        foreach (var side in new[] { -1, 0, 1 })
        {
            var keys = frames.Select(f => f.Rotation(joint, side)).ToArray();
            if (keys.Any(q => q != Quaternion.Identity))
                rotations.Add($"{joint}_{"LCR"[side + 1]}", keys.Select(q => new[] { q.X, q.Y, q.Z, q.W }).ToArray());
        }
    return new
    {
        name, rotations,
        times = Enumerable.Range(0, steps + 1).Select(i => seconds * i / steps),
        body = frames.Select(f => new[] { f.Reach, f.Lift, 0 }),
        pull = frames.Select(f => f.Pose.Pull),
    };
}

readonly record struct Frame(CreaturePose Pose, float Reach = 0, float Lift = 0, float Breath = 0)
{
    public Quaternion Rotation(CreatureJoint joint, int side)
    {
        var a = Pose.Rotation(joint, side);
        // Idle breathing and the final topple live outside the skeleton in the game.
        var pitch = joint switch
        {
            CreatureJoint.Body => 1.24f * Pose.Fall,
            CreatureJoint.Spine or CreatureJoint.Rider or CreatureJoint.Neck => .033f * Breath,
            CreatureJoint.Skull => -.018f * Breath,
            _ => 0,
        };
        // Same Y, X, Z order as Godot's Quaternion.FromEuler.
        return Quaternion.CreateFromYawPitchRoll(a.Yaw, a.Roll, a.Pitch + pitch);
    }
}
