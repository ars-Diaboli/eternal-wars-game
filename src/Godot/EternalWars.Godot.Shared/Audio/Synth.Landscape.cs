using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Godot.Shared.Audio;

internal static partial class Synth
{
    // One mono recording per family, built once on the library worker. The machine periods
    // follow the sail and paddle rates in mill_turn. Unequal lengths keep neighbouring
    // sources from repeating the same phrase together.
    private static float[] Landscape(AmbienceBed bed, Random random)
    {
        var seconds = bed switch
        {
            AmbienceBed.Windmill => MathF.Tau / .38f,
            AmbienceBed.WaterWheel => MathF.Tau / .54f,
            AmbienceBed.Settlement => 26.3f,
            AmbienceBed.Scree => 29.7f,
            AmbienceBed.Hammer => 23.6f,
            AmbienceBed.Magic => 19.8f,
            _ => 13.2f + (random.NextSingle() * 4f),
        };

        const float overlap = .72f;
        var length = (int)(seconds * Rate);
        var track = new float[length + (int)(overlap * Rate)];
        float Draw(float low, float high) => low + ((high - low) * random.NextSingle());

        // Sum short events directly into the bed. Long delayed zero-padded copies would
        // cost more memory than the whole loop for each strike in a hammering phrase.
        void Put(float at, float[] sound, float gain = 1f)
        {
            var start = (int)(at * Rate);
            var count = Math.Min(track.Length - start, sound.Length);
            for (var i = 0; i < count; i++)
            {
                track[start + i] += sound[i] * gain;
            }
        }

        // Two moving bands of air or water. One-pole differences keep the hiss soft
        // and the bottom clear for the music. Gusts swell over several seconds.
        void Wash(float low, float high, float depth, float gain)
        {
            var a = 0f;
            var b = 0f;
            var phase = Draw(0, MathF.Tau);
            for (var i = 0; i < track.Length; i++)
            {
                var t = i / (float)Rate;
                var gust = (.32f * MathF.Sin(.89f * t + phase)) + (.19f * MathF.Sin(2.48f * t)) + (.09f * MathF.Cos(5.2f * t));
                var n = Draw(-1f, 1f);
                a += (n - a) * low;
                b += (n - b) * high * (1f + (.35f * gust));
                track[i] += (b - a) * gain * (1f + (gust * depth));
            }
        }

        void Bubbles(float pitch, float every)
        {
            for (var t = .05f; t < seconds + overlap; t += every * Draw(.22f, 1.8f))
            {
                var f = pitch * Draw(.46f, 1.9f);
                var time = Draw(.026f, .103f);
                var bubble = Sweep(time, f, f * Draw(1.09f, 1.51f), Wave.Sine, Draw(.035f, .136f));
                Put(t, Shape(bubble, s => MathF.Exp(-3f * s / time)));
            }
        }

        switch (bed)
        {
            case AmbienceBed.River:
                Wash(.037f, .22f, .53f, .28f);
                Wash(.15f, .55f, .84f, .075f);
                Bubbles(760f, .062f);
                break;
            case AmbienceBed.Waterfall:
                Wash(.006f, .074f, .41f, .91f);
                Wash(.07f, .58f, .32f, .125f);
                break;
            case AmbienceBed.WaterWheel:
                Wash(.035f, .19f, .6f, .21f);
                for (var i = 0; i <= 16; i++)
                {
                    var at = .12f + (i * seconds / 16);
                    Put(at, Thud(.15f, 350f, random, Draw(.27f, .42f)));
                    Put(at + .06f, Whoosh(.41f, 740f, 1870f, random, Draw(.033f, .068f)));
                    if (i % 4 == 2)
                    {
                        Put(at, Knock(.17f, 343f, random, .24f));
                    }
                }

                Bubbles(580f, .11f);
                break;
            case AmbienceBed.Windmill:
                Wash(.018f, .071f, 1.25f, .23f);
                for (var i = 0; i < 4; i++)
                {
                    var at = .84f + (i * seconds / 4);
                    Put(at, Whoosh(1.94f, 133f, 435f, random, .11f));
                    // A loaded wooden bearing slips in little steps, then settles.
                    var f = Draw(132f, 195f);
                    for (var j = 0; j < 11; j++)
                    {
                        var slip = at + .85f + (.022f * j) + (.0021f * j * j);
                        Put(slip, Knock(.106f, f + (j * 7), random, .145f * MathF.Sin((j + 1) * MathF.PI / 12)));
                    }

                    Put(at + 1.45f, Thud(.25f, 182f, random, .3f));
                }

                break;
            case AmbienceBed.Settlement:
                Wash(.024f, .103f, 1.1f, .17f);
                // A cart crosses the cobbles. A bell answers from inside the walls.
                for (var i = 0; i < 38; i++)
                {
                    var at = 2f + (i * .24f) + Draw(0f, .074f);
                    var scale = MathF.Sin(i * MathF.PI / 38);
                    Put(at, Thud(.22f, 220f, random, .38f * scale));
                    Put(at + .09f, Knock(.093f, Draw(340f, 490f), random, .084f * scale));
                }

                var bell = Bell(3.8f, 391f, .24f);
                Put(14f, bell);
                Put(16.65f, bell, .72f);
                Put(21.3f, Knock(.29f, 254f, random, .19f));
                break;
            case AmbienceBed.Hammer:
                Wash(.012f, .081f, 1f, .095f);
                for (var at = .7f; at < seconds - 3f; at += Draw(3.5f, 6f))
                {
                    var blows = random.Next(2, 5);
                    for (var i = 0; i < blows; i++)
                    {
                        var hit = at + (i * .58f) + Draw(0f, .09f);
                        var strike = Mix(Thud(.182f, 385f, random, .46f), Clang(.74f, random, .33f));
                        Put(hit, strike);
                        Put(hit + .143f, strike, .24f);
                        Put(hit + .326f, strike, .09f);
                    }
                }

                break;
            case AmbienceBed.Magic:
                Wash(.014f, .062f, .87f, .095f);
                foreach (var pitch in new[] { 146.83f, 220f, 293.9f, 440.3f })
                {
                    var note = Tone(6.7f, pitch, Wave.Sine, .071f, attack: 2f);
                    Put(Draw(.3f, seconds - 6.7f), Shape(note, t => MathF.Sin(t * MathF.PI / 6.7f)));
                    Put(Draw(1f, seconds - 4f), Ping(3.6f, pitch * 4f, .047f));
                }

                break;
            case AmbienceBed.Leaves:
                Wash(.06f, .25f, 1.3f, .26f);
                for (var at = .07f; at < seconds; at += Draw(.08f, .51f))
                {
                    Put(at, Whoosh(Draw(.12f, .67f), Draw(510f, 1560f), 2850f, random, Draw(.018f, .066f)));
                }

                break;
            case AmbienceBed.Sand:
                Wash(.03f, .13f, 1.46f, .29f);
                Wash(.28f, .74f, 1.5f, .065f);
                Put(3.4f, Whoosh(4.5f, 425f, 195f, random, .055f));
                break;
            case AmbienceBed.Scree:
                Wash(.011f, .059f, 1.4f, .4f);
                Put(4f, Whoosh(7f, 240f, 137f, random, .11f));
                Put(17f, Rumble(4.3f, random, .15f));
                for (var i = 0; i < 18; i++)
                {
                    Put(17.2f + Draw(.1f, 3.8f), Knock(.21f, Draw(160f, 890f), random, Draw(.045f, .15f)));
                }

                break;
            case AmbienceBed.Lava:
                Wash(.004f, .033f, .79f, .58f);
                Bubbles(138f, .26f);
                Put(3.4f, Rumble(5.2f, random, .35f));
                Put(5.1f, Crackle(2.8f, random, .14f));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(bed));
        }

        var loop = Loop(track, length, track.Length - length);
        // Keep steady water and winds under the score while leaving headroom for transients.
        var rms = MathF.Sqrt(loop.Average(x => x * x));
        var target = bed is AmbienceBed.Waterfall or AmbienceBed.Hammer or AmbienceBed.WaterWheel ? .068f : .048f;
        var trim = Math.Min(1.45f, target / Math.Max(.001f, rms));
        for (var i = 0; i < loop.Length; i++)
        {
            loop[i] *= trim;
        }

        return loop;
    }
}
