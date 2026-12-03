using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace SmartEnum.SystemTextJson.Tests;

public sealed class RegistrationExtensionTests
{
    [Fact]
    public void AddSmartEnumConverter_registers_and_returns_same_instance()
    {
        var options = new JsonSerializerOptions();

        JsonSerializerOptions returned = options.AddSmartEnumConverter<OrderStatus, int>();

        Assert.Same(options, returned);
        Assert.Single(options.Converters);
        Assert.IsType<SmartEnumJsonConverter<OrderStatus, int>>(options.Converters[0]);
        Assert.Equal(SmartEnumJsonConverterMode.Name, ((SmartEnumJsonConverter<OrderStatus, int>)options.Converters[0]).Mode);
    }

    [Fact]
    public void AddSmartEnumConverter_can_register_explicit_Value_mode()
    {
        var options = new JsonSerializerOptions()
            .AddSmartEnumConverter<OrderStatus, int>(SmartEnumJsonConverterMode.Value);

        var converter = Assert.IsType<SmartEnumJsonConverter<OrderStatus, int>>(Assert.Single(options.Converters));
        Assert.Equal(SmartEnumJsonConverterMode.Value, converter.Mode);
    }

    [Fact]
    public void Same_TEnum_registered_twice_throws_InvalidOperationException()
    {
        var options = new JsonSerializerOptions().AddSmartEnumConverter<OrderStatus, int>();

        Assert.Throws<InvalidOperationException>(() => options.AddSmartEnumConverter<OrderStatus, int>());
    }

    [Fact]
    public void Same_TEnum_different_mode_throws_InvalidOperationException()
    {
        var options = new JsonSerializerOptions().AddSmartEnumConverter<OrderStatus, int>();

        Assert.Throws<InvalidOperationException>(
            () => options.AddSmartEnumConverter<OrderStatus, int>(SmartEnumJsonConverterMode.Value));
    }

    [Fact]
    public void Directly_registered_SmartEnum_converter_is_detected()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new SmartEnumJsonConverter<OrderStatus, int>());

        Assert.Throws<InvalidOperationException>(() => options.AddSmartEnumConverter<OrderStatus, int>());
    }

    [Fact]
    public void Different_TEnum_types_register_independently()
    {
        var options = new JsonSerializerOptions()
            .AddSmartEnumConverter<OrderStatus, int>()
            .AddSmartEnumConverter<Priority, string>();

        Assert.Equal(2, options.Converters.Count);
    }

    [Fact]
    public void Null_options_throw_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => SmartEnumJsonSerializerOptionsExtensions.AddSmartEnumConverter<OrderStatus, int>(null!));
    }

    [Fact]
    public void Read_only_options_throw_InvalidOperationException()
    {
        // net10 MakeReadOnly requires a TypeInfoResolver before the options can be sealed.
        var options = new JsonSerializerOptions
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver()
        };
        options.MakeReadOnly();

        Assert.Throws<InvalidOperationException>(() => options.AddSmartEnumConverter<OrderStatus, int>());
    }

    [Fact]
    public void Invalid_mode_exception_is_preserved()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new JsonSerializerOptions().AddSmartEnumConverter<OrderStatus, int>((SmartEnumJsonConverterMode)42));
    }

    [Fact]
    public void Unsupported_Value_TValue_exception_is_preserved()
    {
        Assert.Throws<NotSupportedException>(
            () => new JsonSerializerOptions().AddSmartEnumConverter<TicketId, Guid>(SmartEnumJsonConverterMode.Value));
    }

    [Fact]
    public void Broad_CanConvert_converter_causes_InvalidOperationException()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new BroadCanConvertFactory());

        Assert.Throws<InvalidOperationException>(() => options.AddSmartEnumConverter<OrderStatus, int>());
    }

    private sealed class BroadCanConvertFactory : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) => true;

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
            => throw new NotSupportedException("Factory is only used for CanConvert conflict tests.");
    }
}
