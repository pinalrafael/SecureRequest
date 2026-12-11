
using System.Text.Json;

namespace SecureRequest.Models;

/// <summary>
/// Represents the internal payload of a SecureRequest message.
/// </summary>
/// <typeparam name="TData">
/// The application-specific data type contained in the request.
/// </typeparam>
/// <remarks>
/// This payload is serialized to JSON before encryption.
///
/// The key identifier inside the payload is validated against the
/// externally selected key after successful decryption.
///
/// Metadata is optional and must not be treated as proof of client identity.
/// </remarks>
public sealed class SecureRequestPayload<TData>
{
    /// <summary>
    /// Gets or initializes the protocol payload version.
    /// </summary>
    /// <remarks>
    /// This version identifies the internal payload structure.
    /// It is independent of the external envelope format version.
    /// </remarks>
    public int Version { get; init; } = 1;

    /// <summary>
    /// Gets or initializes the unique identifier of the request.
    /// </summary>
    /// <remarks>
    /// This identifier is used by the replay protection mechanism
    /// to prevent the same request from being processed more than once.
    /// </remarks>
    public Guid RequestId { get; init; }

    /// <summary>
    /// Gets or initializes the identifier of the cryptographic key
    /// used to encrypt the request.
    /// </summary>
    /// <remarks>
    /// This value is included inside the encrypted payload and must match
    /// the key selected by the server using the external envelope identifier.
    /// </remarks>
    public required string KeyId { get; init; }

    /// <summary>
    /// Gets or initializes the request creation timestamp in Unix seconds.
    /// </summary>
    /// <remarks>
    /// The server uses this timestamp to validate the request lifetime
    /// and allowed clock skew.
    ///
    /// The client cannot independently determine the server's expiration policy.
    /// </remarks>
    public long CreatedAt { get; init; }

    /// <summary>
    /// Gets or initializes the application-specific request data.
    /// </summary>
    public required TData Data { get; init; }

    /// <summary>
    /// Gets or initializes optional client-supplied metadata.
    /// </summary>
    /// <remarks>
    /// Metadata may contain information such as platform, device model
    /// or application version.
    ///
    /// This information is provided by the client and must be considered
    /// untrusted unless independently verified.
    /// </remarks>
    public JsonElement? Meta { get; init; }
}
