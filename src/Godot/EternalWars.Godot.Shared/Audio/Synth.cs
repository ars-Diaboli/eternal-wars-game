using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Godot.Shared.Audio;

/// <summary>
/// The stand-in sounds (ADR-486): every cue, music mood and ambient loop made from sine waves and filtered noise, so the game sounds before its
/// recorded sounds exist; a file in the audio folder takes a stand-in's place (<see cref="SoundLibrary"/>). Mono samples −1…1 at
/// <see cref="Rate"/>. Its noise comes from its own fixed seed, never from the game's randomness.
/// </summary>
internal static partial class Synth
{
    public const int Rate = 22050;

    /// <summary>The samples of a cue.</summary>
    public static float[] Cue(SoundCue cue)
    {
        var random = new Random(1000 + (int)cue);
        return cue switch
        {
            SoundCue.Step => Mix(Thud(0.07f, 180f, random, 0.5f), Delay(Thud(0.06f, 240f, random, 0.35f), 0.09f)),
            SoundCue.Coins => Mix([.. Enumerable.Range(0, 6).Select(i => Delay(Ping(0.25f, 2600f + (random.NextSingle() * 1800f), 0.35f), i * 0.045f))]),
            SoundCue.Pickup => Arpeggio([660f, 880f, 1320f], 0.08f, 0.22f, 0.35f),
            SoundCue.Chest => Mix(Sweep(0.35f, 220f, 140f, Wave.Saw, 0.12f), Delay(Arpeggio([880f, 1108f, 1320f, 1760f], 0.06f, 0.4f, 0.3f), 0.25f)),
            SoundCue.Artifact => Tremolo(Chord([523f, 659f, 784f, 1046f], 1.1f, 0.22f, attack: 0.05f), 7f, 0.4f),
            SoundCue.Flag => Mix(Whoosh(0.45f, 400f, 1800f, random, 0.35f), Delay(Thud(0.12f, 120f, random, 0.5f), 0.32f)),
            SoundCue.Build => Mix([.. Enumerable.Range(0, 3).Select(i => Delay(Knock(0.09f, 900f + (i * 120f), random, 0.5f), i * 0.16f))]),
            SoundCue.Recruit => Mix(Drum(0.3f, 110f, 0.7f), Delay(Drum(0.3f, 90f, 0.6f), 0.18f), Delay(Drum(0.4f, 110f, 0.7f), 0.36f)),
            SoundCue.LevelUp => Fanfare([523f, 659f, 784f, 1046f], 0.12f, 0.7f, 0.3f),
            SoundCue.Learn => Mix(Arpeggio([784f, 988f, 1175f, 1568f], 0.07f, 0.5f, 0.22f), Whoosh(0.6f, 3000f, 6000f, random, 0.08f)),
            SoundCue.Dig => Mix(Thud(0.12f, 90f, random, 0.6f), Delay(Whoosh(0.2f, 300f, 800f, random, 0.25f), 0.05f), Delay(Thud(0.12f, 80f, random, 0.5f), 0.35f)),
            SoundCue.Teleport => Vibrato(Sweep(0.6f, 300f, 1500f, Wave.Sine, 0.3f), 9f, 0.03f),
            SoundCue.MapSpell => Mix(Chord([659f, 988f, 1318f], 0.8f, 0.15f, attack: 0.08f), Whoosh(0.8f, 2000f, 5000f, random, 0.08f)),
            SoundCue.Visit => Bell(0.9f, 880f, 0.3f),
            SoundCue.Hire => Mix(Horn(0.35f, 392f, 0.25f), Delay(Horn(0.55f, 523f, 0.25f), 0.3f)),
            SoundCue.DayStart => Bell(1.2f, 660f, 0.22f),
            SoundCue.WeekStart => Mix(Bell(1.4f, 523f, 0.25f), Delay(Bell(1.4f, 659f, 0.22f), 0.3f), Delay(Bell(1.8f, 784f, 0.22f), 0.6f)),
            SoundCue.TurnStart => Mix(Horn(0.3f, 440f, 0.22f), Delay(Horn(0.6f, 587f, 0.22f), 0.25f)),
            SoundCue.BattleStart => Mix(Vibrato(Horn(1.1f, 220f, 0.35f), 5f, 0.01f), Delay(Vibrato(Horn(0.9f, 330f, 0.25f), 5f, 0.01f), 0.45f), Drum(0.5f, 70f, 0.6f)),
            SoundCue.Strike => Mix(Whoosh(0.08f, 2000f, 5000f, random, 0.4f), Clang(0.3f, random, 0.35f)),
            SoundCue.Shot => Whoosh(0.22f, 1800f, 600f, random, 0.4f),
            SoundCue.Death => Mix(Thud(0.2f, 70f, random, 0.6f), Sweep(0.5f, 300f, 90f, Wave.Triangle, 0.2f)),
            SoundCue.Heal => Mix(Arpeggio([523f, 784f, 1046f], 0.09f, 0.6f, 0.2f), Whoosh(0.7f, 2500f, 5000f, random, 0.06f)),
            SoundCue.Morale => Fanfare([440f, 554f, 659f], 0.08f, 0.35f, 0.25f),
            SoundCue.FireSpell => Mix(Crackle(0.8f, random, 0.35f), Rumble(0.8f, random, 0.4f)),
            SoundCue.WaterSpell => Mix([.. Enumerable.Range(0, 8).Select(i => Delay(Sweep(0.09f, 300f + (random.NextSingle() * 500f), 900f + (random.NextSingle() * 600f), Wave.Sine, 0.22f), i * 0.06f))]),
            SoundCue.AirSpell => Whoosh(0.8f, 600f, 4000f, random, 0.35f),
            SoundCue.EarthSpell => Mix(Rumble(0.9f, random, 0.6f), Delay(Thud(0.25f, 60f, random, 0.5f), 0.1f)),
            SoundCue.Spell => Mix(Chord([587f, 880f, 1175f], 0.7f, 0.18f, attack: 0.05f), Whoosh(0.7f, 2500f, 6000f, random, 0.1f)),
            SoundCue.Resisted => Mix(Knock(0.12f, 300f, random, 0.4f), Sweep(0.25f, 500f, 250f, Wave.Square, 0.08f)),
            SoundCue.Victory => Fanfare([392f, 523f, 659f, 784f, 1046f], 0.14f, 1.1f, 0.3f),
            SoundCue.Defeat => Fanfare([440f, 415f, 349f, 330f], 0.22f, 1.2f, 0.25f, minor: true),
            SoundCue.GameWon => Mix(Fanfare([392f, 523f, 659f, 784f, 1046f, 1318f], 0.16f, 2f, 0.3f), Delay(Chord([523f, 659f, 784f, 1046f], 2.2f, 0.18f, attack: 0.2f), 0.9f)),
            SoundCue.GameLost => Mix(Fanfare([440f, 392f, 349f, 294f, 262f], 0.3f, 2f, 0.25f, minor: true), Delay(Chord([220f, 262f, 330f], 2.4f, 0.15f, attack: 0.4f), 1.2f)),
            SoundCue.Click => Ping(0.03f, 1800f, 0.25f),
            SoundCue.Hover => Ping(0.02f, 2600f, 0.08f),
            SoundCue.Open => Whoosh(0.18f, 500f, 1500f, random, 0.18f),
            SoundCue.Close => Whoosh(0.16f, 1400f, 500f, random, 0.16f),
            SoundCue.Refused => Mix(Tone(0.09f, 140f, Wave.Square, 0.12f), Delay(Tone(0.12f, 120f, Wave.Square, 0.12f), 0.12f)),
            _ => Ping(0.05f, 1000f, 0.2f),
        };
    }

    /// <summary>A stand-in piece of music for <paramref name="mood"/>: soft chords, a loop of about twenty seconds.</summary>
    public static float[] Music(MusicMood mood)
    {
        // (chord roots and their quality, seconds a chord, a slow pulse)
        var (chords, seconds, pulse) = mood switch
        {
            MusicMood.Menu => ((float[][])[[220f, 277f, 330f], [185f, 233f, 277f], [147f, 185f, 220f], [165f, 208f, 247f]], 5f, 0f),
            MusicMood.Adventure => ([[262f, 330f, 392f], [220f, 262f, 330f], [175f, 220f, 262f], [196f, 247f, 294f]], 4.5f, 0f),
            MusicMood.Underground => ([[147f, 175f, 220f], [139f, 165f, 208f], [131f, 156f, 196f], [139f, 175f, 208f]], 5.5f, 0f),
            MusicMood.Town => ([[294f, 370f, 440f], [247f, 294f, 370f], [196f, 247f, 294f], [220f, 277f, 330f]], 4f, 0f),
            MusicMood.Battle => ([[220f, 262f, 330f], [196f, 233f, 294f], [175f, 220f, 262f], [165f, 208f, 247f]], 2.5f, 2.4f),
            MusicMood.Victory => ([[262f, 330f, 392f], [349f, 440f, 523f], [392f, 494f, 587f], [262f, 330f, 392f]], 2.5f, 0f),
            _ => ([[220f, 262f, 330f], [175f, 208f, 262f], [147f, 175f, 220f], [165f, 196f, 247f]], 3f, 0f), // defeat
        };

        var length = (int)(chords.Length * seconds * Rate);
        var samples = new float[length];
        for (var c = 0; c < chords.Length; c++)
        {
            var start = (int)(c * seconds * Rate);
            var notes = chords[c].Append(chords[c][0] / 2f).ToArray(); // the bass an octave down
            var count = (int)((seconds + 1.5f) * Rate); // each chord rings into the next
            for (var i = 0; i < count; i++)
            {
                var t = i / (float)Rate;
                var envelope = Math.Min(1f, t / 1.2f) * Math.Clamp((seconds + 1.5f - t) / 1.5f, 0f, 1f);
                var pulsing = pulse > 0f ? 0.6f + (0.4f * MathF.Pow(MathF.Max(0f, MathF.Sin(t * MathF.PI * pulse)), 4f)) : 1f;
                var value = 0f;
                foreach (var f in notes)
                {
                    value += MathF.Sin(2f * MathF.PI * f * t) + (0.35f * MathF.Sin(2f * MathF.PI * f * 1.003f * t)) + (0.12f * MathF.Sin(4f * MathF.PI * f * t));
                }

                samples[(start + i) % length] += value * envelope * pulsing * 0.06f;
            }
        }

        return Normalize(samples, 0.45f);
    }

    /// <summary>A seamless ambient loop for <paramref name="bed"/>. Synthesize past the join for a real overlap.</summary>
    public static float[] Ambience(AmbienceBed bed)
    {
        var random = new Random(500 + (int)bed);
        if (!Core.Domain.Presentation.Ambience.Regional.Contains(bed))
        {
            return Landscape(bed, random);
        }

        const float seconds = 12.6f;
        const int length = 12 * Rate;
        var samples = bed switch
        {
            AmbienceBed.Meadow => Mix(Breeze(seconds, random, 0.12f), Birds(seconds, random, 9, 2400f, 0.12f)),
            AmbienceBed.Forest => Mix(Breeze(seconds, random, 0.18f, cutoff: 0.03f), Birds(seconds, random, 5, 1600f, 0.1f), Knocks(seconds, random)),
            AmbienceBed.Wind => Gusts(seconds, random, 0.4f),
            AmbienceBed.Surf => Waves(seconds, random, 0.45f),
            AmbienceBed.Marsh => Mix(Croaks(seconds, random), Breeze(seconds, random, 0.06f), Buzz(seconds, random, 0.04f)),
            AmbienceBed.Embers => Mix(Crackle(seconds, random, 0.18f), Rumble(seconds, random, 0.3f)),
            AmbienceBed.Cave => Mix(Hum(seconds, 0.07f), Drips(seconds, random), Rumble(seconds, random, 0.12f)),
            _ => Crickets(seconds, random),
        };

        return Loop(samples, length, (int)(0.6f * Rate));
    }

    // ---- building blocks -------------------------------------------------------------------------------------------------------------

    private enum Wave
    {
        Sine,
        Square,
        Saw,
        Triangle,
    }

    private static float Osc(Wave wave, float phase)
    {
        var p = phase - MathF.Floor(phase);
        return wave switch
        {
            Wave.Square => p < 0.5f ? 0.6f : -0.6f,
            Wave.Saw => (2f * p) - 1f,
            Wave.Triangle => 1f - (4f * MathF.Abs(p - 0.5f)),
            _ => MathF.Sin(2f * MathF.PI * p),
        };
    }

    private static float[] Tone(float seconds, float frequency, Wave wave, float gain, float attack = 0.005f)
    {
        var samples = new float[(int)(seconds * Rate)];
        for (var i = 0; i < samples.Length; i++)
        {
            var t = i / (float)Rate;
            samples[i] = Osc(wave, frequency * t) * gain * Envelope(t, seconds, attack);
        }

        return samples;
    }

    private static float[] Sweep(float seconds, float from, float to, Wave wave, float gain)
    {
        var samples = new float[(int)(seconds * Rate)];
        var phase = 0f;
        for (var i = 0; i < samples.Length; i++)
        {
            var t = i / (float)Rate;
            phase += (from + ((to - from) * t / seconds)) / Rate;
            samples[i] = Osc(wave, phase) * gain * Envelope(t, seconds, 0.01f);
        }

        return samples;
    }

    private static float[] Ping(float seconds, float frequency, float gain)
    {
        var samples = new float[(int)(seconds * Rate)];
        for (var i = 0; i < samples.Length; i++)
        {
            var t = i / (float)Rate;
            samples[i] = MathF.Sin(2f * MathF.PI * frequency * t) * gain * MathF.Exp(-t * 6f / seconds) * Math.Min(1f, t * 2000f);
        }

        return samples;
    }

    private static float[] Bell(float seconds, float frequency, float gain)
    {
        float[] partials = [1f, 2.76f, 5.4f, 8.93f];
        float[] weights = [1f, 0.45f, 0.25f, 0.12f];
        var samples = new float[(int)(seconds * Rate)];
        for (var i = 0; i < samples.Length; i++)
        {
            var t = i / (float)Rate;
            var value = 0f;
            for (var p = 0; p < partials.Length; p++)
            {
                value += MathF.Sin(2f * MathF.PI * frequency * partials[p] * t) * weights[p] * MathF.Exp(-t * (3f + (p * 2f)) / seconds);
            }

            samples[i] = value * gain * 0.6f * Math.Min(1f, t * 1000f);
        }

        return samples;
    }

    private static float[] Horn(float seconds, float frequency, float gain)
    {
        var samples = new float[(int)(seconds * Rate)];
        for (var i = 0; i < samples.Length; i++)
        {
            var t = i / (float)Rate;
            var value = MathF.Sin(2f * MathF.PI * frequency * t) + (0.5f * MathF.Sin(4f * MathF.PI * frequency * t)) + (0.25f * MathF.Sin(6f * MathF.PI * frequency * t))
                + (0.12f * MathF.Sin(8f * MathF.PI * frequency * t));
            samples[i] = value * 0.5f * gain * Envelope(t, seconds, 0.05f);
        }

        return samples;
    }

    private static float[] Drum(float seconds, float frequency, float gain)
    {
        var samples = new float[(int)(seconds * Rate)];
        var phase = 0f;
        for (var i = 0; i < samples.Length; i++)
        {
            var t = i / (float)Rate;
            phase += frequency * (1f + (2f * MathF.Exp(-t * 30f))) / Rate;
            samples[i] = MathF.Sin(2f * MathF.PI * phase) * gain * MathF.Exp(-t * 9f);
        }

        return samples;
    }

    private static float[] Thud(float seconds, float cutoffHz, Random random, float gain) =>
        Shape(LowPass(Noise(seconds, random), cutoffHz / Rate * 6f), t => MathF.Exp(-t * 6f / seconds) * gain * 2.2f);

    private static float[] Knock(float seconds, float frequency, Random random, float gain) =>
        Mix(Shape(BandPass(Noise(seconds, random), frequency), t => MathF.Exp(-t * 7f / seconds) * gain * 2.5f), Ping(seconds, frequency * 0.5f, gain * 0.4f));

    private static float[] Clang(float seconds, Random random, float gain)
    {
        float[] partials = [1f, 2.4f, 3.9f, 5.3f];
        var root = 900f + (random.NextSingle() * 300f);
        return Mix([.. partials.Select((p, i) => Ping(seconds, root * p, gain / (i + 1.5f)))]);
    }

    private static float[] Whoosh(float seconds, float fromHz, float toHz, Random random, float gain)
    {
        var noise = Noise(seconds, random);
        var samples = new float[noise.Length];
        var (low, band) = (0f, 0f);
        for (var i = 0; i < noise.Length; i++)
        {
            var t = i / (float)Rate;
            var f = 2f * MathF.Sin(MathF.PI * Math.Min(0.45f, (fromHz + ((toHz - fromHz) * t / seconds)) / Rate));
            low += f * band;
            var high = noise[i] - low - (0.6f * band);
            band += f * high;
            samples[i] = band * gain * 1.5f * MathF.Sin(MathF.PI * Math.Min(1f, t / seconds));
        }

        return samples;
    }

    private static float[] Crackle(float seconds, Random random, float gain)
    {
        var samples = new float[(int)(seconds * Rate)];
        for (var i = 0; i < samples.Length; i++)
        {
            if (random.NextSingle() < 0.0025f)
            {
                var pop = random.NextSingle() * gain;
                for (var k = 0; k < 60 && i + k < samples.Length; k++)
                {
                    samples[i + k] += ((random.NextSingle() * 2f) - 1f) * pop * MathF.Exp(-k / 10f);
                }
            }
        }

        return samples;
    }

    private static float[] Rumble(float seconds, Random random, float gain) =>
        Shape(LowPass(LowPass(Noise(seconds, random), 0.01f), 0.02f), t => gain * 6f * Math.Min(1f, t * 4f) * Math.Min(1f, (seconds - t) * 3f));

    private static float[] Breeze(float seconds, Random random, float gain, float cutoff = 0.05f) =>
        Shape(LowPass(Noise(seconds, random), cutoff), t => gain * (2.5f + MathF.Sin(t * 0.9f) + (0.5f * MathF.Sin(t * 2.3f))));

    private static float[] Gusts(float seconds, Random random, float gain) =>
        Shape(BandPass(Noise(seconds, random), 500f, 0.08f), t => gain * (0.6f + (0.4f * MathF.Sin((t / seconds) * 2f * MathF.PI * 2f)) + (0.2f * MathF.Sin(t * 3.1f))));

    private static float[] Waves(float seconds, Random random, float gain) =>
        Shape(LowPass(Noise(seconds, random), 0.08f), t =>
        {
            var swell = (t / seconds * 2f) % 1f; // two waves a loop
            return gain * 3f * (0.25f + (0.75f * MathF.Pow(MathF.Sin(MathF.PI * swell), 3f)));
        });

    private static float[] Birds(float seconds, Random random, int count, float pitch, float gain)
    {
        var parts = new List<float[]> { new float[(int)(seconds * Rate)] };
        for (var b = 0; b < count; b++)
        {
            var at = random.NextSingle() * (seconds - 0.6f);
            var f = pitch * (0.8f + (random.NextSingle() * 0.6f));
            var notes = 2 + random.Next(4);
            for (var n = 0; n < notes; n++)
            {
                parts.Add(Delay(Sweep(0.07f, f * 1.2f, f * 0.9f, Wave.Sine, gain), at + (n * 0.09f)));
            }
        }

        return Mix([.. parts]);
    }

    private static float[] Knocks(float seconds, Random random)
    {
        var at = random.NextSingle() * (seconds - 1.5f);
        return Mix(new float[(int)(seconds * Rate)], Mix([.. Enumerable.Range(0, 6).Select(i => Delay(Knock(0.04f, 1400f, random, 0.1f), at + (i * 0.07f)))]));
    }

    private static float[] Croaks(float seconds, Random random)
    {
        var parts = new List<float[]> { new float[(int)(seconds * Rate)] };
        for (var c = 0; c < 7; c++)
        {
            var at = random.NextSingle() * (seconds - 0.5f);
            parts.Add(Delay(Tremolo(Tone(0.25f, 140f + (random.NextSingle() * 60f), Wave.Saw, 0.07f), 28f, 0.9f), at));
        }

        return Mix([.. parts]);
    }

    private static float[] Buzz(float seconds, Random random, float gain) =>
        Shape(BandPass(Noise(seconds, random), 3500f, 0.05f), t => gain * (0.6f + (0.4f * MathF.Sin(t * 1.7f))));

    private static float[] Crickets(float seconds, Random random)
    {
        var parts = new List<float[]> { new float[(int)(seconds * Rate)] };
        for (var c = 0; c < 3; c++)
        {
            var f = 4200f + (c * 350f);
            var phase = random.NextSingle();
            for (var t = phase; t < seconds - 0.2f; t += 0.55f + (c * 0.12f))
            {
                parts.Add(Delay(Tremolo(Tone(0.12f, f, Wave.Sine, 0.04f), 45f, 1f), t));
            }
        }

        return Mix([.. parts]);
    }

    private static float[] Hum(float seconds, float gain) => Mix(Tone(seconds, 55f, Wave.Sine, gain, attack: 0.5f), Tone(seconds, 82.5f, Wave.Sine, gain * 0.4f, attack: 0.5f));

    private static float[] Drips(float seconds, Random random)
    {
        var parts = new List<float[]> { new float[(int)(seconds * Rate)] };
        for (var d = 0; d < 5; d++)
        {
            var at = random.NextSingle() * (seconds - 0.8f);
            var drip = Sweep(0.06f, 1200f + (random.NextSingle() * 800f), 2200f, Wave.Sine, 0.12f);
            parts.Add(Delay(drip, at));
            parts.Add(Delay(Shape(drip, _ => 0.35f), at + 0.21f)); // the cave answers
            parts.Add(Delay(Shape(drip, _ => 0.15f), at + 0.43f));
        }

        return Mix([.. parts]);
    }

    private static float[] Arpeggio(float[] notes, float every, float ring, float gain) =>
        Mix([.. notes.Select((f, i) => Delay(Bell(ring, f, gain), i * every))]);

    private static float[] Fanfare(float[] notes, float every, float last, float gain, bool minor = false) =>
        Mix([.. notes.Select((f, i) => Delay(Horn(i == notes.Length - 1 ? last : every * (minor ? 1.6f : 1.3f), f, gain), i * every))]);

    private static float[] Chord(float[] notes, float seconds, float gain, float attack) =>
        Mix([.. notes.Select(f => Tone(seconds, f, Wave.Sine, gain, attack))]);

    private static float[] Tremolo(float[] samples, float hz, float depth) =>
        [.. samples.Select((s, i) => s * (1f - (depth * 0.5f * (1f + MathF.Sin(2f * MathF.PI * hz * i / Rate)))))];

    private static float[] Vibrato(float[] samples, float hz, float depth)
    {
        var result = new float[samples.Length];
        for (var i = 0; i < samples.Length; i++)
        {
            var at = i + (depth * Rate * 0.01f * MathF.Sin(2f * MathF.PI * hz * i / Rate));
            var k = Math.Clamp((int)at, 0, samples.Length - 1);
            result[i] = samples[k];
        }

        return result;
    }

    private static float[] Noise(float seconds, Random random)
    {
        var samples = new float[(int)(seconds * Rate)];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = (random.NextSingle() * 2f) - 1f;
        }

        return samples;
    }

    private static float[] LowPass(float[] samples, float k)
    {
        var result = new float[samples.Length];
        var y = 0f;
        for (var i = 0; i < samples.Length; i++)
        {
            y += k * (samples[i] - y);
            result[i] = y;
        }

        return result;
    }

    private static float[] BandPass(float[] samples, float hz, float q = 0.3f)
    {
        var result = new float[samples.Length];
        var f = 2f * MathF.Sin(MathF.PI * Math.Min(0.45f, hz / Rate));
        var (low, band) = (0f, 0f);
        for (var i = 0; i < samples.Length; i++)
        {
            low += f * band;
            var high = samples[i] - low - (q * band);
            band += f * high;
            result[i] = band;
        }

        return result;
    }

    private static float[] Shape(float[] samples, Func<float, float> gain) => [.. samples.Select((s, i) => s * gain(i / (float)Rate))];

    private static float Envelope(float t, float seconds, float attack) =>
        Math.Min(1f, t / Math.Max(attack, 0.0001f)) * Math.Clamp((seconds - t) / Math.Min(0.08f, seconds * 0.5f), 0f, 1f);

    private static float[] Delay(float[] samples, float seconds)
    {
        var offset = (int)(seconds * Rate);
        var result = new float[samples.Length + offset];
        Array.Copy(samples, 0, result, offset, samples.Length);
        return result;
    }

    private static float[] Mix(params float[][] parts)
    {
        var result = new float[parts.Max(p => p.Length)];
        foreach (var part in parts)
        {
            for (var i = 0; i < part.Length; i++)
            {
                result[i] += part[i];
            }
        }

        return result;
    }

    private static float[] Normalize(float[] samples, float peak)
    {
        var most = samples.Max(MathF.Abs);
        return most < 0.0001f ? samples : [.. samples.Select(s => s * peak / most)];
    }

    /// <summary>A loop of <paramref name="length"/> samples whose end runs into its start: its last <paramref name="fade"/> samples blended over its first.</summary>
    private static float[] Loop(float[] samples, int length, int fade)
    {
        var source = samples.Length >= length + fade ? samples : [.. samples, .. new float[length + fade - samples.Length]];
        var result = new float[length];
        Array.Copy(source, result, length);
        for (var i = 0; i < fade; i++)
        {
            var k = i / (float)fade;
            result[i] = (result[i] * k) + (source[length + i] * (1f - k));
        }

        return Normalize(result, 0.5f);
    }
}
