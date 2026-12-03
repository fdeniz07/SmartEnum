using System.Text.Json;

namespace SmartEnum.SystemTextJson.Tests;

public sealed class NullBehaviorTests
{
    private static readonly JsonSerializerOptions Options =
        new JsonSerializerOptions().AddSmartEnumConverter<OrderStatus, int>();

    [Fact]
    public void Deserialize_json_null_returns_null_for_reference_type()
    {
        // ADR-007: HandleNull is not overridden. STJ returns null before invoking Read.
        OrderStatus? result = JsonSerializer.Deserialize<OrderStatus>("null", Options);

        Assert.Null(result);
    }

    [Fact]
    public void Serialize_null_reference_writes_json_null()
    {
        OrderStatus? value = null;

        string json = JsonSerializer.Serialize(value, Options);

        Assert.Equal("null", json);
    }
}
