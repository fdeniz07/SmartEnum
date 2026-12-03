using System.Text.Json;

namespace SmartEnum.SystemTextJson.Tests;

public sealed class ValueModeIntJsonTests
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
        => new JsonSerializerOptions().AddSmartEnumConverter<OrderStatus, int>(SmartEnumJsonConverterMode.Value);

    [Fact]
    public void Serialize_writes_json_number_not_Name()
    {
        string json = JsonSerializer.Serialize(OrderStatus.Processing, Options);

        Assert.Equal("2", json);
        Assert.DoesNotContain("Processing", json);
    }

    [Fact]
    public void Deserialize_integer_returns_same_instance()
    {
        OrderStatus? result = JsonSerializer.Deserialize<OrderStatus>("2", Options);

        Assert.Same(OrderStatus.Processing, result);
    }

    [Fact]
    public void Deserialize_unknown_integer_throws_JsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OrderStatus>("99", Options));
    }

    [Fact]
    public void Deserialize_decimal_number_throws_JsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OrderStatus>("1.5", Options));
    }

    [Fact]
    public void Deserialize_integer_overflow_throws_JsonException()
    {
        Assert.Throws<JsonException>(
            () => JsonSerializer.Deserialize<OrderStatus>("2147483648", Options));
    }

    [Fact]
    public void Deserialize_numeric_string_token_throws_JsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OrderStatus>("\"2\"", Options));
    }

    [Theory]
    [InlineData("true")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void Deserialize_invalid_token_throws_JsonException(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OrderStatus>(json, Options));
    }

    [Fact]
    public void Deserialize_json_null_returns_null_without_converter_rejection()
    {
        // HandleNull is not overridden; STJ reference-type default returns null before Read.
        OrderStatus? result = JsonSerializer.Deserialize<OrderStatus>("null", Options);

        Assert.Null(result);
    }
}
