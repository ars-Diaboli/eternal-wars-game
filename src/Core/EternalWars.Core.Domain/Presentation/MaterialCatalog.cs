using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Shared nature finishes. Each map is a stem relative to the tier's textures folder.</summary>
public sealed record MaterialFinish(string Id, string Albedo, string Normal, string Orm, string Recipe)
{
    public bool Cutout => Recipe is "canopy" or "understory";
    public bool VertexTint => Recipe != "bark";
    public bool DoubleSided => Recipe is not ("bark" or "wood");
    public bool Detailed => Normal != "-";

    internal bool Valid => Albedo.EndsWith("_albedo", StringComparison.Ordinal) &&
        (Detailed ? Recipe is "wood" or "bark" or "understory" or "granite" or "basalt" or "desert" or "moss" &&
                    Normal.EndsWith("_normal", StringComparison.Ordinal) && Orm.EndsWith("_orm", StringComparison.Ordinal)
                  : Recipe is "canopy" or "bark" && Orm == "-");

    public string PathFor(int size) => $"materials/{Tier(size)}finishes/{Id}.tres";

    public static string MapPath(string stem, int size) => $"nature/{Tier(size)}textures/{stem}.png";

    private static string Tier(int size) => ModelTextureSets.Normalized(size) == ModelTextureSets.Light ? "256/" : "";
}

public sealed record MaterialSlot(string Source, string Slot, MaterialFinish Finish);

/// <summary>Order is the surface order after simplification. Overrides may only change finish IDs.</summary>
public sealed class MaterialBinding(string mesh, IReadOnlyList<MaterialSlot> slots)
{
    public string Mesh { get; } = mesh;
    public IReadOnlyList<MaterialSlot> Slots { get; } = slots;
    public string FinishKey { get; } = string.Join('|', slots.Select(s => s.Finish.Id));

    public void ValidateSlots(IEnumerable<string> names)
    {
        if (!names.SequenceEqual(Slots.Select(s => "ew_" + s.Slot), StringComparer.Ordinal))
        {
            throw new InvalidDataException($"Missing or reordered material slots on {Mesh}");
        }
    }
}

/// <summary>Both apps use the same ordered slot assignments as pack intake (ADR-585).</summary>
public sealed class MaterialCatalog
{
    private readonly Dictionary<string, MaterialBinding> _bindings = new(StringComparer.Ordinal);

    public static MaterialCatalog Default { get; } = new(Read("MaterialFinishes"), Read("MaterialBindings"));

    public IReadOnlyDictionary<string, MaterialFinish> Finishes { get; }

    public IEnumerable<KeyValuePair<string, MaterialBinding>> Bindings => _bindings;

    public MaterialBinding? For(string name) => _bindings.GetValueOrDefault(name);

    internal MaterialCatalog(string finishes, string bindings)
    {
        var table = CsvTable.Parse(finishes, "Finishes", ["id", "albedo", "normal", "orm"]);
        // A pre-ADR-586 rollback bundle has only the original deadwood recipe.
        var legacy = !table.Header.Contains("recipe") && table.Rows.All(r => Id(r, "id") == "bark_dead");
        Finishes = table.Rows
            .Select(r => new MaterialFinish(Id(r, "id"), Id(r, "albedo"), Id(r, "normal"), Id(r, "orm"), legacy ? "wood" : Id(r, "recipe")))
            .ToDictionary(f => f.Id, StringComparer.Ordinal);
        if (Finishes.Values.Any(f => !f.Valid))
        {
            throw new FormatException("Incorrect material channels");
        }

        var rows = CsvTable.Parse(bindings, "Bindings", ["variant", "mesh", "source", "slot", "finish"]).Rows;
        foreach (var group in rows.GroupBy(r => Id(r, "variant"), StringComparer.Ordinal))
        {
            var mesh = Id(group.First(), "mesh");
            var slots = group.Select(r => new MaterialSlot(Id(r, "source"), Id(r, "slot"),
                Finishes.GetValueOrDefault(Id(r, "finish")) ?? throw new FormatException($"Unknown finish on {group.Key}"))).ToArray();
            if (group.Any(r => Id(r, "mesh") != mesh) || slots.DistinctBy(s => s.Source).Count() != slots.Length
                || slots.DistinctBy(s => s.Slot).Count() != slots.Length)
            {
                throw new FormatException($"Conflicting surfaces on {group.Key}");
            }

            _bindings.Add(group.Key, new MaterialBinding(mesh, Array.AsReadOnly(slots)));
        }

        foreach (var binding in _bindings.Values)
        {
            var source = For(binding.Mesh);
            if (source?.Mesh != binding.Mesh || !source.Slots.Select(s => (s.Source, s.Slot, s.Finish.Recipe))
                    .SequenceEqual(binding.Slots.Select(s => (s.Source, s.Slot, s.Finish.Recipe))))
            {
                throw new FormatException($"Inconsistent layout for {binding.Mesh}");
            }
        }
    }

    private static string Id(CsvTable.Row row, string key)
    {
        var id = row.Text(key);
        return id.Length > 0 && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-')
            ? id : throw row.Error(key, $"Invalid material identifier '{id}'");
    }

    private static string Read(string table)
    {
        using var stream = typeof(MaterialCatalog).Assembly.GetManifestResourceStream($"EternalWars.{table}.csv")
            ?? throw new InvalidOperationException($"Missing {table}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
