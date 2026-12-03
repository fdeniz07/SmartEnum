using System.Text.Json;
using System.Text.Json.Serialization;
using SmartEnum.Internal;

namespace SmartEnum.SystemTextJson;

/// <summary>
/// System.Text.Json converter for SmartEnum domain types.
/// </summary>
/// <typeparam name="TEnum">Concrete SmartEnum domain type.</typeparam>
/// <typeparam name="TValue">Underlying non-nullable value type of the domain.</typeparam>
/// <remarks>
/// <para>
/// Constraints mirror <see cref="SmartEnum{TEnum, TValue}"/> exactly:
/// <c>TEnum : SmartEnum&lt;TEnum, TValue&gt;, ISmartEnumGenerated&lt;TEnum&gt;</c> and
/// <c>TValue : notnull</c>. <see cref="ISmartEnumGenerated{TSelf}"/> is the public generator
/// contract on Core (not an internal-only API).
/// </para>
/// <para>
/// Name mode is supported for any <typeparamref name="TValue"/>.
/// Value mode supports only <see cref="int"/> and <see cref="string"/> <typeparamref name="TValue"/> (ADR-007 / WP4).
/// </para>
/// <para>
/// <c>HandleNull</c> is not overridden; reference-type System.Text.Json defaults apply (ADR-007).
/// </para>
/// </remarks>
public sealed class SmartEnumJsonConverter<TEnum, TValue> : JsonConverter<TEnum>
    where TEnum : SmartEnum<TEnum, TValue>, ISmartEnumGenerated<TEnum>
    where TValue : notnull
{
    /// <summary>
    /// Gets the configured serialization mode.
    /// </summary>
    public SmartEnumJsonConverterMode Mode { get; }

    /// <summary>
    /// Initializes a new converter for <typeparamref name="TEnum"/>.
    /// </summary>
    /// <param name="mode">
    /// Serialization mode. Defaults to <see cref="SmartEnumJsonConverterMode.Name"/>.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="mode"/> is not a defined <see cref="SmartEnumJsonConverterMode"/> value.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// Thrown when <paramref name="mode"/> is <see cref="SmartEnumJsonConverterMode.Value"/> and
    /// <typeparamref name="TValue"/> is not <see cref="int"/> or <see cref="string"/>.
    /// </exception>
    public SmartEnumJsonConverter(SmartEnumJsonConverterMode mode = SmartEnumJsonConverterMode.Name)
    {
        if (mode is not (SmartEnumJsonConverterMode.Name or SmartEnumJsonConverterMode.Value))
        {
            throw new ArgumentOutOfRangeException(
                nameof(mode),
                mode,
                $"Undefined {nameof(SmartEnumJsonConverterMode)} value.");
        }

        if (mode == SmartEnumJsonConverterMode.Value && !IsSupportedValueModeTValue())
        {
            throw new NotSupportedException(
                $"{nameof(SmartEnumJsonConverterMode)}.{nameof(SmartEnumJsonConverterMode.Value)} " +
                $"supports only {typeof(int).FullName} and {typeof(string).FullName} " +
                $"for {nameof(TValue)}; '{typeof(TValue).FullName}' is not supported (ADR-007).");
        }

        Mode = mode;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Name mode accepts only JSON string tokens and resolves via <see cref="SmartEnum{TEnum, TValue}.TryFromName"/>.
    /// Value mode accepts JSON number (<see cref="int"/>) or JSON string (<see cref="string"/>) and resolves via
    /// <see cref="SmartEnum{TEnum, TValue}.TryFromValue"/>.
    /// </remarks>
    /// <exception cref="JsonException">
    /// Thrown for invalid tokens, empty/whitespace string payloads, or unknown names/values.
    /// </exception>
    /// <exception cref="SmartEnumValidationException">
    /// Propagated when Core registry validation fails during lookup (not swallowed).
    /// </exception>
    public override TEnum? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return Mode switch
        {
            SmartEnumJsonConverterMode.Name => ReadName(ref reader),
            SmartEnumJsonConverterMode.Value => ReadValue(ref reader),
            _ => throw new ArgumentOutOfRangeException(
                nameof(Mode),
                Mode,
                $"Undefined {nameof(SmartEnumJsonConverterMode)} value.")
        };
    }

    /// <inheritdoc />
    /// <remarks>
    /// Name mode writes <see cref="SmartEnum{TEnum, TValue}.Name"/> as a JSON string.
    /// Value mode writes <see cref="SmartEnum{TEnum, TValue}.Value"/> as a JSON number or string.
    /// Null tokens for reference types are handled by System.Text.Json when <c>HandleNull</c> is false
    /// and do not reach this method under default converter null handling.
    /// </remarks>
    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        switch (Mode)
        {
            case SmartEnumJsonConverterMode.Name:
                WriteName(writer, value);
                return;
            case SmartEnumJsonConverterMode.Value:
                WriteValue(writer, value);
                return;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(Mode),
                    Mode,
                    $"Undefined {nameof(SmartEnumJsonConverterMode)} value.");
        }
    }

    private static bool IsSupportedValueModeTValue()
        => typeof(TValue) == typeof(int) || typeof(TValue) == typeof(string);

    private static TEnum ReadName(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException(
                $"Cannot convert token type '{reader.TokenType}' to SmartEnum name for domain '{typeof(TEnum).FullName}'. Expected a JSON string.");
        }

        string? name = reader.GetString();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new JsonException(
                $"Cannot convert an empty or whitespace SmartEnum name for domain '{typeof(TEnum).FullName}'.");
        }

        // TryFromName uses StringComparer.Ordinal via the Core registry (ADR-005 / ADR-007).
        // Empty/whitespace already rejected above; unknown names return false without throwing.
        // SmartEnumValidationException from registry initialization is not caught.
        if (!SmartEnum<TEnum, TValue>.TryFromName(name, out TEnum? result))
        {
            throw new JsonException(
                $"SmartEnum name '{name}' was not found in domain '{typeof(TEnum).FullName}'.");
        }

        return result;
    }

    private static void WriteName(Utf8JsonWriter writer, TEnum value)
        => writer.WriteStringValue(value.Name);

    private static TEnum ReadValue(ref Utf8JsonReader reader)
    {
        if (typeof(TValue) == typeof(int))
        {
            return ReadInt32Value(ref reader);
        }

        if (typeof(TValue) == typeof(string))
        {
            return ReadStringValue(ref reader);
        }

        // Constructor rejects unsupported Value-mode TValue; this is a defensive guard only.
        throw new NotSupportedException(
            $"{nameof(SmartEnumJsonConverterMode)}.{nameof(SmartEnumJsonConverterMode.Value)} " +
            $"does not support {nameof(TValue)} '{typeof(TValue).FullName}' (ADR-007).");
    }

    private static TEnum ReadInt32Value(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.Number)
        {
            throw new JsonException(
                $"Cannot convert token type '{reader.TokenType}' to SmartEnum int value for domain '{typeof(TEnum).FullName}'. Expected a JSON number.");
        }

        if (!reader.TryGetInt32(out int number))
        {
            throw new JsonException(
                $"Cannot convert JSON number to Int32 SmartEnum value for domain '{typeof(TEnum).FullName}'.");
        }

        TValue typedValue = (TValue)(object)number;
        if (!SmartEnum<TEnum, TValue>.TryFromValue(typedValue, out TEnum? result))
        {
            throw new JsonException(
                $"SmartEnum value '{number}' was not found in domain '{typeof(TEnum).FullName}'.");
        }

        return result;
    }

    private static TEnum ReadStringValue(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException(
                $"Cannot convert token type '{reader.TokenType}' to SmartEnum string value for domain '{typeof(TEnum).FullName}'. Expected a JSON string.");
        }

        string? text = reader.GetString();
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new JsonException(
                $"Cannot convert an empty or whitespace SmartEnum string value for domain '{typeof(TEnum).FullName}'.");
        }

        TValue typedValue = (TValue)(object)text;
        if (!SmartEnum<TEnum, TValue>.TryFromValue(typedValue, out TEnum? result))
        {
            throw new JsonException(
                $"SmartEnum value '{text}' was not found in domain '{typeof(TEnum).FullName}'.");
        }

        return result;
    }

    private static void WriteValue(Utf8JsonWriter writer, TEnum value)
    {
        TValue underlying = value.Value;

        if (underlying is int number)
        {
            writer.WriteNumberValue(number);
            return;
        }

        if (underlying is string text)
        {
            writer.WriteStringValue(text);
            return;
        }

        // Constructor rejects unsupported Value-mode TValue; this is a defensive guard only.
        throw new NotSupportedException(
            $"{nameof(SmartEnumJsonConverterMode)}.{nameof(SmartEnumJsonConverterMode.Value)} " +
            $"does not support {nameof(TValue)} '{typeof(TValue).FullName}' (ADR-007).");
    }
}
