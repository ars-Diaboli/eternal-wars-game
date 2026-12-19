using System.Reflection;
using EternalWars.Core.Domain.Game;

namespace EternalWars.Core.Network;

/// <summary>Bind only the members selected by the wire contract. A new field stays local.</summary>
internal static class ViewFields
{
    private const string Prefix = "EternalWars.Core.Domain.";
    private static readonly Dictionary<Type, string> Members = ViewMembers.ByType.ToDictionary(
        p => typeof(GameState).Assembly.GetType(Prefix + p.Key, throwOnError: true)!, p => p.Value);

    internal static bool Projected(Type type) => Members.ContainsKey(type);

    internal static IEnumerable<PropertyInfo> Properties(Type type)
    {
        for (var t = type; t is not null && Projected(t); t = t.BaseType)
        {
            foreach (var (field, _) in Of(t))
            {
                if (field.Name.StartsWith('<') && t.GetProperty(field.Name[1..field.Name.IndexOf('>')]) is { } property)
                {
                    yield return property;
                }
            }
        }
    }

    internal static IEnumerable<(FieldInfo Field, string Key)> Of(Type type)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (var entry in Members[type].Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var names = entry.Split(':');
            var member = names[^1];
            var field = type.GetField($"<{member}>k__BackingField", flags) ?? type.GetField(member, flags)
                ?? throw new InvalidOperationException($"Missing view field {type.Name}.{member}.");
            if (field.IsDefined(typeof(NonSerializedAttribute)) || typeof(Delegate).IsAssignableFrom(field.FieldType))
            {
                throw new InvalidOperationException($"Local field {type.Name}.{member} cannot cross the wire.");
            }

            yield return (field, names[0].TrimStart('_'));
        }
    }
}
