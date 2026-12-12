using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Audio;

/// <summary>
/// The game's sounds (ADR-486): each cue, music mood and ambient loop from its file in <c>audio/</c> when there is one (<c>sfx/&lt;cue&gt;</c>,
/// <c>music/&lt;mood&gt;</c> and <c>&lt;mood&gt;-2</c> …, <c>ambience/&lt;bed&gt;</c>; <c>.ogg</c>, <c>.wav</c> or <c>.mp3</c>), else its stand-in
/// (<see cref="Synth"/>), made the first time it is asked for and kept. A mood's music and an ambient loop are read (or made) off the main
/// thread (ADR-531): <see cref="Prepare(MusicMood)"/> starts it, <see cref="TryMusic"/> and <see cref="TryAmbience"/> give it once it has
/// arrived, and nothing until then.
/// </summary>
public sealed class SoundLibrary
{
    public const string Folder = "res://shared/audio/";

    private static readonly string[] Extensions = [".ogg", ".wav", ".mp3"];

    private readonly Dictionary<SoundCue, AudioStream> _cues = [];
    private readonly Dictionary<MusicMood, IReadOnlyList<AudioStream>> _music = [];
    private readonly Dictionary<AmbienceBed, AudioStream> _ambience = [];

    /// <summary>The music on its way: the files asked of the threaded loader, or the stand-in's samples being made on a worker thread.</summary>
    private readonly Dictionary<MusicMood, (IReadOnlyList<string> Files, Task<byte[]>? Made)> _musicComing = [];

    private readonly Dictionary<AmbienceBed, (string? File, Task<byte[]>? Made)> _ambienceComing = [];

    /// <summary>The sound of <paramref name="cue"/>.</summary>
    public AudioStream Cue(SoundCue cue)
    {
        if (!_cues.TryGetValue(cue, out var stream))
        {
            stream = Loaded(Find($"sfx/{SoundCues.FileName(cue)}"), loop: false) ?? Wav(Pcm(Synth.Cue(cue)), loop: false);
            _cues[cue] = stream;
        }

        return stream;
    }

    /// <summary>Starts reading the pieces of music of <paramref name="mood"/> (its files, or its one stand-in) off the main thread.</summary>
    public void Prepare(MusicMood mood)
    {
        if (_music.ContainsKey(mood) || _musicComing.ContainsKey(mood))
        {
            return;
        }

        var name = SoundCues.FileName(mood);
        var files = new List<string>();
        if (Find($"music/{name}") is { } first)
        {
            files.Add(first);
            for (var n = 2; Find($"music/{name}-{n}") is { } more; n++)
            {
                files.Add(more);
            }
        }

        files.RemoveAll(file => ResourceLoader.LoadThreadedRequest(file) != Error.Ok);
        _musicComing[mood] = (files, files.Count == 0 ? Task.Run(() => Pcm(Synth.Music(mood))) : null);
    }

    /// <summary>The pieces of music of <paramref name="mood"/>, each looping, once they have arrived (<see cref="Prepare(MusicMood)"/>, asked for here if not yet).</summary>
    public bool TryMusic(MusicMood mood, out IReadOnlyList<AudioStream> pieces)
    {
        if (_music.TryGetValue(mood, out pieces!))
        {
            return true;
        }

        Prepare(mood);
        var (files, made) = _musicComing[mood];
        if (made is not null)
        {
            if (!made.IsCompleted)
            {
                return false;
            }

            pieces = [Wav(made.Result, loop: true)];
        }
        else
        {
            if (files.Any(file => ResourceLoader.LoadThreadedGetStatus(file) == ResourceLoader.ThreadLoadStatus.InProgress))
            {
                return false;
            }

            pieces = [.. files.Select(file => Loaded(ResourceLoader.LoadThreadedGet(file) as AudioStream, loop: true)).OfType<AudioStream>()];
            if (pieces.Count == 0)
            {
                _musicComing[mood] = ([], Task.Run(() => Pcm(Synth.Music(mood)))); // no file could be read: the stand-in
                return false;
            }
        }

        _musicComing.Remove(mood);
        _music[mood] = pieces;
        return true;
    }

    /// <summary>The ambient loop of <paramref name="bed"/> once it has arrived, read or made off the main thread from the first time it is asked for.</summary>
    public bool TryAmbience(AmbienceBed bed, out AudioStream stream)
    {
        if (_ambience.TryGetValue(bed, out stream!))
        {
            return true;
        }

        if (!_ambienceComing.TryGetValue(bed, out var coming))
        {
            var file = Find($"ambience/{SoundCues.FileName(bed)}");
            coming = file is not null && ResourceLoader.LoadThreadedRequest(file) == Error.Ok ? (file, null) : (null, Task.Run(() => Pcm(Synth.Ambience(bed))));
            _ambienceComing[bed] = coming;
        }

        if (coming.Made is { } made)
        {
            if (!made.IsCompleted)
            {
                return false;
            }

            stream = Wav(made.Result, loop: true);
        }
        else
        {
            if (ResourceLoader.LoadThreadedGetStatus(coming.File!) == ResourceLoader.ThreadLoadStatus.InProgress)
            {
                return false;
            }

            if (Loaded(ResourceLoader.LoadThreadedGet(coming.File!) as AudioStream, loop: true) is not { } loaded)
            {
                _ambienceComing[bed] = (null, Task.Run(() => Pcm(Synth.Ambience(bed)))); // the file could not be read: the stand-in
                return false;
            }

            stream = loaded;
        }

        _ambienceComing.Remove(bed);
        _ambience[bed] = stream;
        return true;
    }

    /// <summary>The path of the file named <paramref name="name"/> in the audio folder, with the first extension there is one with; null when none.</summary>
    private static string? Find(string name) => Extensions.Select(extension => Folder + name + extension).FirstOrDefault(path => ResourceLoader.Exists(path));

    /// <summary>The file at <paramref name="path"/> read now (null: none), set to loop or not.</summary>
    private static AudioStream? Loaded(string? path, bool loop) => path is null ? null : Loaded(ResourceLoader.Load<AudioStream>(path), loop);

    private static AudioStream? Loaded(AudioStream? stream, bool loop)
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

    /// <summary>Samples −1…1 as 16-bit little-endian bytes (on any thread).</summary>
    private static byte[] Pcm(float[] samples)
    {
        var bytes = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            var value = (short)Math.Clamp(samples[i] * short.MaxValue, short.MinValue, short.MaxValue);
            bytes[i * 2] = (byte)(value & 0xFF);
            bytes[(i * 2) + 1] = (byte)((value >> 8) & 0xFF);
        }

        return bytes;
    }

    /// <summary>16-bit samples as a stream.</summary>
    private static AudioStreamWav Wav(byte[] pcm, bool loop) => new()
    {
        Format = AudioStreamWav.FormatEnum.Format16Bits,
        MixRate = Synth.Rate,
        Stereo = false,
        Data = pcm,
        LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled,
        LoopBegin = 0,
        LoopEnd = loop ? pcm.Length / 2 : 0,
    };
}
