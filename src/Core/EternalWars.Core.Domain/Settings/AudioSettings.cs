namespace EternalWars.Core.Domain.Settings;

/// <summary>
/// How loud the game plays (ADR-486): the whole, and each of its four groups of sound (music, the effects of the map and battles, the ambient
/// loops, the screens' clicks), in percent; <see cref="Muted"/> silences everything. Kept per computer in the settings file; it changes no
/// rule.
/// </summary>
public sealed record AudioSettings(
    int MasterPercent = 80,
    int MusicPercent = 60,
    int EffectsPercent = 80,
    int AmbiencePercent = 60,
    int InterfacePercent = 70,
    bool Muted = false)
{
    public static AudioSettings Default { get; } = new();

    /// <summary>The steps the menu's sliders move by, in percent.</summary>
    public const int Step = 5;

    /// <summary>The same settings with every volume within 0–100.</summary>
    public AudioSettings Normalized() => new(
        Clamp(MasterPercent), Clamp(MusicPercent), Clamp(EffectsPercent), Clamp(AmbiencePercent), Clamp(InterfacePercent), Muted);

    /// <summary>A volume in percent as the linear gain the mixer takes (0–1), the whole's volume and the mute applied to none (each group has its own bus).</summary>
    public static float Gain(int percent) => Clamp(percent) / 100f;

    /// <summary>The loudness of a gain in decibels, for the mixer's buses: −80 dB (silence) at 0, 0 dB at 1, perceived loudness halving about every 10 %.</summary>
    public static float Decibels(float gain) => gain <= 0.001f ? -80f : 20f * MathF.Log10(gain * gain); // squared: a slider's middle sounds half as loud

    private static int Clamp(int percent) => Math.Clamp(percent, 0, 100);
}
