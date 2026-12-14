using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Objects;

/// <summary>A named editor choice for a base scenery row, with the same collision shape.</summary>
public sealed record SceneryVariant(string Model, string Row, MapObjectDefinition Definition);

/// <summary>Terrain-specific scenery. Picking art for an existing map never consumes gameplay randomness.</summary>
public static class SceneryVariants
{
    public static IReadOnlyList<SceneryVariant> All { get; } = Load();

    private static readonly Dictionary<string, string> Named = All.ToDictionary(v => v.Definition.Id, v => v.Model, StringComparer.Ordinal);
    private static readonly Dictionary<string, SceneryVariant[]> ByRow = All.GroupBy(v => v.Row)
        .ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);

    public static bool IsNamed(string id) => Named.ContainsKey(id);

    /// <summary>A pinned model if explicitly placed, otherwise a stable choice for the majority ground.</summary>
    public static string? Select(AdventureMap map, MapObjectDefinition definition, MapPosition position, Footprint footprint)
    {
        if (Named.TryGetValue(definition.Id, out var model))
        {
            return model;
        }

        if (!ByRow.TryGetValue(definition.Id, out var variants))
        {
            return null;
        }

        var terrain = footprint.OccupiedCells.Select(c => position.Offset(c.Dx, c.Dy))
            .Where(map.Contains).Select(map.GetTerrain).GroupBy(t => t).OrderByDescending(g => g.Count())
            .Select(g => g.Key).FirstOrDefault();
        var choices = variants.Where(v => v.Definition.Terrains.Contains(terrain)).ToArray();
        if (choices.Length == 0)
        {
            var family = SceneryFamilies.Of(terrain);
            choices = variants.Where(v => v.Definition.Terrains.Any(t => SceneryFamilies.Of(t) == family)).ToArray();
        }

        if (choices.Length == 0)
        {
            choices = variants;
        }

        var hash = unchecked((uint)((position.X * 73856093) ^ (position.Y * 19349663) ^ (position.Level * 83492791)));
        return choices[hash % choices.Length].Model;
    }

    private static List<SceneryVariant> Load()
    {
        var rows = SceneryTable.Parse(SceneryTable.EmbeddedTable()).ToDictionary(d => d.Id, StringComparer.Ordinal);
        using var stream = typeof(SceneryVariants).Assembly.GetManifestResourceStream("EternalWars.SceneryVariants.csv")
            ?? throw new InvalidOperationException("Missing scenery variants.");
        using var reader = new StreamReader(stream);
        return CsvTable.Parse(reader.ReadToEnd(), "Scenery variants", ["model", "row", "terrains", "footprint", "notes"])
            .Read(row =>
            {
                var model = row.Text("model");
                if (!model.StartsWith("scenery_", StringComparison.Ordinal) || model.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '_' and not '-'))
                {
                    throw row.Error("model", "Expected a scenery model name.");
                }

                if (!rows.TryGetValue(row.Text("row"), out var source) || string.Join("/", source.Footprint.Rows) != row.Text("footprint"))
                {
                    throw row.Error("row", "The model must match an existing footprint.");
                }

                var definition = source with
                {
                    Id = $"scenery.{SceneryTable.KindOf(source)}.art-{model[8..].Replace('_', '-')}",
                    Name = row.Text("notes"),
                    // An ash palette also suits coal country, but active volcanoes belong only on lava.
                    Terrains = SceneryTable.KindOf(source) == "volcano" ? source.Terrains
                        : row.List("terrains").Select(t => SceneryTable.ParseTerrain(row, t)).ToList(),
                };
                return new SceneryVariant(model, source.Id, definition);
            }).ToList();
    }
}
