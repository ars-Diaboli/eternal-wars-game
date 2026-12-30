using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;

namespace EternalWars.Core.Network;

/// <summary>
/// Writes pieces of a running game (a hero, a map object, a battle, a decision, an event) as JSON and reads them back into new objects, field by
/// field, for a LAN client's view (ADR-193). Domain values use the explicit contracts in <see cref="ViewFields"/> (ADR-640).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Only listed members travel. A cache marked <see cref="NonSerializedAttribute"/> is cleared by <see cref="CopyInto"/>.</item>
/// <item>Creature and map object definitions are written by id and read from the reading game's catalogs, when those hold the same id.</item>
/// <item>Lists, sets and dictionaries are written as their items; a field typed as an interface reads back a <see cref="List{T}"/>,
/// <see cref="HashSet{T}"/> or <see cref="Dictionary{TKey,TValue}"/>.</item>
/// <item>An object whose type is not the field's (a <c>Town</c> in a <c>MapObject</c> field, a decision, an event) carries its type in
/// <c>"$t"</c>; only types of the game's own assemblies are read back, never anything the message names elsewhere.</item>
/// <item>An object met twice in one piece is written once and then as <c>{"$ref": n}</c>, so shared objects stay shared.</item>
/// </list>
/// What it learns of a type (its fields, compiled getters and setters, how to make and fill a collection of it) is worked out once per process.
/// </remarks>
internal sealed partial class StateCodec(GameState catalogs)
{
    private const string TypeKey = "$t";
    private const string ValueKey = "$v";
    private const string RefKey = "$ref";
    private const string DefinitionKey = "$def";
    private const string AlternateSiteKey = "$legacySite";

    private static readonly Assembly DomainAssembly = typeof(GameState).Assembly;
    private static readonly ConcurrentDictionary<Type, Shape> ShapesByType = new();
    private static readonly ConcurrentDictionary<string, Type?> TypesByName = new(StringComparer.Ordinal);

    private static readonly Lazy<string> Schema = new(ComputeSchema);

    /// <summary>How a scalar is written: as a number, a string or a boolean (<see cref="ScalarKindOf"/>).</summary>
    private enum ScalarKind
    {
        None,
        Enum,
        String,
        ContentId,
        Bool,
        Char,
        ULong,
        Floating,
        Integer,
    }

    /// <summary>
    /// A hash of the shape of every piece the views carry (ADR-218): each contracted Domain type and enum, by name, with the keys and types of
    /// the fields written for it. A host and a client agree on it only when the codec writes and reads the same fields; compiler-made types
    /// (closures, iterators) are left out, as they never cross the wire.
    /// </summary>
    public static string SchemaHash => Schema.Value;

    // Two layouts can share an id for different creature lines or for new sites alongside older ones.
    private static MapObjectDefinition? AlternateSite(GameState state, string id)
    {
        if (id == BuiltInMapObjects.VerticalCombatPlace)
            return BuiltInMapObjects.LegacyVerticalCombatPlace;
        if (!state.ObjectCatalog.TryGet(id, out var site))
            return null;
        var alternate = id == BuiltInMapObjects.Dwelling ? BuiltInMapObjects.SmallDwelling(site) : BuiltInMapObjects.Legacy(site);
        return ReferenceEquals(alternate, site) ? null : alternate;
    }

    /// <summary>Writes <paramref name="value"/> as declared to be a <typeparamref name="T"/>.</summary>
    public JsonNode? Write<T>(T value)
    {
        var buffer = new System.Buffers.ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer))
        {
            WriteTo(json, value);
        }

        return JsonNode.Parse(buffer.WrittenSpan);
    }

    /// <summary>Writes the JSON of <see cref="Write{T}"/> (byte for byte as the node would write itself) straight to <paramref name="writer"/>.</summary>
    public void WriteTo<T>(Utf8JsonWriter writer, T value) => new Writer(catalogs).Stream(writer, value, typeof(T));

    /// <summary>
    /// Reads a <typeparamref name="T"/> written by <see cref="Write{T}"/>. JSON of another shape (an array where an object belongs, a string for a
    /// number, a missing value, a reference to nothing, a value its field cannot hold) throws <see cref="InvalidDataException"/> and nothing else:
    /// what the host sent cannot be shown, and the client drops the link. So do lines of text without end (<see cref="HostLines.CanBeWritten"/>):
    /// <paramref name="lines"/> is what those of the piece's message may still take, an allowance of the piece's own when null.
    /// </summary>
    public T? Read<T>(JsonNode? node, HostLines? lines = null)
    {
        try
        {
            var reader = new Reader(catalogs);
            var piece = (T?)reader.Read(node, typeof(T));
            return (lines ?? new HostLines()).CanBeWritten(reader.Lines)
                ? piece
                : throw new InvalidDataException($"The host sent a {typeof(T).Name} whose lines cannot be written out.");
        }
        catch (Exception e) when (e is not InvalidDataException && IsShapeMismatch(e))
        {
            throw new InvalidDataException($"The host sent a {typeof(T).Name} of another shape: {e.Message}", e);
        }
    }

    /// <summary>
    /// Whether <paramref name="e"/> is what reading JSON of another shape, or putting such a piece into a view, throws: a cast, a null, a value out
    /// of range or of another kind. <see cref="InvalidDataException"/> itself is one too.
    /// </summary>
    internal static bool IsShapeMismatch(Exception e) =>
        e is InvalidDataException or InvalidCastException or NullReferenceException or InvalidOperationException or FormatException
            or ArithmeticException or ArgumentException or IndexOutOfRangeException or KeyNotFoundException or MemberAccessException
            or NotSupportedException;

    /// <summary>
    /// Gives <paramref name="target"/> every field of <paramref name="source"/>, an object of the same type just read: the views that hold the
    /// target (a hero's figure on the map, an open town screen) see the new values.
    /// </summary>
    public static void CopyInto(object target, object source)
    {
        if (target.GetType() != source.GetType())
        {
            throw new ArgumentException($"A {source.GetType().Name} cannot be copied into a {target.GetType().Name}.", nameof(source));
        }

        var shape = ShapeOf(target.GetType());
        foreach (var field in shape.Access)
        {
            field.Set(target, field.Get(source));
        }

        foreach (var cache in shape.Caches)
        {
            cache.SetValue(target, cache.FieldType.IsValueType ? Activator.CreateInstance(cache.FieldType) : null);
        }
    }

    private static string ComputeSchema()
    {
        var digest = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(SchemaText()));
        return Convert.ToHexString(digest, 0, 8);
    }

    /// <summary>
    /// What <see cref="SchemaHash"/> hashes, one line per contracted type and enum (ADR-218, ADR-229). An enum lists its names and numbers (the codec writes
    /// an enum as its number). Any other type lists the fields its Domain types declare, then the first base type outside Domain by name only
    /// (<c>Collection`1[ActiveSpell]</c>): that base's own fields belong to the runtime and differ between versions of it.
    /// </summary>
    internal static string SchemaText()
    {
        var text = new System.Text.StringBuilder();
        foreach (var type in DomainAssembly.GetTypes()
                     .Where(t => t.IsEnum || ViewFields.Projected(t))
                     .OrderBy(t => t.FullName, StringComparer.Ordinal))
        {
            text.Append(type.FullName).Append('{');
            if (type.IsEnum)
            {
                foreach (var name in Enum.GetNames(type))
                {
                    var number = Convert.ToInt64(Enum.Parse(type, name), CultureInfo.InvariantCulture);
                    text.Append(name).Append('=').Append(number.ToString(CultureInfo.InvariantCulture)).Append(';');
                }
            }
            else
            {
                var shape = ShapeOf(type);
                if (shape.Element is { } item)
                {
                    text.Append("sequence:").Append(SchemaName(item)).Append(';');
                }

                for (var i = 0; i < shape.Fields.Length; i++)
                {
                    if (shape.Fields[i].DeclaringType!.Assembly == DomainAssembly)
                    {
                        text.Append(shape.Keys[i]).Append(':').Append(SchemaName(shape.Fields[i].FieldType)).Append(';');
                    }
                }

                var outside = type.BaseType;
                while (outside is not null && outside.Assembly == DomainAssembly)
                {
                    outside = outside.BaseType;
                }

                if (outside is not null && outside != typeof(object) && outside != typeof(ValueType))
                {
                    text.Append(':').Append(SchemaName(outside));
                }
            }

            text.Append("}\n");
        }

        return text.ToString();
    }

    /// <summary>A type's name without its assembly's version, so two computers on different runtimes agree: <c>List`1[Hero]</c>.</summary>
    private static string SchemaName(Type type) =>
        type.IsGenericType
            ? $"{type.Namespace}.{type.Name}[{string.Join(',', type.GetGenericArguments().Select(SchemaName))}]"
            : type.IsArray ? SchemaName(type.GetElementType()!) + "[]" : type.FullName ?? type.Name;

    /// <summary>What the codec needs to know of a type, worked out once per process (<see cref="Shape"/>).</summary>
    private static Shape ShapeOf(Type type) => ShapesByType.TryGetValue(type, out var shape) ? shape : ShapesByType.GetOrAdd(type, t => new Shape(t));

    /// <summary>Whether a value of the type is written as a scalar, and as which: primitives, enums, strings, decimals and content ids.</summary>
    private static ScalarKind ScalarKindOf(Type type) =>
        type.IsEnum ? ScalarKind.Enum
        : type == typeof(string) ? ScalarKind.String
        : type == typeof(decimal) ? ScalarKind.Floating
        : type.IsPrimitive
            ? type == typeof(bool) ? ScalarKind.Bool
            : type == typeof(char) ? ScalarKind.Char
            : type == typeof(ulong) ? ScalarKind.ULong
            : type == typeof(double) || type == typeof(float) ? ScalarKind.Floating
            : ScalarKind.Integer
        : IsContentId(type) ? ScalarKind.ContentId
        : ScalarKind.None;

    /// <summary>A content id (ADR-243): written as its string, like a string.</summary>
    private static bool IsContentId(Type type) =>
        type.IsValueType && type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IContentId<>));

    private static Type? ElementOfSequence(Type type)
    {
        if (type.IsArray)
        {
            return type.GetElementType();
        }

        // ActiveSpellList rebuilds its derived modifiers from the list on first use.
        if (type.BaseType == typeof(System.Collections.ObjectModel.Collection<ActiveSpell>) && ViewFields.Projected(type))
        {
            return typeof(ActiveSpell);
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() is var definition &&
            (definition == typeof(List<>) || definition == typeof(HashSet<>) || definition == typeof(SortedSet<>) || definition == typeof(Queue<>)))
        {
            return type.GetGenericArguments()[0];
        }

        return null;
    }

    private static (Type Key, Type Value)? EntriesOf(Type type)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() is var definition &&
            (definition == typeof(Dictionary<,>) || definition == typeof(SortedDictionary<,>)))
        {
            var arguments = type.GetGenericArguments();
            return (arguments[0], arguments[1]);
        }

        return null;
    }

    /// <summary>For a field typed as a collection interface: its item type, or its key and value types.</summary>
    private static (Type? Item, (Type Key, Type Value)? Entry) InterfaceShape(Type type)
    {
        if (!type.IsInterface)
        {
            return (null, null);
        }

        foreach (var candidate in type.GetInterfaces().Prepend(type))
        {
            if (candidate.IsGenericType)
            {
                var definition = candidate.GetGenericTypeDefinition();
                if (definition == typeof(IReadOnlyDictionary<,>) || definition == typeof(IDictionary<,>))
                {
                    var arguments = candidate.GetGenericArguments();
                    return (null, (arguments[0], arguments[1]));
                }
            }
        }

        foreach (var candidate in type.GetInterfaces().Prepend(type))
        {
            if (candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                return (candidate.GetGenericArguments()[0], null);
            }
        }

        return (null, null);
    }

    /// <summary>The collection a field typed as an interface reads back as; null when a view cannot hold one.</summary>
    private static Type? ConcreteOf(Type type)
    {
        var (item, entry) = InterfaceShape(type);
        return entry is { } pair ? typeof(Dictionary<,>).MakeGenericType(pair.Key, pair.Value)
            : item is not null && type.IsGenericType && type.GetGenericTypeDefinition() is var shape
                && (shape == typeof(IReadOnlySet<>) || shape == typeof(ISet<>)) ? typeof(HashSet<>).MakeGenericType(item)
            : item is not null ? typeof(List<>).MakeGenericType(item)
            : null;
    }

    private static void RequireContract(Type type)
    {
        if (type.Assembly == DomainAssembly && !ViewFields.Projected(type))
        {
            throw new InvalidDataException($"No LAN view contract for {type.Name}.");
        }
    }

    private static string NameOf(Type type) =>
        ViewFields.Projected(type) && type.FullName is { } name
            ? name
            : throw new NotSupportedException($"A LAN view cannot carry a {type} where a {type.BaseType} is expected.");

    private static Type TypeNamed(string name, Type declared)
    {
        var type = TypesByName.GetOrAdd(name, n => DomainAssembly.GetType(n, throwOnError: false));
        return type is not null && ViewFields.Projected(type) && declared.IsAssignableFrom(type) && !type.IsAbstract
            ? type
            : throw new InvalidDataException($"The host sent a {name} where a {declared.Name} belongs.");
    }

    /// <summary>A null where a value type is set is its default, as <see cref="FieldInfo.SetValue(object, object)"/> made it.</summary>
    private static object? DefaultOf(Type type) =>
        type.IsValueType && Nullable.GetUnderlyingType(type) is null ? RuntimeHelpers.GetUninitializedObject(type) : null;

    private sealed class Writer(GameState catalogs)
    {
        private readonly Dictionary<object, int> _seen = new(ReferenceEqualityComparer.Instance);

        public void Stream(Utf8JsonWriter json, object? value, Type declared)
        {
            if (value is null)
            {
                json.WriteNullValue();
                return;
            }

            var type = value.GetType();
            var shape = ShapeOf(type);
            if (shape.Scalar != ScalarKind.None)
            {
                StreamScalar(json, value, shape.Scalar);
                return;
            }

            var declaredShape = ShapeOf(declared);
            if (declaredShape.Underlying is { } underlying)
            {
                declared = underlying;
                declaredShape = ShapeOf(underlying);
            }

            switch (value)
            {
                case MapObjectDefinition definition when catalogs.ObjectCatalog.TryGet(definition.Id, out var known) && ReferenceEquals(known, definition):
                    json.WriteStartObject();
                    json.WriteString(DefinitionKey, definition.Id);
                    json.WriteEndObject();
                    return;
                case MapObjectDefinition definition when ReferenceEquals(definition, AlternateSite(catalogs, definition.Id)):
                    json.WriteStartObject();
                    json.WriteString(AlternateSiteKey, definition.Id);
                    json.WriteEndObject();
                    return;
                case CreatureDefinition creature when catalogs.Creatures.TryGet(creature.Id, out var known) && ReferenceEquals(known, creature):
                    json.WriteStartObject();
                    json.WriteString(DefinitionKey, creature.Id.Value);
                    json.WriteEndObject();
                    return;
                case GameState or IEventBus or Type:
                    json.WriteNullValue();
                    return;
            }

            if (!type.IsValueType)
            {
                if (_seen.TryGetValue(value, out var index))
                {
                    json.WriteStartObject();
                    json.WriteNumber(RefKey, index);
                    json.WriteEndObject();
                    return;
                }

                _seen[value] = _seen.Count;
            }

            if (shape.Element is { } element)
            {
                StreamSequence(json, (IEnumerable)value, element);
                return;
            }

            if (shape.Entry is { } entry)
            {
                StreamEntries(json, (IEnumerable)value, entry.Key, entry.Value);
                return;
            }

            if (declared.IsInterface && declaredShape.Interface is var collection && (collection.Item is not null || collection.Entry is not null))
            {
                if (collection.Entry is { } pair)
                {
                    StreamEntries(json, (IEnumerable)value, pair.Key, pair.Value);
                }
                else
                {
                    StreamSequence(json, (IEnumerable)value, collection.Item!);
                }

                return;
            }

            RequireContract(type);
            var typed = type != declared;
            if (typed)
            {
                json.WriteStartObject();
                json.WriteString(TypeKey, NameOf(type));
                json.WritePropertyName(ValueKey);
            }

            json.WriteStartObject();
            foreach (var field in shape.Access)
            {
                json.WritePropertyName(field.Key);
                switch (field.Scalar)
                {
                    case ScalarKind.Enum or ScalarKind.Integer:
                        json.WriteNumberValue(field.Long!(value));
                        break;
                    case ScalarKind.Char:
                        json.WriteNumberValue(field.Int!(value));
                        break;
                    case ScalarKind.Bool:
                        json.WriteBooleanValue(field.Bool!(value));
                        break;
                    case ScalarKind.Floating:
                        json.WriteNumberValue(field.Double!(value));
                        break;
                    case ScalarKind.ULong:
                        json.WriteStringValue(field.ULong!(value).ToString(CultureInfo.InvariantCulture));
                        break;
                    case ScalarKind.String or ScalarKind.ContentId:
                        WriteText(json, field.Text!(value));
                        break;
                    default:
                        Stream(json, field.Get(value), field.Type);
                        break;
                }
            }

            json.WriteEndObject();
            if (typed)
            {
                json.WriteEndObject();
            }
        }

        private static void StreamScalar(Utf8JsonWriter json, object value, ScalarKind kind)
        {
            switch (kind)
            {
                case ScalarKind.String:
                    json.WriteStringValue((string)value);
                    break;
                case ScalarKind.ContentId:
                    WriteText(json, value.ToString());
                    break;
                case ScalarKind.Bool:
                    json.WriteBooleanValue((bool)value);
                    break;
                case ScalarKind.Char:
                    json.WriteNumberValue((int)(char)value);
                    break;
                case ScalarKind.ULong:
                    json.WriteStringValue(((ulong)value).ToString(CultureInfo.InvariantCulture));
                    break;
                case ScalarKind.Floating:
                    json.WriteNumberValue(Convert.ToDouble(value, CultureInfo.InvariantCulture));
                    break;
                default:
                    json.WriteNumberValue(Convert.ToInt64(value, CultureInfo.InvariantCulture));
                    break;
            }
        }

        /// <summary>A string as its node writes it: a null one (of which <c>JsonValue.Create</c> makes no node) as null.</summary>
        private static void WriteText(Utf8JsonWriter json, string? text)
        {
            if (text is null)
            {
                json.WriteNullValue();
            }
            else
            {
                json.WriteStringValue(text);
            }
        }

        private void StreamSequence(Utf8JsonWriter json, IEnumerable items, Type element)
        {
            json.WriteStartArray();
            foreach (var item in items)
            {
                Stream(json, item, element);
            }

            json.WriteEndArray();
        }

        private void StreamEntries(Utf8JsonWriter json, IEnumerable entries, Type keyType, Type valueType)
        {
            json.WriteStartArray();
            foreach (var entry in entries)
            {
                var pair = ShapeOf(entry.GetType());
                json.WriteStartArray();
                Stream(json, pair.PairKey!(entry), keyType);
                Stream(json, pair.PairValue!(entry), valueType);
                json.WriteEndArray();
            }

            json.WriteEndArray();
        }
    }

    private sealed class Reader(GameState catalogs)
    {
        private readonly List<object> _seen = [];

        /// <summary>Every line in the piece, once for each place that shows it: a reference shows its line again.</summary>
        public List<KeyedLine> Lines { get; } = [];

        public object? Read(JsonNode? node, Type declared)
        {
            if (node is null)
            {
                return declared == typeof(GameState) ? catalogs : null;
            }

            var shape = ShapeOf(declared);
            if (shape.Underlying is { } underlying)
            {
                declared = underlying;
                shape = ShapeOf(underlying);
            }

            if (shape.Scalar != ScalarKind.None)
            {
                return Scalar(node, shape);
            }

            if (node is JsonObject reference && reference.TryGetPropertyValue(RefKey, out var index) && reference.Count == 1)
            {
                return Again(index!.GetValue<int>());
            }

            if (node is JsonObject definition && definition.TryGetPropertyValue(DefinitionKey, out var id) && definition.Count == 1)
            {
                var name = id!.GetValue<string>();
                return declared == typeof(CreatureDefinition)
                    ? catalogs.Creatures.TryGet(name, out var creature) ? creature : throw Unknown(name)
                    : catalogs.ObjectCatalog.TryGet(name, out var placed) ? placed : throw Unknown(name);
            }

            if (declared == typeof(MapObjectDefinition) && node is JsonObject { Count: 1 } alternate && alternate.TryGetPropertyValue(AlternateSiteKey, out var siteId))
            {
                var name = siteId!.GetValue<string>();
                return AlternateSite(catalogs, name) ?? throw Unknown(name);
            }

            var type = declared;
            if (node is JsonObject typed && typed.TryGetPropertyValue(TypeKey, out var typeName) && typed.Count == 2)
            {
                type = TypeNamed(typeName!.GetValue<string>(), declared);
                node = typed[ValueKey];
            }

            if (type.IsArray)
            {
                var items = Expect<JsonArray>(node, type);
                var array = Array.CreateInstance(type.GetElementType()!, items.Count);
                Remember(array);
                for (var i = 0; i < items.Count; i++)
                {
                    array.SetValue(Read(items[i], type.GetElementType()!), i);
                }

                return array;
            }

            if (type.IsInterface)
            {
                type = ShapeOf(type).Concrete
                       ?? throw new InvalidDataException($"The host sent something for a {type.Name}, which a view cannot hold.");
            }

            var layout = ShapeOf(type);
            if (layout.Element is { } element)
            {
                var collection = layout.Create();
                Remember(collection);
                foreach (var item in Expect<JsonArray>(node, type))
                {
                    layout.Add(collection, Read(item, element));
                }

                return collection;
            }

            if (layout.Entry is { } entries)
            {
                var dictionary = (IDictionary)layout.Create();
                Remember(dictionary);
                foreach (var pair in Expect<JsonArray>(node, type))
                {
                    var both = Expect<JsonArray>(pair, type);
                    dictionary[Read(both[0], entries.Key)!] = Read(both[1], entries.Value);
                }

                return dictionary;
            }

            if (type.Assembly != DomainAssembly && type.Assembly != typeof(StateCodec).Assembly && !(type.IsGenericType && type.Namespace == "System"))
            {
                throw new InvalidDataException($"A view holds no {type}.");
            }

            RequireContract(type);
            var value = RuntimeHelpers.GetUninitializedObject(type);
            if (!type.IsValueType)
            {
                Remember(value);
            }

            var members = Expect<JsonObject>(node, type);
            if (members.Count != layout.Access.Length)
            {
                throw new InvalidDataException($"Wrong member count for {type.Name}.");
            }
            foreach (var field in layout.Access)
            {
                if (members.TryGetPropertyValue(field.Key, out var member))
                {
                    field.Set(value, Read(member, field.Type));
                }
                else
                {
                    throw new InvalidDataException($"Missing member {type.Name}.{field.Key}.");
                }
            }

            return value;
        }

        private void Remember(object value)
        {
            _seen.Add(value);
            NoteLine(value);
        }

        /// <summary>The object at <paramref name="index"/>, written before; or being read, when the host refers to what holds the reference.</summary>
        private object Again(int index)
        {
            NoteLine(_seen[index]);
            return _seen[index];
        }

        private void NoteLine(object value)
        {
            if (value is KeyedLine line)
            {
                Lines.Add(line);
            }
        }

        /// <summary>The node as the JSON a <paramref name="type"/> is written as (an array, an object); another throws <see cref="InvalidDataException"/>.</summary>
        private static TNode Expect<TNode>(JsonNode? node, Type type)
            where TNode : JsonNode =>
            node as TNode
            ?? throw new InvalidDataException(
                $"The host sent {(node is null ? "nothing" : node.GetValueKind().ToString())} where a {type.Name} belongs.");

        private static InvalidDataException Unknown(string definition) => new(Texts.Line("lan.fail.unknown-content", ("definition", definition)));

        private static object Scalar(JsonNode node, Shape shape)
        {
            var type = shape.Type;
            return shape.Scalar switch
            {
                ScalarKind.Enum => Enum.ToObject(type, node.GetValue<long>()),
                ScalarKind.String => node.GetValue<string>(),
                ScalarKind.ContentId => shape.ContentId(node.GetValue<string>()),
                ScalarKind.Bool => node.GetValue<bool>(),
                ScalarKind.Char => (char)node.GetValue<int>(),
                ScalarKind.ULong => ulong.Parse(node.GetValue<string>(), CultureInfo.InvariantCulture),
                _ when type == typeof(double) => node.GetValue<double>(),
                _ when type == typeof(float) => (float)node.GetValue<double>(),
                _ when type == typeof(decimal) => (decimal)node.GetValue<double>(),
                _ => Convert.ChangeType(node.GetValue<long>(), type, CultureInfo.InvariantCulture),
            };
        }
    }
}
