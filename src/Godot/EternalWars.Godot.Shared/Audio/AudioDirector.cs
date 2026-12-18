using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Audio;

/// <summary>
/// Everything the game sounds (ADR-486), one node for the app's life: the effects of what happens (<see cref="Play"/>; the app turns the rules'
/// events into cues with <see cref="SoundCues"/> and plays those it hears), the music of the screen shown (<see cref="Mood"/>, crossfading),
/// the ambient loops of the ground the camera looks at (<see cref="Surroundings"/>, mixed by <see cref="Ambience"/>) and the screens' clicks
/// (every button, <see cref="ListenToButtons"/>). Four buses under the master — music, effects, ambience, interface — take the volumes of the
/// settings (<see cref="Apply"/>). The views never call it: it hangs on the app's events and the rules' events, as the views do.
/// </summary>
public partial class AudioDirector : Node
{
    public const string MusicBus = "Music", EffectsBus = "Effects", AmbienceBus = "Ambience", InterfaceBus = "Interface";

    /// <summary>How many effects may sound at once.</summary>
    private const int Voices = 14;

    /// <summary>How long music takes to give way to the next mood's, in seconds.</summary>
    private const float CrossfadeSeconds = 2.2f;

    /// <summary>How often the ambient mix is worked out again, in seconds.</summary>
    private const float SurroundingsEvery = 0.15f;

    /// <summary>The quietest the music or a loop is let go at before it stops, in decibels.</summary>
    private const float Silent = -60f;

    private readonly List<AudioStreamPlayer> _voices = [];
    private readonly LocalMixer _local = new();
    private readonly Dictionary<AmbienceBed, AudioStreamPlayer> _beds = [];
    private readonly Dictionary<AmbienceBed, float> _bedTargets = [];
    private readonly Dictionary<SoundCue, ulong> _lastPlayed = [];
    private readonly Dictionary<MusicMood, int> _nextPiece = [];
    private AudioStreamPlayer _music = null!;
    private AudioStreamPlayer _fading = null!;
    private MusicMood? _mood;
    private float _surroundingsTimer;
    private AudioSettings _settings = AudioSettings.Default;
    private bool _stopping;
    private bool _quitting;
    private ulong _stopAt = ulong.MaxValue;

    public SoundLibrary Library { get; } = new();

    /// <summary>
    /// What the camera looks at now, asked a few times a second: the terrains round it and how much dusk the day has; null when no map is shown
    /// (the loops fade out). The app sets it while a game's map is shown.
    /// </summary>
    public Func<(MapSoundscape Field, float Dusk, AirMix Air)?>? Surroundings { get; set; }

    /// <summary>A new viewer, game or level starts without the previous listener's sounds.</summary>
    public void ResetSurroundings()
    {
        _surroundingsTimer = 0f;
        _local.Clear();
        foreach (var (bed, player) in _beds)
        {
            player.Stop();
            _bedTargets[bed] = 0f;
        }
    }

    /// <summary>
    /// The music playing: set it to change it (it crossfades); null fades the music out. The music before fades out at once; the mood's starts
    /// when its piece has arrived (<see cref="SoundLibrary.TryMusic"/>, off the main thread, ADR-531) and fades in from there.
    /// </summary>
    public MusicMood? Mood
    {
        get => _mood;
        set
        {
            // A departing map normally starts the menu music, including when the whole tree is exiting.
            if (_stopping || value == _mood)
            {
                return;
            }

            _mood = value;
            (_music, _fading) = (_fading, _music);
            _musicWaiting = value is not null;
            StartMusic();
        }
    }

    /// <summary>Whether the mood's music is still on its way, to start once it arrives.</summary>
    private bool _musicWaiting;

    /// <summary>Starts reading <paramref name="mood"/>'s music off the main thread, so setting <see cref="Mood"/> to it later finds it there.</summary>
    public void Prepare(MusicMood mood) => Library.Prepare(mood);

    /// <summary>The mood's next piece, from silence, if it has arrived.</summary>
    private void StartMusic()
    {
        if (!_musicWaiting || _mood is not { } mood || !Library.TryMusic(mood, out var pieces))
        {
            return;
        }

        _musicWaiting = false;
        var piece = _nextPiece.GetValueOrDefault(mood) % pieces.Count;
        _nextPiece[mood] = piece + 1;
        _music.Stream = pieces[piece];
        _music.VolumeDb = Silent;
        _music.Play();
    }

    public override void _Ready()
    {
        // Leave the mixer a complete frame before Godot tears down a fixed-length recording.
        if (LaunchArguments.FrameLimit() is { } frames)
        {
            _stopAt = frames > 2 ? frames - 2 : 0;
        }

        EnsureBuses();
        for (var i = 0; i < Voices; i++)
        {
            var voice = new AudioStreamPlayer { Name = $"Voice{i}", Bus = EffectsBus };
            AddChild(voice);
            _voices.Add(voice);
        }

        _music = new AudioStreamPlayer { Name = "MusicA", Bus = MusicBus, VolumeDb = Silent };
        _fading = new AudioStreamPlayer { Name = "MusicB", Bus = MusicBus, VolumeDb = Silent };
        AddChild(_music);
        AddChild(_fading);
        _local.Bind(this);
        foreach (var bed in Ambience.Regional)
        {
            var player = new AudioStreamPlayer { Name = $"Ambience_{bed}", Bus = AmbienceBus, VolumeDb = Silent };
            AddChild(player);
            _beds[bed] = player;
            _bedTargets[bed] = 0f;
        }

        Apply(_settings);
    }

    /// <summary>The volumes of <paramref name="settings"/>, at once.</summary>
    public void Apply(AudioSettings settings)
    {
        _settings = settings.Normalized();
        EnsureBuses();
        Volume("Master", _settings.MasterPercent, _settings.Muted);
        Volume(MusicBus, _settings.MusicPercent);
        Volume(EffectsBus, _settings.EffectsPercent);
        Volume(AmbienceBus, _settings.AmbiencePercent);
        Volume(InterfaceBus, _settings.InterfacePercent);
    }

    /// <summary>
    /// Plays <paramref name="cue"/> (<paramref name="volumeDb"/> louder or quieter than it is); the screens' cues on the interface bus, the rest on
    /// the effects bus. The same cue again within a few hundredths of a second is left out, so a burst of events does not pile up.
    /// </summary>
    public void Play(SoundCue cue, float volumeDb = 0f)
    {
        if (_stopping || !IsInsideTree() || _voices.Count == 0)
        {
            return;
        }

        var now = Time.GetTicksMsec();
        var gap = cue == SoundCue.Step ? 90UL : 40UL;
        if (_lastPlayed.TryGetValue(cue, out var last) && now - last < gap)
        {
            return;
        }

        _lastPlayed[cue] = now;
        var voice = _voices.FirstOrDefault(v => !v.Playing) ?? _voices.MinBy(v => v.GetPlaybackPosition() < 0.05f ? float.MaxValue : -v.GetPlaybackPosition())!;
        voice.Stream = Library.Cue(cue);
        voice.Bus = SoundCues.IsInterface(cue) ? InterfaceBus : EffectsBus;
        voice.VolumeDb = volumeDb;
        voice.PitchScale = cue is SoundCue.Step or SoundCue.Strike or SoundCue.Coins or SoundCue.Click or SoundCue.Death
            ? 0.94f + (0.12f * GD.Randf()) // a little apart each time
            : 1f;
        voice.Play();
    }

    /// <summary>Every button in the tree, now and from now on, clicks as it is pressed (ADR-486).</summary>
    public void ListenToButtons()
    {
        TreeWatch.Add<BaseButton>(Hook);
        foreach (var node in GetTree().Root.FindChildren("*", nameof(BaseButton), recursive: true, owned: false))
        {
            Hook((BaseButton)node);
        }
    }

    public override void _ExitTree() => TreeWatch.Remove<BaseButton>(Hook);

    /// <summary>Give the mixer time to retire the playbacks while the scene tree still runs.</summary>
    public void Quit(int exitCode = 0)
    {
        if (_quitting)
        {
            return;
        }

        _quitting = true;
        StopPlayback();
        var tree = GetTree();
        tree.CreateTimer(0.1, ignoreTimeScale: true).Timeout += () => tree.Quit(exitCode);
    }

    private void StopPlayback()
    {
        _stopping = true;
        SetProcess(false);
        foreach (var child in GetChildren())
        {
            if (child is AudioStreamPlayer player)
            {
                player.Stop();
                player.Stream = null;
            }
        }
    }

    public override void _Process(double delta)
    {
        if (Engine.GetProcessFrames() >= _stopAt)
        {
            StopPlayback();
            return;
        }

        var dt = (float)delta;
        StartMusic();
        Fade(_music, _mood is null || _musicWaiting ? Silent : 0f, dt); // while the mood's piece is on its way, what played before fades out
        Fade(_fading, Silent, dt);
        _surroundingsTimer -= dt;
        if (_surroundingsTimer <= 0f)
        {
            _surroundingsTimer = SurroundingsEvery;
            var around = Surroundings?.Invoke();
            _local.Target(around?.Field, around?.Air ?? Atmospheres.Neutral, Library);
            if (around is { } a)
            {
                Ambience.MixInto(a.Field.Ground, a.Dusk, a.Air, _bedTargets);
            }
            else
            {
                _bedTargets.Clear();
            }
        }

        _local.Advance(dt);
        foreach (var (bed, player) in _beds)
        {
            var target = _bedTargets.GetValueOrDefault(bed);
            if (target > 0.02f && !player.Playing && Library.TryAmbience(bed, out var loop))
            {
                player.Stream = loop;
                player.VolumeDb = Silent;
                player.Play(GD.Randf() * (float)loop.GetLength());
            }

            if (player.Playing)
            {
                // Crossfade in amplitude so two equally distant regions do not leave a hole
                // between them. Reserve headroom for the directional sounds above this bed.
                var wanted = target > .02f ? .42f * target : 0f;
                var gain = Mathf.Lerp(player.VolumeLinear, wanted, 1f - MathF.Exp(-dt * (wanted == 0f ? 5f : 2f)));
                player.VolumeLinear = Math.Max(.0001f, gain);
                if (gain < .001f && wanted == 0f)
                {
                    player.Stop();
                }
            }
        }
    }

    private static void Fade(AudioStreamPlayer player, float to, float dt)
    {
        if (!player.Playing)
        {
            return;
        }

        player.VolumeDb = Mathf.MoveToward(player.VolumeDb, to, dt * (-Silent / CrossfadeSeconds));
        if (to <= Silent && player.VolumeDb <= Silent + 0.5f)
        {
            player.Stop();
        }
    }

    private static void EnsureBuses()
    {
        foreach (var name in new[] { MusicBus, EffectsBus, AmbienceBus, InterfaceBus })
        {
            if (AudioServer.GetBusIndex(name) < 0)
            {
                AudioServer.AddBus();
                var index = AudioServer.BusCount - 1;
                AudioServer.SetBusName(index, name);
                AudioServer.SetBusSend(index, "Master");
            }
        }
    }

    private static void Volume(string bus, int percent, bool mute = false)
    {
        var index = AudioServer.GetBusIndex(bus);
        if (index >= 0)
        {
            AudioServer.SetBusVolumeDb(index, AudioSettings.Decibels(AudioSettings.Gain(percent)));
            AudioServer.SetBusMute(index, mute || percent == 0);
        }
    }

    private void Hook(BaseButton button)
    {
        if (!button.HasMeta(HookedMeta))
        {
            button.SetMeta(HookedMeta, true);
            button.Pressed += () => Play(SoundCue.Click);
        }
    }

    private static readonly StringName HookedMeta = "ew_audio_hooked";
}
