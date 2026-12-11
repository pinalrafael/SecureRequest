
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
    /// The collection must be deterministic and must contain all components
    /// required to reconstruct and authenticate an encrypted message.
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
    ValueTask<byte[]> DecryptAsync(
        IReadOnlyDictionary<string, byte[]> components,
        ReadOnlyMemory<byte> key,
        ReadOnlyMemory<byte> associatedData,
        CancellationToken cancellationToken = default);
}
