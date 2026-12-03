using System.Text.Json;

namespace SmartEnum.SystemTextJson.Tests;

public sealed class NameModeJsonTests
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
        => new JsonSerializerOptions().AddSmartEnumConverter<OrderStatus, int>();

    [Fact]
    public void Serialize_writes_exact_Name_string_not_Value()
    {
        string json = JsonSerializer.Serialize(OrderStatus.Pending, Options);

        Assert.Equal("\"Pending\"", json);
        Assert.DoesNotContain("1", json);
    }

    [Fact]
    public void Deserialize_exact_Name_returns_same_instance()
    {
        OrderStatus? result = JsonSerializer.Deserialize<OrderStatus>("\"Pending\"", Options);

        Assert.Same(OrderStatus.Pending, result);
    }

    [Fact]
    public void Deserialize_is_ordinal_case_sensitive()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OrderStatus>("\"pending\"", Options));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OrderStatus>("\"PENDING\"", Options));
    }

    [Fact]
    public void Deserialize_unknown_Name_throws_JsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OrderStatus>("\"Unknown\"", Options));
    }

    [Fact]
    public void Deserialize_empty_Name_throws_JsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OrderStatus>("\"\"", Options));
    }

    [Fact]
    public void Deserialize_whitespace_Name_throws_JsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OrderStatus>("\"   \"", Options));
    }

    [Theory]
    [InlineData("123")]
    [InlineData("true")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void Deserialize_non_string_token_throws_JsonException(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OrderStatus>(json, Options));
    }
}
