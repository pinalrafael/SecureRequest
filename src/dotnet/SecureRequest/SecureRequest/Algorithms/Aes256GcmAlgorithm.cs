
using System.Security.Cryptography;
using SecureRequest.Abstractions;

namespace SecureRequest.Algorithms;

/// <summary>
/// Implements AES-256-GCM authenticated encryption for SecureRequest.
/// </summary>
/// <remarks>
/// This implementation uses a 256-bit key, a 96-bit randomly generated nonce
/// and a 128-bit authentication tag.
///
/// The encrypted message is represented by three named components:
/// <c>ct</c>, <c>iv</c> and <c>tag</c>.
///
/// AES-GCM requires nonce uniqueness for every encryption operation
/// performed with the same key. Applications must implement an appropriate
/// key rotation and usage policy.
///
/// This implementation does not perform automatic algorithm fallback.
/// </remarks>
public sealed class Aes256GcmAlgorithm : ISecureRequestAlgorithm
{
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private static readonly IReadOnlyCollection<string> Names =
        Array.AsReadOnly(["ct", "iv", "tag"]);

    /// <inheritdoc />
    public IReadOnlyCollection<string> ComponentNames => Names;

    /// <inheritdoc />
    public ValueTask<IReadOnlyDictionary<string, byte[]>> EncryptAsync(
        ReadOnlyMemory<byte> plaintext,
        ReadOnlyMemory<byte> key,
        ReadOnlyMemory<byte> associatedData,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ValidateKey(key.Span);

        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];

        var completed = false;

        try
        {
            using (var aes = new AesGcm(key.Span, TagSize))
            {
                aes.Encrypt(
                    nonce,
                    plaintext.Span,
                    ciphertext,
                    tag,
                    associatedData.Span);
            }

            IReadOnlyDictionary<string, byte[]> components =
                new Dictionary<string, byte[]>(StringComparer.Ordinal)
                {
                    ["ct"] = ciphertext,
                    ["iv"] = nonce,
                    ["tag"] = tag
                };

            completed = true;

            return ValueTask.FromResult(components);
        }
        finally
        {
            if (!completed)
            {
                CryptographicOperations.ZeroMemory(nonce);
                CryptographicOperations.ZeroMemory(ciphertext);
                CryptographicOperations.ZeroMemory(tag);
            }
        }
    }

    /// <inheritdoc />
    public ValueTask<byte[]> DecryptAsync(
        IReadOnlyDictionary<string, byte[]> components,
        ReadOnlyMemory<byte> key,
        ReadOnlyMemory<byte> associatedData,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentNullException.ThrowIfNull(components);

        ValidateKey(key.Span);
        ValidateComponents(components);

        var ciphertext = components["ct"];
        var nonce = components["iv"];
        var tag = components["tag"];

        if (nonce.Length != NonceSize)
        {
            throw new CryptographicException(
                "Invalid AES-GCM nonce size.");
        }

        if (tag.Length != TagSize)
        {
            throw new CryptographicException(
                "Invalid AES-GCM tag size.");
        }

        var plaintext = new byte[ciphertext.Length];

        try
        {
            using var aes = new AesGcm(key.Span, TagSize);

            aes.Decrypt(
                nonce,
                ciphertext,
                tag,
                plaintext,
                associatedData.Span);

            return ValueTask.FromResult(plaintext);
        }
        catch
        {
            CryptographicOperations.ZeroMemory(plaintext);
            throw;
        }
    }

    private static void ValidateKey(ReadOnlySpan<byte> key)
    {
        if (key.Length != KeySize)
        {
            throw new CryptographicException(
                "AES-256-GCM requires a 32-byte key.");
        }
    }

    private static void ValidateComponents(
        IReadOnlyDictionary<string, byte[]> components)
    {
        if (components.Count != Names.Count)
        {
            throw new CryptographicException(
                "Invalid AES-GCM component count.");
        }

        foreach (var name in Names)
        {
            if (!components.TryGetValue(name, out var value) || value is null)
            {
                throw new CryptographicException(
                    $"Missing or invalid AES-GCM component: {name}.");
            }
        }

        foreach (var name in components.Keys)
        {
            if (!Names.Contains(name, StringComparer.Ordinal))
            {
                throw new CryptographicException(
                    "Unknown AES-GCM component.");
            }
        }
    }
}
