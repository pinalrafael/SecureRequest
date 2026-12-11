
namespace SecureRequest.Abstractions;

/// <summary>
/// Defines the contract for cryptographic algorithms supported by SecureRequest.
/// </summary>
/// <remarks>
/// Implementations are responsible for encrypting and decrypting payloads
/// using the configured cryptographic key and authenticated additional data.
///
/// Each algorithm defines its own cryptographic requirements, including
/// key size, nonce, initialization vector, authentication tag and components.
///
/// Algorithm identification is handled by local application configuration
/// and is never automatically transmitted in the request envelope.
///
/// Implementations must follow these requirements:
///
/// - ComponentNames must remain stable throughout the lifetime of the instance.
/// - Input buffers must not be modified.
/// - Input buffers must not be retained after the operation completes.
/// - Returned component collections and their byte arrays must not be modified
///   after being returned.
/// - Implementations must support concurrent operations when used by a
///   shared SecureRequestProcessor instance.
///
/// SecureRequestProcessor supplies isolated input buffers and copies
/// returned data to protect its internal state. These protections do not
/// replace the implementation's own cryptographic and concurrency guarantees.
/// </remarks>
public interface ISecureRequestAlgorithm
{
    /// <summary>
    /// Gets the names of the components produced and required by this algorithm.
    /// </summary>
    /// <remarks>
    /// Component names are used by the envelope serializer to identify
    /// cryptographic data independently of its position.
    ///
    /// The collection must be deterministic, unique and stable throughout
    /// the lifetime of the algorithm instance.
    ///
    /// The collection must contain all components required to reconstruct
    /// and authenticate an encrypted message.
    /// </remarks>
    IReadOnlyCollection<string> ComponentNames { get; }

    /// <summary>
    /// Encrypts the specified plaintext using the provided key and associated data.
    /// </summary>
    /// <param name="plaintext">The binary content to encrypt.</param>
    /// <param name="key">The cryptographic key.</param>
    /// <param name="associatedData">
    /// Additional authenticated data associated with the encrypted content.
    /// </param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>
    /// A dictionary containing the named binary components required
    /// to represent the encrypted content.
    /// </returns>
    /// <remarks>
    /// Input buffers must be treated as read-only and must not be retained
    /// after the operation completes.
    ///
    /// The returned dictionary and its byte arrays must remain unchanged
    /// after the operation completes.
    /// </remarks>
    ValueTask<IReadOnlyDictionary<string, byte[]>> EncryptAsync(
        ReadOnlyMemory<byte> plaintext,
        ReadOnlyMemory<byte> key,
        ReadOnlyMemory<byte> associatedData,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Decrypts the specified encrypted components using the provided key
    /// and associated data.
    /// </summary>
    /// <param name="components">
    /// The named binary components extracted from the envelope.
    /// </param>
    /// <param name="key">The cryptographic key.</param>
    /// <param name="associatedData">
    /// Additional authenticated data associated with the encrypted content.
    /// </param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The original decrypted binary content.</returns>
    /// <remarks>
    /// Input buffers must not be modified or retained after the operation
    /// completes.
    ///
    /// The returned plaintext array must not be modified after being returned.
    /// </remarks>
    ValueTask<byte[]> DecryptAsync(
        IReadOnlyDictionary<string, byte[]> components,
        ReadOnlyMemory<byte> key,
        ReadOnlyMemory<byte> associatedData,
        CancellationToken cancellationToken = default);
}
