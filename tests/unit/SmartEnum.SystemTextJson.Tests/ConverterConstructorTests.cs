namespace SmartEnum.SystemTextJson.Tests;

public sealed class ConverterConstructorTests
{
    [Fact]
    public void Default_mode_is_Name()
    {
        var converter = new SmartEnumJsonConverter<OrderStatus, int>();

        Assert.Equal(SmartEnumJsonConverterMode.Name, converter.Mode);
    }

    [Fact]
    public void Explicit_Name_mode_is_accepted()
    {
        var converter = new SmartEnumJsonConverter<OrderStatus, int>(SmartEnumJsonConverterMode.Name);

        Assert.Equal(SmartEnumJsonConverterMode.Name, converter.Mode);
    }

    [Fact]
    public void Explicit_Value_mode_is_accepted_for_int()
    {
        var converter = new SmartEnumJsonConverter<OrderStatus, int>(SmartEnumJsonConverterMode.Value);

        Assert.Equal(SmartEnumJsonConverterMode.Value, converter.Mode);
    }

    [Fact]
    public void Explicit_Value_mode_is_accepted_for_string()
    {
        var converter = new SmartEnumJsonConverter<Priority, string>(SmartEnumJsonConverterMode.Value);

        Assert.Equal(SmartEnumJsonConverterMode.Value, converter.Mode);
    }

    [Fact]
    public void Undefined_mode_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SmartEnumJsonConverter<OrderStatus, int>((SmartEnumJsonConverterMode)42));
    }

    [Fact]
    public void Unsupported_TValue_in_Value_mode_throws_NotSupportedException()
    {
        Assert.Throws<NotSupportedException>(
            () => new SmartEnumJsonConverter<TicketId, Guid>(SmartEnumJsonConverterMode.Value));
    }

    [Fact]
    public void Unsupported_TValue_still_allows_Name_mode_construction()
    {
        var converter = new SmartEnumJsonConverter<TicketId, Guid>(SmartEnumJsonConverterMode.Name);

        Assert.Equal(SmartEnumJsonConverterMode.Name, converter.Mode);
    }
}
