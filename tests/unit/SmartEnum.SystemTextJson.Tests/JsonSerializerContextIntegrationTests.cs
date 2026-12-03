using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace SmartEnum.SystemTextJson.Tests;

/// <summary>
/// Permanent integration coverage for Metadata <see cref="System.Text.Json.Serialization.JsonSerializerContext"/>.
/// Converters are registered on a mutable options instance before context construction (ADR-007 / WP7).
/// </summary>
public sealed class JsonSerializerContextIntegrationTests
{
    [Fact]
    public void Metadata_context_round_trips_int_backed_SmartEnum_in_Name_mode()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<OrderStatus, int>();
        var context = new MetadataAppJsonContext(options);

        var dto = new OrderInfo { Status = OrderStatus.Pending };

        string json = JsonSerializer.Serialize(dto, context.OrderInfo);
        OrderInfo? result = JsonSerializer.Deserialize(json, context.OrderInfo);

        Assert.Equal("""{"Status":"Pending"}""", json);
        Assert.NotNull(result);
        Assert.Same(OrderStatus.Pending, result.Status);
    }

    [Fact]
    public void Metadata_context_round_trips_string_backed_SmartEnum_in_Name_mode()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<Priority, string>();
        var context = new MetadataAppJsonContext(options);

        var dto = new PriorityInfo { Level = Priority.High };

        string json = JsonSerializer.Serialize(dto, context.PriorityInfo);
        PriorityInfo? result = JsonSerializer.Deserialize(json, context.PriorityInfo);

        Assert.Equal("""{"Level":"High"}""", json);
        Assert.NotNull(result);
        Assert.Same(Priority.High, result.Level);
    }

    [Fact]
    public void Metadata_context_round_trips_int_backed_collection_in_Name_mode()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<OrderStatus, int>();
        var context = new MetadataAppJsonContext(options);

        var dto = new OrderCollectionInfo
        {
            Statuses = [OrderStatus.Pending, OrderStatus.Processing]
        };

        string json = JsonSerializer.Serialize(dto, context.OrderCollectionInfo);
        OrderCollectionInfo? result = JsonSerializer.Deserialize(json, context.OrderCollectionInfo);

        Assert.Equal("""{"Statuses":["Pending","Processing"]}""", json);
        Assert.NotNull(result);
        Assert.Equal(2, result.Statuses.Count);
        Assert.Same(OrderStatus.Pending, result.Statuses[0]);
        Assert.Same(OrderStatus.Processing, result.Statuses[1]);
    }

    [Fact]
    public void Metadata_context_round_trips_string_backed_collection_in_Name_mode()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<Priority, string>();
        var context = new MetadataAppJsonContext(options);

        var dto = new PriorityCollectionInfo
        {
            Levels = [Priority.High, Priority.Low]
        };

        string json = JsonSerializer.Serialize(dto, context.PriorityCollectionInfo);
        PriorityCollectionInfo? result = JsonSerializer.Deserialize(json, context.PriorityCollectionInfo);

        Assert.Equal("""{"Levels":["High","Low"]}""", json);
        Assert.NotNull(result);
        Assert.Equal(2, result.Levels.Count);
        Assert.Same(Priority.High, result.Levels[0]);
        Assert.Same(Priority.Low, result.Levels[1]);
    }

    [Fact]
    public void Metadata_context_uses_Value_mode_for_int_backed_SmartEnum()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<OrderStatus, int>(SmartEnumJsonConverterMode.Value);
        var context = new MetadataAppJsonContext(options);

        var dto = new OrderInfo { Status = OrderStatus.Processing };

        string json = JsonSerializer.Serialize(dto, context.OrderInfo);
        OrderInfo? result = JsonSerializer.Deserialize(json, context.OrderInfo);

        Assert.Equal("""{"Status":2}""", json);
        Assert.DoesNotContain("Processing", json);
        Assert.NotNull(result);
        Assert.Same(OrderStatus.Processing, result.Status);
    }

    [Fact]
    public void Metadata_context_uses_Value_mode_for_string_backed_SmartEnum()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<Priority, string>(SmartEnumJsonConverterMode.Value);
        var context = new MetadataAppJsonContext(options);

        var dto = new PriorityInfo { Level = Priority.High };

        string json = JsonSerializer.Serialize(dto, context.PriorityInfo);
        PriorityInfo? result = JsonSerializer.Deserialize(json, context.PriorityInfo);

        Assert.Equal("""{"Level":"premium"}""", json);
        Assert.DoesNotContain("High", json);
        Assert.NotNull(result);
        Assert.Same(Priority.High, result.Level);
    }

    [Fact]
    public void Metadata_context_uses_Value_mode_for_int_backed_collection()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<OrderStatus, int>(SmartEnumJsonConverterMode.Value);
        var context = new MetadataAppJsonContext(options);

        var dto = new OrderCollectionInfo
        {
            Statuses = [OrderStatus.Pending, OrderStatus.Processing]
        };

        string json = JsonSerializer.Serialize(dto, context.OrderCollectionInfo);
        OrderCollectionInfo? result = JsonSerializer.Deserialize(json, context.OrderCollectionInfo);

        Assert.Equal("""{"Statuses":[1,2]}""", json);
        Assert.DoesNotContain("Pending", json);
        Assert.NotNull(result);
        Assert.Same(OrderStatus.Pending, result.Statuses[0]);
        Assert.Same(OrderStatus.Processing, result.Statuses[1]);
    }

    [Fact]
    public void Metadata_context_uses_Value_mode_for_string_backed_collection()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<Priority, string>(SmartEnumJsonConverterMode.Value);
        var context = new MetadataAppJsonContext(options);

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
    public void Context_receives_same_options_instance_with_registered_converters()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<OrderStatus, int>();
        options.AddSmartEnumConverter<Priority, string>();

        var context = new MetadataAppJsonContext(options);

        Assert.Same(options, context.Options);
        Assert.True(options.IsReadOnly);
        Assert.Equal(2, options.Converters.Count);
        Assert.Contains(options.Converters, static c => c is SmartEnumJsonConverter<OrderStatus, int>);
        Assert.Contains(options.Converters, static c => c is SmartEnumJsonConverter<Priority, string>);
    }

    [Fact]
    public void Generated_JsonTypeInfo_is_source_generated_not_reflection()
    {
        var options = new JsonSerializerOptions();
        options.AddSmartEnumConverter<OrderStatus, int>();
        var context = new MetadataAppJsonContext(options);

        JsonTypeInfo<OrderInfo> typeInfo = context.OrderInfo;

        Assert.NotEqual(JsonTypeInfoKind.None, typeInfo.Kind);
        // Reflection resolver would use DefaultJsonTypeInfoResolver; context-bound type info is source-generated.
        Assert.Same(context.Options, typeInfo.Options);
        Assert.Equal(typeof(OrderInfo), typeInfo.Type);
    }
}
