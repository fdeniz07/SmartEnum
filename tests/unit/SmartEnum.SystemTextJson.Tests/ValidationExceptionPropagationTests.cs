using System.Text.Json;

namespace SmartEnum.SystemTextJson.Tests;

public sealed class ValidationExceptionPropagationTests
{
    [Fact]
    public void Deserialize_does_not_swallow_SmartEnumValidationException()
    {
        // EmptyStatus has zero instances; first registry access throws SmartEnumValidationException.
        // TryFromName reaches the registry and must not convert that failure into JsonException.
        var options = new JsonSerializerOptions().AddSmartEnumConverter<EmptyStatus, int>();

        Assert.Throws<SmartEnumValidationException>(
            () => JsonSerializer.Deserialize<EmptyStatus>("\"Anything\"", options));
    }
}
