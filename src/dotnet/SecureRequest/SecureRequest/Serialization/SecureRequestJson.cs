
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SecureRequest.Serialization;

/// <summary>
/// Provides centralized JSON serialization and deserialization
/// for SecureRequest payloads.
/// </summary>
/// <remarks>
/// Uses UTF-8 JSON with camelCase property naming.
///
/// Property names are case-sensitive to ensure consistent protocol behavior
/// across different programming languages.
///
/// The serializer preserves null properties and does not use custom
/// polymorphic type resolution.
/// </remarks>
public static class SecureRequestJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        WriteIndented = false
    };

    /// <summary>
    /// Serializes an object into a UTF-8 JSON byte array.
    /// </summary>
    /// <typeparam name="T">The object type.</typeparam>
    /// <param name="value">The object to serialize.</param>
    /// <returns>The serialized UTF-8 JSON content.</returns>
    public static byte[] Serialize<T>(T value)
    {
        return JsonSerializer.SerializeToUtf8Bytes(value, Options);
    }

    /// <summary>
    /// Deserializes UTF-8 JSON content into the specified type.
    /// </summary>
    /// <typeparam name="T">The expected object type.</typeparam>
    /// <param name="json">The UTF-8 JSON content.</param>
    /// <returns>The deserialized object, or the default value when JSON is null.</returns>
    public static T? Deserialize<T>(ReadOnlySpan<byte> json)
    {
        return JsonSerializer.Deserialize<T>(json, Options);
    }

    /// <summary>
    /// Deserializes a JSON string into the specified type.
    /// </summary>
    /// <typeparam name="T">The expected object type.</typeparam>
    /// <param name="json">The JSON string.</param>
    /// <returns>The deserialized object, or the default value when JSON is null.</returns>
    public static T? Deserialize<T>(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        return JsonSerializer.Deserialize<T>(json, Options);
    }
}
