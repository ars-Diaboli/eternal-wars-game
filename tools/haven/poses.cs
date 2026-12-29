#:property PublishAot=false
#:project ../../src/Core/EternalWars.Core.Data/EternalWars.Core.Data.csproj
using System.Numerics;
using System.Text.Json;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Presentation;

// Sample the live joint functions for portable clips. The battle still drives these joints
// directly, so the timing can follow distance, facing and the exact instant of impact.
if (args.Length != 2) throw new ArgumentException("Expected a destination path and a rig manifest.");
var rigs = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, float[]>>>(File.ReadAllBytes(args[1]))!;
var library = CreatureCatalog.Default.All.Where(c => rigs.ContainsKey(c.Id.Value)).ToDictionary(c => c.Id.Value,
    c => new { size = c.Size.ToString(), c.IsRanged, c.IsFlying, clips = Clips(c, rigs[c.Id.Value]) });
var joints = Enum.GetNames<CreatureJoint>();
File.WriteAllBytes(args[0], JsonSerializer.SerializeToUtf8Bytes(new { joints, library }));

static IEnumerable<object> Clips(CreatureDefinition actor, Dictionary<string, float[]> rig)
{
    var names = rig.Keys.ToArray();
    var style = MotionStyles.For(actor.Id.Value).Bind(rig.ToDictionary(p => p.Key, p => new Vector3(p.Value)));
    var strike = BattleMotion.Strike(actor);
    var channels = MotionChannel.Read(names);
    yield return Clip("idle", style.Period, 80, u =>
    {
        var rest = new CreatureRest(style, u, actor.IsFlying);
        return new(rest, Lift: rest.Lift);
    });
    yield return Clip("travel", .60f, 36, u =>
    {
        var move = new CreatureTravel(style, u, 1.5f, .60f, actor.IsFlying);
        return new(move, Lift: move.Lift, Sway: move.Sway);
    });
    yield return Clip("strike", .45f, 30, u =>
    {
        var recover = u > 16f / 30;
        var t = recover ? (u * 30 - 16) / 14 : u * 30 / 16;
        var pose = recover ? strike.Recover(t) : strike.Approach(t);
        return new(new CreatureAttack(style, pose, t, recover, false), pose.Reach, pose.Lift);
    });
    yield return Clip("hit", .24f, 16, u => Reaction(u, false));
    yield return Clip("defeat", .30f, 20, u => Reaction(u, true));
    if (actor.IsRanged)
        yield return Clip("shot", .36f, 24, u =>
        {
            var release = u > 1f / 3;
            var t = release ? (u * 3 - 1) / 2 : u * 3;
            var brace = release ? BattleMotion.Arc(t) * .6f - (1 - t) : -t;
            var shot = new CreatureAttack(style, default, t, release, true);
            return new(shot, .055f * brace, Pull: shot.Pull);
        });

    Frame Reaction(float u, bool fatal)
    {
        var hit = new CreatureReaction(style, u, fatal);
        return new(hit, hit.Reach, hit.Lift);
    }

    object Clip(string name, float seconds, int steps, Func<float, Frame> sample)
    {
        var frames = Enumerable.Range(0, steps + 1).Select(i => sample((float)i / steps)).ToArray();
        var rotations = new Dictionary<string, float[][]>();
        for (var i = 0; i < names.Length; ++i)
        {
            var keys = frames.Select(f => f.Rotation(channels[i])).ToArray();
            if (keys.Any(q => q != Quaternion.Identity))
                rotations.Add(names[i], keys.Select(q => new[] { q.X, q.Y, q.Z, q.W }).ToArray());
        }
        return new
        {
            name, rotations,
            times = Enumerable.Range(0, steps + 1).Select(i => seconds * i / steps),
            body = frames.Select(f => new[] { f.Reach, f.Lift, f.Sway }),
            pull = frames.Select(f => f.Pull),
        };
    }
}

readonly record struct Frame(ICreatureMovement Motion, float Reach = 0, float Lift = 0, float Sway = 0, float Pull = 0)
{
    public Quaternion Rotation(MotionChannel channel)
    {
        var a = Motion.Rotation(channel.Joint, channel.Side, channel.Offset);
        // Same Y, X, Z order as Godot's Quaternion.FromEuler.
        return Quaternion.CreateFromYawPitchRoll(a.Yaw, a.Roll, a.Pitch);
    }
}
