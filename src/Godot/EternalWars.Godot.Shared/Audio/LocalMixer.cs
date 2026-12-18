using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Audio;

/// <summary>
/// A fixed set of stereo strips under the ambience slider (ADR-641). One spare lets a
/// newly arrived voice fade in while the departing sound dies away. Never pan the music.
/// </summary>
internal sealed class LocalMixer
{
    private sealed class Strip(AudioStreamPlayer player, AudioEffectPanner panner)
    {
        public readonly AudioStreamPlayer Player = player;
        public readonly AudioEffectPanner Panner = panner;
        public AmbienceBed? Bed;
        public float Gain;
        public float Target;
        public float Pan;

        public void Clear()
        {
            Player.Stop();
            Player.Stream = null;
            Bed = null;
            Target = Gain = 0f;
        }
    }

    private readonly List<Strip> _strips = [];
    private int _starts;

    public void Bind(AudioDirector parent)
    {
        for (var i = 0; i <= MapSoundscape.Limit; i++)
        {
            var name = $"Landscape{i}";
            var index = AudioServer.GetBusIndex(name);
            if (index < 0)
            {
                AudioServer.AddBus();
                index = AudioServer.BusCount - 1;
                AudioServer.SetBusName(index, name);
                AudioServer.SetBusSend(index, AudioDirector.AmbienceBus);
                AudioServer.AddBusEffect(index, new AudioEffectPanner());
            }

            var player = new AudioStreamPlayer { Name = name, Bus = name };
            parent.AddChild(player);
            _strips.Add(new Strip(player, (AudioEffectPanner)AudioServer.GetBusEffect(index, 0)));
        }
    }

    public void Clear()
    {
        foreach (var strip in _strips)
        {
            strip.Clear();
        }
    }

    public void Target(MapSoundscape? field, AirMix air, SoundLibrary library)
    {
        foreach (var strip in _strips)
        {
            strip.Target = 0f;
        }

        if (field is null || air.Sound <= .001f)
        {
            return;
        }

        foreach (var voice in field.Voices)
        {
            Strip? match = null;
            Strip? free = null;
            foreach (var strip in _strips)
            {
                if (strip.Bed == voice.Bed)
                {
                    match = strip;
                    break;
                }

                if (strip.Bed is null)
                {
                    free = strip;
                }
            }

            if (match is null)
            {
                // All strips occupied during a jump across the world: let the quiet ones
                // finish their release first, never hard-cut or restart an active loop.
                if (free is null || !library.TryAmbience(voice.Bed, out var loop))
                {
                    continue;
                }

                match = free;
                match.Bed = voice.Bed;
                match.Panner.Pan = voice.Pan;
                match.Player.Stream = loop;
                match.Player.VolumeDb = -80f;
                // Stagger the longer mechanical cycles and vary the entry point on return.
                var phase = (++_starts * .618034f) % 1f;
                match.Player.PitchScale = .976f + (.048f * phase);
                match.Player.Play(phase * (float)loop.GetLength());
            }

            var wind = voice.Bed is AmbienceBed.Leaves or AmbienceBed.Scree or AmbienceBed.Sand
                ? Math.Clamp(.44f + (.56f * air.Wind), .5f, 1.36f) : 1f;
            match.Target = voice.Gain * air.Sound * wind;
            match.Pan = voice.Pan;
        }
    }

    public void Advance(float dt)
    {
        var attack = 1f - MathF.Exp(-dt * 4.5f);
        var release = 1f - MathF.Exp(-dt * 11f);
        foreach (var strip in _strips)
        {
            if (strip.Bed is null)
            {
                continue;
            }

            strip.Gain = Mathf.Lerp(strip.Gain, strip.Target, strip.Target == 0f ? release : attack);
            if (strip.Gain < .001f && strip.Target == 0f)
            {
                strip.Clear();
                continue;
            }

            strip.Player.VolumeDb = Mathf.LinearToDb(Math.Max(.0001f, strip.Gain));
            strip.Panner.Pan = Mathf.Lerp(strip.Panner.Pan, strip.Pan, attack);
        }
    }
}
