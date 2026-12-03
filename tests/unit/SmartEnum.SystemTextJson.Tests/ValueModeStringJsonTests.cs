using System.Text.Json;

namespace SmartEnum.SystemTextJson.Tests;

public sealed class ValueModeStringJsonTests
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
        => new JsonSerializerOptions().AddSmartEnumConverter<Priority, string>(SmartEnumJsonConverterMode.Value);

    [Fact]
    public void Serialize_writes_exact_string_value_not_Name()
    {
        string json = JsonSerializer.Serialize(Priority.High, Options);

        Assert.Equal("\"premium\"", json);
        Assert.DoesNotContain("High", json);
    }

    [Fact]
    public void Deserialize_exact_string_returns_same_instance()
    {
        Priority? result = JsonSerializer.Deserialize<Priority>("\"premium\"", Options);

        Assert.Same(Priority.High, result);
    }

    [Fact]
    public void Deserialize_preserves_case_sensitivity()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Priority>("\"Premium\"", Options));
    }

    [Fact]
    public void Deserialize_unknown_string_throws_JsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Priority>("\"unknown\"", Options));
    }

    [Fact]
    public void Deserialize_empty_string_throws_JsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Priority>("\"\"", Options));
    }

    [Fact]
    public void Deserialize_whitespace_string_throws_JsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Priority>("\"   \"", Options));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("true")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void Deserialize_non_string_token_throws_JsonException(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Priority>(json, Options));
    }
}
