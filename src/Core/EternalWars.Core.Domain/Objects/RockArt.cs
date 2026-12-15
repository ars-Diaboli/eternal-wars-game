namespace EternalWars.Core.Domain.Objects;

/// <summary>Original rock variants keep their catalog names, each size sharing a single mesh.</summary>
public sealed record RockArt(string Mesh, string Texture, int Degrees, bool Mirror)
{
    public static RockArt? For(string name)
    {
        if (!name.StartsWith("scenery_rock_", StringComparison.Ordinal) ||
            name.Split('_') is not [_, _, var size, var family])
        {
            return null;
        }

        // The narrow pair stays near its long axis. The asymmetric crag can only be reflected east to west.
        int? degrees = size switch
        {
            "small" => family switch
            {
                "rock" => 0, "green" => 45, "cold" => 90, "dry" => 135, "wet" => 180, "dead" => 225, "deep" => 270, _ => null,
            },
            "medium" or "large" => family switch
            {
                "rock" => 0, "green" => 180, "cold" => 10, "dry" => 190, "fire" => 350, "deep" => 170, _ => null,
            },
            "huge" when family is "rock" or "green" or "dry" or "fire" or "deep" => 0,
            _ => null,
        };
        var textureSize = size == "huge" && family != "green" ? "large" : size;
        return degrees is { } yaw
            ? new($"scenery_rock_{size}_rock", $"scenery_rock_{textureSize}_{family}", yaw, size == "huge" && family is "green" or "fire")
            : null;
    }
}
