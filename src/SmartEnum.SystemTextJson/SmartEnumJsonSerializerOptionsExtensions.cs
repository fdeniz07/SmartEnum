using System.Text.Json;
using System.Text.Json.Serialization;
using SmartEnum.Internal;

namespace SmartEnum.SystemTextJson;

/// <summary>
/// Registration helpers for SmartEnum System.Text.Json converters.
/// </summary>
public static class SmartEnumJsonSerializerOptionsExtensions
{
    private static readonly Type SmartEnumJsonConverterOpenType = typeof(SmartEnumJsonConverter<,>);

    /// <summary>
    /// Registers a <see cref="SmartEnumJsonConverter{TEnum, TValue}"/> on <paramref name="options"/>.
    /// </summary>
    /// <typeparam name="TEnum">Concrete SmartEnum domain type.</typeparam>
    /// <typeparam name="TValue">Underlying non-nullable value type of the domain.</typeparam>
    /// <param name="options">Mutable serializer options to update.</param>
    /// <param name="mode">
    /// Serialization mode. Defaults to <see cref="SmartEnumJsonConverterMode.Name"/>.
    /// </param>
    /// <returns>The same <paramref name="options"/> instance for fluent configuration.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <paramref name="options"/> is read-only, or when a converter for <typeparamref name="TEnum"/>
    /// is already registered (another <see cref="SmartEnumJsonConverter{TEnum, TValue}"/> for the same domain,
    /// or any converter whose <see cref="JsonConverter.CanConvert"/> returns <see langword="true"/> for
    /// <typeparamref name="TEnum"/>).
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Propagated from <see cref="SmartEnumJsonConverter{TEnum, TValue}"/> when <paramref name="mode"/> is undefined.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// Propagated from <see cref="SmartEnumJsonConverter{TEnum, TValue}"/> when Value mode is requested for an
    /// unsupported <typeparamref name="TValue"/>.
    /// </exception>
    /// <remarks>
    /// Duplicate detection (ADR-007 / WP5):
    /// <list type="number">
    /// <item>
    /// Existing <c>SmartEnumJsonConverter&lt;,&gt;</c> instances are matched by open generic type and the first
    /// type argument (<typeparamref name="TEnum"/>), so same-domain registrations with a different
    /// <typeparamref name="TValue"/> or mode still conflict.
    /// </item>
    /// <item>
    /// All other converters are checked with <c>CanConvert(typeof(TEnum))</c>. A broad converter that returns
    /// <see langword="true"/> for the domain type is treated as a conflict (possible false positive by design).
    /// </item>
    /// </list>
    /// Inspection is limited to <see cref="JsonSerializerOptions.Converters"/>; assemblies are not scanned.
    /// </remarks>
    public static JsonSerializerOptions AddSmartEnumConverter<TEnum, TValue>(
        this JsonSerializerOptions options,
        SmartEnumJsonConverterMode mode = SmartEnumJsonConverterMode.Name)
        where TEnum : SmartEnum<TEnum, TValue>, ISmartEnumGenerated<TEnum>
        where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.IsReadOnly)
        {
            throw new InvalidOperationException(
                $"{nameof(JsonSerializerOptions)} is read-only and cannot register " +
                $"{nameof(SmartEnumJsonConverter<TEnum, TValue>)} for domain '{typeof(TEnum).FullName}'.");
        }

        ThrowIfConverterAlreadyRegisteredForDomain<TEnum>(options);

        // Constructor validates mode and Value-mode TValue support; do not catch/replace those exceptions.
        options.Converters.Add(new SmartEnumJsonConverter<TEnum, TValue>(mode));
        return options;
    }

    private static void ThrowIfConverterAlreadyRegisteredForDomain<TEnum>(JsonSerializerOptions options)
    {
        Type domainType = typeof(TEnum);

        foreach (JsonConverter converter in options.Converters)
        {
            if (IsSmartEnumJsonConverterForDomain(converter, domainType))
            {
                throw new InvalidOperationException(
                    $"A {nameof(SmartEnumJsonConverter<,>)} is already registered for SmartEnum domain '{domainType.FullName}'.");
            }

            // ADR-007: non-SmartEnum converters that claim the domain via CanConvert also conflict.
            // Broad converters may produce false positives; that is intentional policy, not assembly scanning.
            if (converter.CanConvert(domainType))
            {
                throw new InvalidOperationException(
                    $"A converter that handles SmartEnum domain '{domainType.FullName}' is already registered " +
                    $"({converter.GetType().FullName}).");
            }
        }
    }

    private static bool IsSmartEnumJsonConverterForDomain(JsonConverter converter, Type domainType)
    {
        Type converterType = converter.GetType();
        if (!converterType.IsGenericType)
        {
            return false;
        }

        if (converterType.GetGenericTypeDefinition() != SmartEnumJsonConverterOpenType)
        {
            return false;
        }

        // First generic argument is TEnum — detects same domain with different TValue/mode.
        return converterType.GetGenericArguments()[0] == domainType;
    }
}
