using System.Text.Json.Serialization;

namespace SmartEnum.SystemTextJson.Tests;

/// <summary>
/// DTO with an int-backed SmartEnum property for Metadata source-generation tests.
/// </summary>
internal sealed class OrderInfo
{
    public required OrderStatus Status { get; set; }
}

/// <summary>
/// DTO with a string-backed SmartEnum property for Metadata source-generation tests.
/// </summary>
internal sealed class PriorityInfo
{
    public required Priority Level { get; set; }
}

/// <summary>
/// DTO with a collection of int-backed SmartEnum values.
/// </summary>
internal sealed class OrderCollectionInfo
{
    public required List<OrderStatus> Statuses { get; set; }
}

/// <summary>
/// DTO with a collection of string-backed SmartEnum values.
/// </summary>
internal sealed class PriorityCollectionInfo
{
    public required List<Priority> Levels { get; set; }
}

/// <summary>
/// Source-generated context restricted to Metadata mode (WP7).
/// Serialization optimization mode is covered by a separate context (WP8).
/// </summary>
[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(OrderInfo))]
[JsonSerializable(typeof(PriorityInfo))]
[JsonSerializable(typeof(OrderCollectionInfo))]
[JsonSerializable(typeof(PriorityCollectionInfo))]
internal partial class MetadataAppJsonContext : JsonSerializerContext
{
}

/// <summary>
/// WP8 smoke context: Metadata + Serialization generation.
/// Custom converters still rely on the metadata path; Serialization mode alone is not claimed as supported.
/// </summary>
[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata | JsonSourceGenerationMode.Serialization)]
[JsonSerializable(typeof(OrderInfo))]
[JsonSerializable(typeof(PriorityInfo))]
[JsonSerializable(typeof(OrderCollectionInfo))]
[JsonSerializable(typeof(PriorityCollectionInfo))]
internal partial class MetadataAndSerializationAppJsonContext : JsonSerializerContext
{
}
