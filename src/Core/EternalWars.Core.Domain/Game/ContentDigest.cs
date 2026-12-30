using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// Fingerprint of the content tables a game plays with (ADR-780): two games with equal digests ask the same prices, give creatures, heroes,
/// artifacts and spells the same numbers and map objects the same shapes. It is taken from the catalogs in use, so a designer's file counts as
/// the shipped table does. What no rule reads is left out: shown texts, looks (<see cref="LeftOut"/>) and the order of the rows.
/// </summary>
/// <remarks>Rules written in code (skills, experience, battle formulas, what a campfire or a bank gives) are in no table and leave no trace in it.</remarks>
public static class ContentDigest
{
    /// <summary>
    /// The columns no rule reads: the names and notes shown, a hero's costume, how scenery is dressed and the Hall's column a building stands in.
    /// Every other property of a definition counts, a new one too until it is listed here.
    /// </summary>
    internal static readonly IReadOnlySet<(Type Definition, string Property)> LeftOut = new HashSet<(Type, string)>
    {
        (typeof(CreatureDefinition), nameof(CreatureDefinition.Name)),
        (typeof(HeroDefinition), nameof(HeroDefinition.Name)),
        (typeof(HeroDefinition), nameof(HeroDefinition.Figure)),
        (typeof(BuildingLevel), nameof(BuildingLevel.Name)),
        (typeof(BuildingLevel), nameof(BuildingLevel.Kind)),
        (typeof(ArtifactDefinition), nameof(ArtifactDefinition.Name)),
        (typeof(ArtifactDefinition), nameof(ArtifactDefinition.Notes)),
        (typeof(ArtifactSetDefinition), nameof(ArtifactSetDefinition.Name)),
        (typeof(ArtifactSetDefinition), nameof(ArtifactSetDefinition.Notes)),
        (typeof(SpellDefinition), nameof(SpellDefinition.Name)),
        (typeof(SpellDefinition), nameof(SpellDefinition.Notes)),
        (typeof(MapObjectDefinition), nameof(MapObjectDefinition.Name)),
        (typeof(MapObjectDefinition), nameof(MapObjectDefinition.Dressing)),
    };

    /// <summary>The digests worked out so far: catalogs never change, and a host asks for its own at every join.</summary>
    private static readonly ConditionalWeakTable<ContentCatalogs, string> Known = [];

    /// <summary>The digest of <paramref name="content"/>: 16 hex digits.</summary>
    public static string Of(ContentCatalogs content) => Known.GetValue(content, static c =>
    {
        using var hash = new DigestHash();
        new Tables(hash).Write(c);
        return hash.Finish();
    });

    /// <summary>The text the digest is the hash of, a line per definition (handy when two digests differ).</summary>
    public static string Describe(ContentCatalogs content)
    {
        using var text = new DigestText();
        new Tables(text).Write(content);
        return text.ToString();
    }

    /// <summary>
    /// What the digest writes of a definition or a value inside one: every public property that can be set and is not <see cref="LeftOut"/>. What
    /// a type works out from those (a kept fight value, a bit set of capabilities) follows from them.
    /// </summary>
    internal static IReadOnlyList<PropertyInfo> PropertiesOf(Type type) =>
    [
        .. type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(p => p.CanWrite && p.GetIndexParameters().Length == 0 && !LeftOut.Contains((type, p.Name)))
            .OrderBy(p => p.Name, StringComparer.Ordinal),
    ];

    /// <summary>A content id (ADR-243) is written as its string.</summary>
    internal static bool IsContentId(Type type) =>
        type.IsValueType && type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IContentId<>));

    private sealed class Tables(DigestWriter w)
    {
        private readonly Dictionary<Type, IReadOnlyList<PropertyInfo>?> _properties = [];

        private sealed record DwellingLayout(CreatureId Creature, Footprint Footprint);

        public void Write(ContentCatalogs content)
        {
            Rows("creature", content.Creatures.All, c => c.Id.Value);
            Rows("hero", content.Heroes.All, h => h.Id.Value);
            Buildings("", content.Buildings);
            foreach (var town in content.Buildings.TownTypes.Order())
            {
                Buildings(town.Value, content.Buildings.For(town));
            }

            Rows("artifact", content.Artifacts.All, a => a.Id.Value);
            Rows("artifact-set", content.Artifacts.Sets, s => s.Id);
            Rows("spell", content.Spells.All, s => s.Id.Value);
            Rows("object", content.Objects.All, o => o.Id);
            // These cells affect routes and placement but share the ordinary dwelling's catalog id.
            if (content.Objects.TryGet(BuiltInMapObjects.Dwelling, out var site))
            {
                var layouts = content.Creatures.All.Select(c => new DwellingLayout(c.Id, BuiltInMapObjects.DwellingFor(site, c.Id).Footprint));
                Rows("dwelling", layouts.Where(l => l.Footprint != site.Footprint), l => l.Creature.Value);
            }
            Rows("terrain", content.Terrains.All, t => t.Terrain.ToString());
        }

        /// <summary>A town's whole list, as it builds from it: the shared rows its own ones do not replace, and those.</summary>
        private void Buildings(string town, BuildingCatalog list) =>
            Rows($"building {town}", list.Buildings.SelectMany(b => Enumerable.Range(1, list.MaxLevel(b)).Select(level => list.Get(b, level))),
                l => string.Create(CultureInfo.InvariantCulture, $"{l.Building} {l.Level:00}"));

        private void Rows<T>(string table, IEnumerable<T> rows, Func<T, string> id)
        {
            foreach (var row in rows.OrderBy(id, StringComparer.Ordinal))
            {
                w.Append(table);
                w.Append(' ');
                Value(row);
                w.Append('\n');
            }
        }

        private void Value(object? value)
        {
            switch (value)
            {
                case null:
                    w.Append('-');
                    break;
                case string text:
                    Text(text);
                    break;
                case bool flag:
                    w.Append(flag ? "yes" : "no");
                    break;
                case IFormattable number: // numbers and enums
                    w.Append(number.ToString(null, CultureInfo.InvariantCulture));
                    break;
                case Footprint shape: // whether it has an entrance shows in its cells
                    List(shape.Rows);
                    break;
                case IDictionary entries:
                    Entries(entries);
                    break;
                case IEnumerable items:
                    List(items);
                    break;
                default:
                    Members(value);
                    break;
            }
        }

        /// <summary>Quoted, so a text never runs into what stands beside it.</summary>
        private void Text(string text)
        {
            w.Append('"');
            w.Append(text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal));
            w.Append('"');
        }

        private void List(IEnumerable items)
        {
            w.Append('[');
            foreach (var item in items)
            {
                Value(item);
                w.Append(';');
            }

            w.Append(']');
        }

        private void Entries(IDictionary entries)
        {
            w.Append('[');
            foreach (var key in entries.Keys.Cast<object>().OrderBy(k => k.ToString(), StringComparer.Ordinal))
            {
                Value(key);
                w.Append(':');
                Value(entries[key]);
                w.Append(';');
            }

            w.Append(']');
        }

        /// <summary>A record by its type (a field may hold one of several) and its properties; an id as its string.</summary>
        private void Members(object value)
        {
            var type = value.GetType();
            if (!_properties.TryGetValue(type, out var properties))
            {
                properties = IsContentId(type) ? null : PropertiesOf(type);
                _properties[type] = properties;
            }

            if (properties is null)
            {
                Text(value.ToString()!);
                return;
            }

            w.Append(type.Name);
            w.Append('{');
            foreach (var property in properties)
            {
                w.Append(property.Name);
                w.Append('=');
                Value(property.GetValue(value));
                w.Append(' ');
            }

            w.Append('}');
        }
    }
}
