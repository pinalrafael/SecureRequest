
namespace SecureRequest.Envelopes;

/// <summary>
/// Represents the external envelope containing an encrypted SecureRequest message.
/// </summary>
/// <remarks>
/// The envelope contains the format identifier, an optional external key identifier
/// and the named binary components produced by the configured cryptographic algorithm.
///
/// Component names identify their respective binary values independently
/// of their position in the serialized representation.
///
/// The envelope does not contain the cryptographic algorithm identifier.
/// Algorithm selection is performed through local application configuration.
/// </remarks>
public sealed class SecureRequestEnvelope
{
    /// <summary>
    /// Gets or initializes the envelope format identifier.
    /// </summary>
    /// <remarks>
    /// The initial protocol format uses the identifier "SR1".
    /// </remarks>
    public string FormatVersion { get; init; } = "SR1";

    /// <summary>
    /// Gets or initializes the optional external cryptographic key identifier.
    /// </summary>
    /// <remarks>
    /// This value is used by the receiver to select a specific key.
    ///
    /// It may be omitted when the receiver has exactly one applicable key.
    /// It must not be treated as proof of authenticity.
    /// </remarks>
    public string? KeyId { get; init; }

    /// <summary>
    /// Gets or initializes the named binary components of the encrypted message.
    /// </summary>
    /// <remarks>
    /// Each dictionary entry represents a component name and its binary value.
    ///
    /// Component names and values are validated by the envelope serializer
    /// and the configured cryptographic algorithm.
    /// </remarks>
    public IReadOnlyDictionary<string, byte[]> Components { get; init; }
        = new Dictionary<string, byte[]>();
}
