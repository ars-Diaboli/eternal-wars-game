namespace EternalWars.Core.Domain.Presentation;

/// <summary>Footstep attenuation by planar distance in map tiles. Null is out of earshot.</summary>
public static class StepAudio
{
    private const float Hearing = 14f;

    public static float? VolumeDb(float distance) => distance < Hearing ? -6f - (12f * distance / Hearing) : null;
}
