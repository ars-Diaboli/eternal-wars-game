using System.Text.Json;
using System.Text.Json.Serialization;

namespace EternalWars.Core.Data;

/// <summary>
/// Reads a list of objects or strings that may hold no null (ADR-526): the file formats' lists never do, so a null in one is a damaged or hostile
/// file, refused as the reader reads it (<see cref="JsonDefaults.Strict"/>). The nullable annotations the reader respects reach a list, not its
/// elements.
/// </summary>
internal sealed class NoNullElements : JsonConverterFactory
{
    private static readonly Type[] Lists = [typeof(IReadOnlyList<>), typeof(List<>), typeof(IList<>), typeof(IReadOnlyCollection<>), typeof(ICollection<>), typeof(IEnumerable<>)];

    public override bool CanConvert(Type typeToConvert) =>
        ElementOf(typeToConvert) is { IsValueType: false } element && element != typeof(object);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(Converter<,>).MakeGenericType(typeToConvert, ElementOf(typeToConvert)!))!;

    private static Type? ElementOf(Type type) =>
        type.IsArray && type.GetArrayRank() == 1 ? type.GetElementType()
        : type.IsGenericType && Lists.Contains(type.GetGenericTypeDefinition()) ? type.GetGenericArguments()[0]
        : null;

    private sealed class Converter<TList, T> : JsonConverter<TList>
        where T : class
    {
        public override TList Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartArray)
            {
                throw new JsonException($"A list of {typeof(T).Name} is not a list.");
            }

            var list = new List<T>();
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                list.Add(JsonSerializer.Deserialize<T>(ref reader, options) ?? throw new JsonException($"A list of {typeof(T).Name} holds a null."));
            }

            return (TList)(object)(typeof(TList).IsArray ? list.ToArray() : list);
        }

        public override void Write(Utf8JsonWriter writer, TList value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer);
            writer.WriteStartArray();
            foreach (var item in (IEnumerable<T>)value!)
            {
                JsonSerializer.Serialize(writer, item, options);
            }

            writer.WriteEndArray();
        }
    }
}
