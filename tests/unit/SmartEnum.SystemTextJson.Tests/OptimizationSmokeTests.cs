using System.Text.Json;

namespace SmartEnum.SystemTextJson.Tests;

/// <summary>
/// WP8 smoke coverage for Metadata | Serialization source generation with custom SmartEnum converters.
/// These tests prove converter-correct JSON via generated JsonTypeInfo and Metadata fallback availability.
/// They do <strong>not</strong> prove that the generated Serialization fast path executed.
/// </summary>
public sealed class OptimizationSmokeTests
{
    [Fact]
    public void Options_identity_is_preserved_on_Metadata_and_Serialization_context()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<OrderStatus, int>();
        options.AddSmartEnumConverter<Priority, string>();

        var context = new MetadataAndSerializationAppJsonContext(options);

        Assert.Same(options, context.Options);
        Assert.True(options.IsReadOnly);
        Assert.Equal(2, options.Converters.Count);
    }

    [Fact]
    public void Int_backed_Name_mode_round_trips_with_exact_json()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<OrderStatus, int>();
        var context = new MetadataAndSerializationAppJsonContext(options);

        var dto = new OrderInfo { Status = OrderStatus.Pending };

        string json = JsonSerializer.Serialize(dto, context.OrderInfo);
        OrderInfo? result = JsonSerializer.Deserialize(json, context.OrderInfo);

        // Exact Name string — proves custom converter was used (object shape would emit Name+Value).
        Assert.Equal("""{"Status":"Pending"}""", json);
        Assert.NotNull(result);
        Assert.Same(OrderStatus.Pending, result.Status);
    }

    [Fact]
    public void Int_backed_Value_mode_round_trips_with_exact_json()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<OrderStatus, int>(SmartEnumJsonConverterMode.Value);
        var context = new MetadataAndSerializationAppJsonContext(options);

        var dto = new OrderInfo { Status = OrderStatus.Processing };

        string json = JsonSerializer.Serialize(dto, context.OrderInfo);
        OrderInfo? result = JsonSerializer.Deserialize(json, context.OrderInfo);

        Assert.Equal("""{"Status":2}""", json);
        Assert.DoesNotContain("Processing", json);
        Assert.NotNull(result);
        Assert.Same(OrderStatus.Processing, result.Status);
    }

    [Fact]
    public void String_backed_Name_mode_round_trips_with_exact_json()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<Priority, string>();
        var context = new MetadataAndSerializationAppJsonContext(options);

        var dto = new PriorityInfo { Level = Priority.High };

        string json = JsonSerializer.Serialize(dto, context.PriorityInfo);
        PriorityInfo? result = JsonSerializer.Deserialize(json, context.PriorityInfo);

        Assert.Equal("""{"Level":"High"}""", json);
        Assert.NotNull(result);
        Assert.Same(Priority.High, result.Level);
    }

    [Fact]
    public void String_backed_Value_mode_round_trips_with_exact_json()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<Priority, string>(SmartEnumJsonConverterMode.Value);
        var context = new MetadataAndSerializationAppJsonContext(options);

        var dto = new PriorityInfo { Level = Priority.Low };

        string json = JsonSerializer.Serialize(dto, context.PriorityInfo);
        PriorityInfo? result = JsonSerializer.Deserialize(json, context.PriorityInfo);

        Assert.Equal("""{"Level":"basic"}""", json);
        Assert.DoesNotContain("Low", json);
        Assert.NotNull(result);
        Assert.Same(Priority.Low, result.Level);
    }

    [Fact]
    public void Int_backed_collection_Name_mode_round_trips_with_exact_json()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<OrderStatus, int>();
        var context = new MetadataAndSerializationAppJsonContext(options);

        var dto = new OrderCollectionInfo
        {
            Statuses = [OrderStatus.Pending, OrderStatus.Processing]
        };

        string json = JsonSerializer.Serialize(dto, context.OrderCollectionInfo);
        OrderCollectionInfo? result = JsonSerializer.Deserialize(json, context.OrderCollectionInfo);

        Assert.Equal("""{"Statuses":["Pending","Processing"]}""", json);
        Assert.NotNull(result);
        Assert.Same(OrderStatus.Pending, result.Statuses[0]);
        Assert.Same(OrderStatus.Processing, result.Statuses[1]);
    }

    [Fact]
    public void String_backed_collection_Value_mode_round_trips_with_exact_json()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<Priority, string>(SmartEnumJsonConverterMode.Value);
        var context = new MetadataAndSerializationAppJsonContext(options);

        var dto = new PriorityCollectionInfo
        {
            Levels = [Priority.High, Priority.Low]
        };

        string json = JsonSerializer.Serialize(dto, context.PriorityCollectionInfo);
        PriorityCollectionInfo? result = JsonSerializer.Deserialize(json, context.PriorityCollectionInfo);

        Assert.Equal("""{"Levels":["premium","basic"]}""", json);
        Assert.DoesNotContain("High", json);
        Assert.DoesNotContain("Low", json);
        Assert.NotNull(result);
        Assert.Same(Priority.High, result.Levels[0]);
        Assert.Same(Priority.Low, result.Levels[1]);
    }

    [Fact]
    public void Custom_converter_metadata_path_emits_converter_shape_not_object_shape()
    {
        // Without the SmartEnum converter, Metadata would serialize public Name/Value properties
        // as a JSON object. Exact scalar/string output demonstrates the registered converter
        // was applied through the available metadata path (fast-path usage is not asserted).
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<OrderStatus, int>();
        var context = new MetadataAndSerializationAppJsonContext(options);

        string json = JsonSerializer.Serialize(
            new OrderInfo { Status = OrderStatus.Pending },
            context.OrderInfo);

        Assert.Equal("""{"Status":"Pending"}""", json);
        Assert.DoesNotContain("\"Name\"", json);
        Assert.DoesNotContain("\"Value\"", json);
    }
}
