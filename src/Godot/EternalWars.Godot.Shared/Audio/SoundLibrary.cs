using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Audio;

/// <summary>
/// The game's sounds (ADR-486): each cue, music mood and ambient loop from its file in <c>audio/</c> when there is one (<c>sfx/&lt;cue&gt;</c>,
/// <c>music/&lt;mood&gt;</c> and <c>&lt;mood&gt;-2</c> …, <c>ambience/&lt;bed&gt;</c>; <c>.ogg</c>, <c>.wav</c> or <c>.mp3</c>), else its stand-in
/// (<see cref="Synth"/>), made the first time it is asked for and kept.
/// </summary>
public sealed class SoundLibrary
{
    public const string Folder = "res://shared/audio/";

    private static readonly string[] Extensions = [".ogg", ".wav", ".mp3"];

    private readonly Dictionary<SoundCue, AudioStream> _cues = [];
    private readonly Dictionary<MusicMood, IReadOnlyList<AudioStream>> _music = [];
    private readonly Dictionary<AmbienceBed, AudioStream> _ambience = [];

    /// <summary>The sound of <paramref name="cue"/>.</summary>
    public AudioStream Cue(SoundCue cue)
    {
        if (!_cues.TryGetValue(cue, out var stream))
        {
            stream = File($"sfx/{SoundCues.FileName(cue)}", loop: false) ?? Wav(Synth.Cue(cue), loop: false);
            _cues[cue] = stream;
        }

        return stream;
    }

    /// <summary>The pieces of music of <paramref name="mood"/> (its files, or its one stand-in), each looping.</summary>
    public IReadOnlyList<AudioStream> Music(MusicMood mood)
    {
        if (!_music.TryGetValue(mood, out var pieces))
        {
            var name = SoundCues.FileName(mood);
            var files = new List<AudioStream>();
            if (File($"music/{name}", loop: true) is { } first)
            {
                files.Add(first);
                for (var n = 2; File($"music/{name}-{n}", loop: true) is { } more; n++)
                {
                    files.Add(more);
                }
            }

            pieces = files.Count > 0 ? files : [Wav(Synth.Music(mood), loop: true)];
            _music[mood] = pieces;
        }

        return pieces;
    }

    /// <summary>The ambient loop of <paramref name="bed"/>.</summary>
    public AudioStream Ambience(AmbienceBed bed)
    {
        if (!_ambience.TryGetValue(bed, out var stream))
        {
            stream = File($"ambience/{SoundCues.FileName(bed)}", loop: true) ?? Wav(Synth.Ambience(bed), loop: true);
            _ambience[bed] = stream;
        }

        return stream;
    }

    private static AudioStream? File(string name, bool loop)
    {
        foreach (var extension in Extensions)
        {
            var path = Folder + name + extension;
            if (ResourceLoader.Exists(path) && ResourceLoader.Load<AudioStream>(path) is { } stream)
            {
                switch (stream)
                {
                    case AudioStreamOggVorbis ogg:
                        ogg.Loop = loop;
                        break;
                    case AudioStreamMP3 mp3:
                        mp3.Loop = loop;
                        break;
                    case AudioStreamWav wav when loop:
                        wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                        wav.LoopEnd = (int)(wav.GetLength() * wav.MixRate);
                        break;
                }

                return stream;
            }
        }

        return null;
    }

    /// <summary>Samples −1…1 as a 16-bit stream.</summary>
    private static AudioStreamWav Wav(float[] samples, bool loop)
    {
        var bytes = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            var value = (short)Math.Clamp(samples[i] * short.MaxValue, short.MinValue, short.MaxValue);
            bytes[i * 2] = (byte)(value & 0xFF);
            bytes[(i * 2) + 1] = (byte)((value >> 8) & 0xFF);
        }

        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = Synth.Rate,
            Stereo = false,
            Data = bytes,
            LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled,
            LoopBegin = 0,
            LoopEnd = loop ? samples.Length : 0,
        };
    }
}
