using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;

namespace EternalWars.Core.Network;

/// <summary>
/// Writes pieces of a running game (a hero, a map object, a battle, a decision, an event) as JSON and reads them back into new objects, field by
/// field, for a LAN client's view (ADR-193). It needs no per-type code: whatever the rules keep in a hero or a town crosses the wire, and a type
/// that gains a field is carried with it.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Every instance field is written, private ones and those of base types included; delegates are not, nor a field marked
/// <see cref="NonSerializedAttribute"/>: a cache its object works out again (<c>Hero</c>'s bonus), which <see cref="CopyInto"/> clears.</item>
/// <item>Creature and map object definitions are written by id and read from the reading game's catalogs, when those hold the same id.</item>
/// <item>Lists, sets and dictionaries are written as their items; a field typed as an interface reads back a <see cref="List{T}"/>,
/// <see cref="HashSet{T}"/> or <see cref="Dictionary{TKey,TValue}"/>.</item>
/// <item>An object whose type is not the field's (a <c>Town</c> in a <c>MapObject</c> field, a decision, an event) carries its type in
/// <c>"$t"</c>; only types of the game's own assemblies are read back, never anything the message names elsewhere.</item>
/// <item>An object met twice in one piece is written once and then as <c>{"$ref": n}</c>, so shared objects stay shared.</item>
/// </list>
/// What it learns of a type (its fields, compiled getters and setters, how to make and fill a collection of it) is worked out once per process.
/// </remarks>
internal sealed class StateCodec(GameState catalogs)
{
    private const string TypeKey = "$t";
    private const string ValueKey = "$v";
    private const string RefKey = "$ref";
    private const string DefinitionKey = "$def";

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
    /// A hash of the shape of every piece the views carry (ADR-218): each type of the game's Domain assembly, by name, with the keys and types of
    /// the fields written for it. A host and a client agree on it only when the codec writes and reads the same fields; compiler-made types
    /// (closures, iterators) are left out, as they never cross the wire.
    /// </summary>
    public static string SchemaHash => Schema.Value;

    /// <summary>Writes <paramref name="value"/> as declared to be a <typeparamref name="T"/>.</summary>
    public JsonNode? Write<T>(T value) => new Writer(catalogs).Write(value, typeof(T));

    /// <summary>Writes the JSON of <see cref="Write{T}"/> (byte for byte as the node would write itself) straight to <paramref name="writer"/>.</summary>
    public void WriteTo<T>(Utf8JsonWriter writer, T value) => new Writer(catalogs).Stream(writer, value, typeof(T));

    /// <summary>
    /// Reads a <typeparamref name="T"/> written by <see cref="Write{T}"/>. JSON of another shape (an array where an object belongs, a string for a
    /// number, a missing value, a reference to nothing, a value its field cannot hold) throws <see cref="InvalidDataException"/> and nothing else:
    /// what the host sent cannot be shown, and the client drops the link.
    /// </summary>
    public T? Read<T>(JsonNode? node)
    {
        try
        {
            return (T?)new Reader(catalogs).Read(node, typeof(T));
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
    /// What <see cref="SchemaHash"/> hashes, one line per Domain type (ADR-218, ADR-229). An enum lists its names and numbers (the codec writes
    /// an enum as its number). Any other type lists the fields its Domain types declare, then the first base type outside Domain by name only
    /// (<c>Collection`1[ActiveSpell]</c>): that base's own fields belong to the runtime and differ between versions of it.
    /// </summary>
    internal static string SchemaText()
    {
        var text = new System.Text.StringBuilder();
        foreach (var type in DomainAssembly.GetTypes()
                     .Where(t => !t.IsGenericTypeDefinition && !t.IsInterface && t.FullName is { } n && !n.Contains('<', StringComparison.Ordinal))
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

    private static string NameOf(Type type) =>
        type.Assembly == DomainAssembly && !type.IsGenericType && type.FullName is { } name
            ? name
            : throw new NotSupportedException($"A LAN view cannot carry a {type} where a {type.BaseType} is expected.");

    private static Type TypeNamed(string name, Type declared)
    {
        var type = TypesByName.GetOrAdd(name, n => DomainAssembly.GetType(n, throwOnError: false));
        return type is not null && declared.IsAssignableFrom(type) && !type.IsAbstract
            ? type
            : throw new InvalidDataException($"The host sent a {name} where a {declared.Name} belongs.");
    }

    /// <summary>A null where a value type is set is its default, as <see cref="FieldInfo.SetValue(object, object)"/> made it.</summary>
    private static object? DefaultOf(Type type) =>
        type.IsValueType && Nullable.GetUnderlyingType(type) is null ? RuntimeHelpers.GetUninitializedObject(type) : null;

    private sealed class Writer(GameState catalogs)
    {
        private readonly Dictionary<object, int> _seen = new(ReferenceEqualityComparer.Instance);

        public JsonNode? Write(object? value, Type declared)
        {
            if (value is null)
            {
                return null;
            }

            var type = value.GetType();
            var shape = ShapeOf(type);
            if (shape.Scalar != ScalarKind.None)
            {
                return Scalar(value, shape.Scalar);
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
                    return new JsonObject { [DefinitionKey] = definition.Id };
                case CreatureDefinition creature when catalogs.Creatures.TryGet(creature.Id, out var known) && ReferenceEquals(known, creature):
                    return new JsonObject { [DefinitionKey] = creature.Id.Value };
                case GameState or IEventBus or Type:
                    return null;
            }

            if (!type.IsValueType)
            {
                if (_seen.TryGetValue(value, out var index))
                {
                    return new JsonObject { [RefKey] = index };
                }

                _seen[value] = _seen.Count;
            }

            if (shape.Element is { } element)
            {
                return Sequence((IEnumerable)value, element);
            }

            if (shape.Entry is { } entry)
            {
                return Entries((IEnumerable)value, entry.Key, entry.Value);
            }

            if (declared.IsInterface && declaredShape.Interface is var collection && (collection.Item is not null || collection.Entry is not null))
            {
                return collection.Entry is { } pair ? Entries((IEnumerable)value, pair.Key, pair.Value) : Sequence((IEnumerable)value, collection.Item!);
            }

            var node = new JsonObject();
            foreach (var field in shape.Access)
            {
                node[field.Key] = field.Scalar switch
                {
                    ScalarKind.Enum or ScalarKind.Integer => JsonValue.Create(field.Long!(value)),
                    ScalarKind.Char => JsonValue.Create(field.Int!(value)),
                    ScalarKind.Bool => JsonValue.Create(field.Bool!(value)),
                    ScalarKind.Floating => JsonValue.Create(field.Double!(value)),
                    ScalarKind.ULong => JsonValue.Create(field.ULong!(value).ToString(CultureInfo.InvariantCulture)),
                    ScalarKind.String or ScalarKind.ContentId => JsonValue.Create(field.Text!(value)),
                    _ => Write(field.Get(value), field.Type),
                };
            }

            return type == declared ? node : new JsonObject { [TypeKey] = NameOf(type), [ValueKey] = node };
        }

        /// <summary>What <see cref="Write"/> builds, written straight to <paramref name="json"/> as <see cref="JsonNode.WriteTo"/> would write it.</summary>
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

        private static JsonNode? Scalar(object value, ScalarKind kind) => kind switch
        {
            ScalarKind.Enum => JsonValue.Create(Convert.ToInt64(value, CultureInfo.InvariantCulture)),
            ScalarKind.String => JsonValue.Create((string)value),
            ScalarKind.ContentId => JsonValue.Create(value.ToString()!),
            ScalarKind.Bool => JsonValue.Create((bool)value),
            ScalarKind.Char => JsonValue.Create((int)(char)value),
            ScalarKind.ULong => JsonValue.Create(((ulong)value).ToString(CultureInfo.InvariantCulture)),
            ScalarKind.Floating => JsonValue.Create(Convert.ToDouble(value, CultureInfo.InvariantCulture)),
            _ => JsonValue.Create(Convert.ToInt64(value, CultureInfo.InvariantCulture)),
        };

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

        private JsonArray Sequence(IEnumerable items, Type element)
        {
            var array = new JsonArray();
            foreach (var item in items)
            {
                array.Add(Write(item, element));
            }

            return array;
        }

        private JsonArray Entries(IEnumerable entries, Type keyType, Type valueType)
        {
            var array = new JsonArray();
            foreach (var entry in entries)
            {
                var pair = ShapeOf(entry.GetType());
                var key = pair.PairKey!(entry);
                var value = pair.PairValue!(entry);
                array.Add(new JsonArray(Write(key, keyType), Write(value, valueType)));
            }

            return array;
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
                return _seen[index!.GetValue<int>()];
            }

            if (node is JsonObject definition && definition.TryGetPropertyValue(DefinitionKey, out var id) && definition.Count == 1)
            {
                var name = id!.GetValue<string>();
                return declared == typeof(CreatureDefinition)
                    ? catalogs.Creatures.TryGet(name, out var creature) ? creature : throw Unknown(name)
                    : catalogs.ObjectCatalog.TryGet(name, out var placed) ? placed : throw Unknown(name);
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

            var value = RuntimeHelpers.GetUninitializedObject(type);
            if (!type.IsValueType)
            {
                Remember(value);
            }

            var members = Expect<JsonObject>(node, type);
            foreach (var field in layout.Access)
            {
                if (members.TryGetPropertyValue(field.Key, out var member))
                {
                    field.Set(value, Read(member, field.Type));
                }
                else if (field.Type == typeof(GameState))
                {
                    field.Set(value, catalogs);
                }
            }

            return value;
        }

        private void Remember(object value) => _seen.Add(value);

        /// <summary>The node as the JSON a <paramref name="type"/> is written as (an array, an object); another throws <see cref="InvalidDataException"/>.</summary>
        private static TNode Expect<TNode>(JsonNode? node, Type type)
            where TNode : JsonNode =>
            node as TNode
            ?? throw new InvalidDataException(
                $"The host sent {(node is null ? "nothing" : node.GetValueKind().ToString())} where a {type.Name} belongs.");

        private static InvalidDataException Unknown(string definition) =>
            new($"The host's game has a {definition} this computer's game does not know: use the same version of the game and its content.");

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

    /// <summary>
    /// A type's fields (base types' first, delegates left out), the names they are written under, whether it is a scalar, a sequence or a
    /// dictionary, and, made on first use, compiled access to its fields (<see cref="FieldAccess"/>), its items and its entries. A
    /// <see cref="KeyValuePair{TKey,TValue}"/> also gets getters for its key and value.
    /// </summary>
    private sealed class Shape
    {
        private readonly Lazy<FieldAccess[]> _access;
        private readonly Lazy<(Type? Item, (Type Key, Type Value)? Entry)> _interface;
        private readonly Lazy<Type?> _concrete;
        private readonly object? _itemDefault;
        private Func<object>? _create;
        private Action<object, object?>? _add;
        private Func<string, object>? _contentId;

        public Shape(Type type)
        {
            Type = type;
            Scalar = ScalarKindOf(type);
            Underlying = Nullable.GetUnderlyingType(type);
            var fields = new List<FieldInfo>();
            var caches = new List<FieldInfo>();
            for (var t = type; t is not null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
            {
                var own = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Where(f => !typeof(Delegate).IsAssignableFrom(f.FieldType))
                    .OrderBy(f => f.MetadataToken)
                    .ToList();
                fields.InsertRange(0, own.Where(f => !IsCache(f)));
                caches.AddRange(own.Where(IsCache));
            }

            Fields = [.. fields];
            Caches = [.. caches];

            // A field is written under its own name, or with its declaring type's when a base type has a field of that name too.
            Keys = [.. Fields.Select(f => Fields.Count(o => o.Name == f.Name) > 1 ? $"{f.DeclaringType!.Name}.{f.Name}" : f.Name)];
            Element = ElementOfSequence(type);
            Entry = EntriesOf(type);
            _access = new Lazy<FieldAccess[]>(() => [.. Fields.Select((f, i) => new FieldAccess(f, Keys[i]))]);
            _interface = new(() => InterfaceShape(type));
            _concrete = new(() => ConcreteOf(type));
            _itemDefault = Element is null ? null : DefaultOf(Element);
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
            {
                (PairKey, PairValue) = (PropertyGetter(type, "Key"), PropertyGetter(type, "Value"));
            }
        }

        public Type Type { get; }

        public ScalarKind Scalar { get; }

        /// <summary>The type a <see cref="Nullable{T}"/> holds; null for any other type.</summary>
        public Type? Underlying { get; }

        public FieldInfo[] Fields { get; }

        /// <summary>The fields marked <see cref="NonSerializedAttribute"/>: never written, cleared by <see cref="CopyInto"/>.</summary>
        public FieldInfo[] Caches { get; }

        private static bool IsCache(FieldInfo field) => field.IsDefined(typeof(NonSerializedAttribute), inherit: false);

        public string[] Keys { get; }

        public FieldAccess[] Access => _access.Value;

        public Type? Element { get; }

        public (Type Key, Type Value)? Entry { get; }

        public Func<object, object?>? PairKey { get; }

        public Func<object, object?>? PairValue { get; }

        /// <summary>For an interface: the item, or key and value, of the collection it stands for (<see cref="InterfaceShape"/>).</summary>
        public (Type? Item, (Type Key, Type Value)? Entry) Interface => _interface.Value;

        /// <summary>For an interface: the collection read back for it (<see cref="ConcreteOf"/>).</summary>
        public Type? Concrete => _concrete.Value;

        /// <summary>A new, empty collection of this type; sets and dictionaries of strings compare them ordinally, as the rules' own do.</summary>
        public object Create() => (_create ??= CompileCreate())();

        /// <summary>Adds an item to a collection of this type (a sequence's <c>Add</c>, a queue's <c>Enqueue</c>); a null value-type item adds its default.</summary>
        public void Add(object collection, object? item)
        {
            _add ??= CompileAdd();
            try
            {
                _add(collection, item ?? _itemDefault);
            }
            catch (InvalidCastException e)
            {
                throw new ArgumentException($"A {Element!.Name} cannot hold what the host sent: {e.Message}", e);
            }
        }

        /// <summary>A content id of this type made from its string (its constructor, as <see cref="Activator"/> would call it).</summary>
        public object ContentId(string value)
        {
            if (_contentId is null)
            {
                if (Type.GetConstructor([typeof(string)]) is { } constructor)
                {
                    var text = Expression.Parameter(typeof(string));
                    _contentId = Expression.Lambda<Func<string, object>>(Expression.Convert(Expression.New(constructor, text), typeof(object)), text).Compile();
                }
                else
                {
                    _contentId = v => Activator.CreateInstance(Type, v)!;
                }
            }

            return _contentId(value);
        }

        private Func<object> CompileCreate()
        {
            var key = Element ?? Entry?.Key;
            var made = key == typeof(string) && Type.GetConstructor([typeof(IComparer<string>)]) is { } sorted
                    ? Expression.New(sorted, Expression.Constant(StringComparer.Ordinal, typeof(IComparer<string>)))
                : key == typeof(string) && Type.GetConstructor([typeof(IEqualityComparer<string>)]) is { } hashed
                    ? Expression.New(hashed, Expression.Constant(StringComparer.Ordinal, typeof(IEqualityComparer<string>)))
                : Expression.New(Type);
            return Expression.Lambda<Func<object>>(Expression.Convert(made, typeof(object))).Compile();
        }

        private Action<object, object?> CompileAdd()
        {
            var element = Element!;
            var add = Type.GetMethod(Type.GetGenericTypeDefinition() == typeof(Queue<>) ? "Enqueue" : "Add", [element])!;
            var collection = Expression.Parameter(typeof(object));
            var item = Expression.Parameter(typeof(object));
            var call = Expression.Call(Expression.Convert(collection, Type), add, Expression.Convert(item, element));
            return Expression.Lambda<Action<object, object?>>(call, collection, item).Compile();
        }

        private static Func<object, object?> PropertyGetter(Type type, string name)
        {
            var target = Expression.Parameter(typeof(object));
            var read = Expression.Property(Expression.Convert(target, type), name);
            return Expression.Lambda<Func<object, object?>>(Expression.Convert(read, typeof(object)), target).Compile();
        }
    }

    /// <summary>
    /// One field of a <see cref="Shape"/>: its key, a compiled getter and setter (readonly fields included), and, for a field whose type is a
    /// scalar value type or a string, a getter of the value as it is written (a number, a boolean, a string), so no value is boxed to write it.
    /// </summary>
    private sealed class FieldAccess
    {
        private readonly Action<object, object?> _set;
        private readonly object? _default;

        public FieldAccess(FieldInfo field, string key)
        {
            Key = key;
            Type = field.FieldType;
            _default = DefaultOf(Type);
            var target = Expression.Parameter(typeof(object));
            var read = Expression.Field(Expression.Convert(target, field.DeclaringType!), field);
            Get = Expression.Lambda<Func<object, object?>>(Expression.Convert(read, typeof(object)), target).Compile();
            _set = Setter(field);

            // A field of a scalar value type (or a string) holds a value of exactly that type, so its kind is known without looking at the value.
            Scalar = (Type.IsValueType && Type != typeof(IntPtr) && Type != typeof(UIntPtr)) || Type == typeof(string) ? ScalarKindOf(Type) : ScalarKind.None;
            switch (Scalar)
            {
                case ScalarKind.Enum or ScalarKind.Integer:
                    // Checked, as Convert.ToInt64 is (an enum over ulong beyond long's range throws).
                    var number = Scalar == ScalarKind.Enum ? Expression.Convert(read, Enum.GetUnderlyingType(Type)) : (Expression)read;
                    Long = Compile<long>(Expression.ConvertChecked(number, typeof(long)), target);
                    break;
                case ScalarKind.Char:
                    Int = Compile<int>(Expression.Convert(read, typeof(int)), target);
                    break;
                case ScalarKind.Bool:
                    Bool = Compile<bool>(read, target);
                    break;
                case ScalarKind.Floating:
                    Double = Compile<double>(Expression.Convert(read, typeof(double)), target);
                    break;
                case ScalarKind.ULong:
                    ULong = Compile<ulong>(read, target);
                    break;
                case ScalarKind.String:
                    Text = Compile<string?>(read, target);
                    break;
                case ScalarKind.ContentId:
                    var toString = Type.GetMethod(nameof(ToString), Type.EmptyTypes)!;
                    Text = Compile<string?>(
                        toString.DeclaringType == Type
                            ? Expression.Call(read, toString)
                            : Expression.Call(Expression.Convert(read, typeof(object)), typeof(object).GetMethod(nameof(ToString))!),
                        target);
                    break;
            }
        }

        public string Key { get; }

        public Type Type { get; }

        public ScalarKind Scalar { get; }

        public Func<object, object?> Get { get; }

        public Func<object, long>? Long { get; }

        public Func<object, int>? Int { get; }

        public Func<object, bool>? Bool { get; }

        public Func<object, double>? Double { get; }

        public Func<object, ulong>? ULong { get; }

        public Func<object, string?>? Text { get; }

        /// <summary>Sets the field as <see cref="FieldInfo.SetValue(object, object)"/> did: a null value type is its default, a value of another type an <see cref="ArgumentException"/>.</summary>
        public void Set(object target, object? value)
        {
            try
            {
                _set(target, value ?? _default);
            }
            catch (InvalidCastException e)
            {
                throw new ArgumentException($"The field {Key} of a {target.GetType().Name} cannot hold what the host sent: {e.Message}", e);
            }
        }

        private static Func<object, T> Compile<T>(Expression body, ParameterExpression target) =>
            Expression.Lambda<Func<object, T>>(body, target).Compile();

        /// <summary>A setter that also sets readonly fields (records' and primary constructors'), which expression trees cannot.</summary>
        private static Action<object, object?> Setter(FieldInfo field)
        {
            var owner = field.DeclaringType!;
            var method = new DynamicMethod($"Set{field.Name}", null, [typeof(object), typeof(object)], typeof(StateCodec).Module, skipVisibility: true);
            var il = method.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(owner.IsValueType ? OpCodes.Unbox : OpCodes.Castclass, owner);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Unbox_Any, field.FieldType);
            il.Emit(OpCodes.Stfld, field);
            il.Emit(OpCodes.Ret);
            return method.CreateDelegate<Action<object, object?>>();
        }
    }
}
