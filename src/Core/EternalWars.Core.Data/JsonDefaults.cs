using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace EternalWars.Core.Data;

/// <summary>Shared JSON settings for every file format: camelCase, indented, enums as strings.</summary>
internal static class JsonDefaults
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,

        // Optional data (roads, mine owners, gate links, teams) is simply absent when unset.
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,

        // Hand-edited files need not put the "kind" discriminator first.
        AllowOutOfOrderMetadataProperties = true,
        Converters = { new JsonStringEnumConverter(), new ContentIdJsonConverterFactory() },

        // The map objects' kinds (ADR-166) and the map events' node hierarchies (v31, ADR-115).
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { Maps.MapConverter.AddObjectTypes, Maps.MapEventJson.AddTypes } },
    };

    /// <summary>
    /// <see cref="Options"/> for reading a file a player may not have written (ADR-526): what the model says may not be null may not be null in
    /// the file either, nor left out when it has no default, so a hostile or damaged file is refused as the reader reads it instead of failing
    /// later in the game.
    /// </summary>
    public static JsonSerializerOptions ReadOptions { get; } = Strict(Options);

    /// <summary>
    /// <paramref name="options"/> holding a file to its model's nullable annotations (ADR-526), as the host holds a client's messages: a null where
    /// none may be is refused, and so is a field left out that has no default and may not be null (a field that may be null may be left out:
    /// a null is written as no field).
    /// </summary>
    public static JsonSerializerOptions Strict(JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new(options)
        {
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true,
            TypeInfoResolver = (options.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver()).WithAddedModifier(OptionalWhenNullable),
            Converters = { new NoNullElements() },
        };
    }

    private static void OptionalWhenNullable(JsonTypeInfo info)
    {
        foreach (var property in info.Properties)
        {
            if (property.IsRequired && property.IsSetNullable)
            {
                property.IsRequired = false;
            }
        }
    }
}
