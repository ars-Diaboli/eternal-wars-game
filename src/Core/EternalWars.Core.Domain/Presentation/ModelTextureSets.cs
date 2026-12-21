using EternalWars.Core.Domain.Creatures;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The models' two texture sets (ADR-552), made by <c>tools/model-textures.py</c>: the full set is each model where it is
/// (<c>models/&lt;folder&gt;/&lt;name&gt;.glb</c>, its pictures at most <see cref="Full"/> px a side), the light set a copy in the folder named
/// by its size (<c>models/&lt;folder&gt;/256/&lt;name&gt;.glb</c>, at most <see cref="Light"/> px). A model whose pictures are all that small
/// already has no light copy. Guards, library materials and nature tier imports share one mesh and select paint separately.
/// </summary>
public static class ModelTextureSets
{
    /// <summary>The full set's largest picture side, in pixels.</summary>
    public const int Full = 1024;

    /// <summary>The light set's largest picture side, in pixels.</summary>
    public const int Light = 256;

    /// <summary>The sets, the full one first.</summary>
    public static IReadOnlyList<int> Sizes { get; } = [Full, Light];

    /// <summary>The set nearest to <paramref name="size"/> pixels (the full one of two as near): a number read from a file that is no set.</summary>
    public static int Normalized(int size) => Sizes.MinBy(s => Math.Abs((long)s - size));

    /// <summary>Guards share one geometry file. Only catalogued creatures may resolve model and paint paths.</summary>
    public static (string Mesh, string Paint)? Guard(string folder, string id, int size)
    {
        if (!CreatureCatalog.Default.Contains(new(id))) return null;
        var tier = Normalized(size) == Light ? $"{Light}/" : "";
        return ($"{folder}guard_{id.Replace('.', '_')}.glb", $"{folder}{tier}textures/icon_creature_{id}.png");
    }

    /// <summary>
    /// The files to look for, in order, for the model <paramref name="name"/> (without its extension) of <paramref name="folder"/> (ending
    /// in a slash) at <paramref name="size"/>: the light copy first when the light set is asked for, then the full file.
    /// </summary>
    public static IReadOnlyList<string> Candidates(string folder, string name, int size) =>
        Normalized(size) == Full || name.StartsWith("guard_", StringComparison.Ordinal) || MaterialCatalog.Default.For(name) is not null
            ? [$"{folder}{name}.glb"] : [$"{folder}{Light}/{name}.glb", $"{folder}{name}.glb"];
}
