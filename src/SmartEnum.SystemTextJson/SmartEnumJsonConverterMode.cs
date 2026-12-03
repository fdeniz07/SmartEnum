namespace SmartEnum.SystemTextJson;

/// <summary>
/// Selects how a SmartEnum instance is represented in JSON.
/// </summary>
public enum SmartEnumJsonConverterMode
{
    /// <summary>
    /// Serialize and deserialize using the SmartEnum <c>Name</c> (JSON string). This is the default.
    /// </summary>
    Name = 0,

    /// <summary>
    /// Serialize and deserialize using the SmartEnum <c>Value</c> (JSON representation of <c>TValue</c>).
    /// </summary>
    Value = 1
}
