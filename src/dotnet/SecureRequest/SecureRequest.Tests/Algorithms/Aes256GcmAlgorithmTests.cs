
using System.Security.Cryptography;
using SecureRequest.Algorithms;

namespace SecureRequest.Tests.Algorithms;

public sealed class Aes256GcmAlgorithmTests
{
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private static readonly byte[] TestKey =
        Enumerable.Range(0, KeySize)
            .Select(value => (byte)value)
            .ToArray();

    private readonly Aes256GcmAlgorithm _algorithm = new();

    [Fact]
    public async Task EncryptAndDecrypt_WithValidData_ShouldPreservePlaintext()
    {
        var plaintext = "SecureRequest AES-256-GCM test"u8.ToArray();

        var components = await _algorithm.EncryptAsync(
            plaintext,
            TestKey,
            ReadOnlyMemory<byte>.Empty);

        var decrypted = await _algorithm.DecryptAsync(
            components,
            TestKey,
            ReadOnlyMemory<byte>.Empty);

        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public async Task EncryptAsync_ShouldGenerateExpectedComponents()
    {
        var plaintext = "Test payload"u8.ToArray();

        var components = await _algorithm.EncryptAsync(
            plaintext,
            TestKey,
            ReadOnlyMemory<byte>.Empty);

        Assert.Equal(3, components.Count);

        Assert.Contains("ct", components.Keys);
        Assert.Contains("iv", components.Keys);
        Assert.Contains("tag", components.Keys);

        Assert.Equal(plaintext.Length, components["ct"].Length);
        Assert.Equal(NonceSize, components["iv"].Length);
        Assert.Equal(TagSize, components["tag"].Length);
    }

    [Fact]
    public async Task EncryptAsync_ShouldGenerateDifferentNonces()
    {
        var plaintext = "Repeated payload"u8.ToArray();

        var first = await _algorithm.EncryptAsync(
            plaintext,
            TestKey,
            ReadOnlyMemory<byte>.Empty);

        var second = await _algorithm.EncryptAsync(
            plaintext,
            TestKey,
            ReadOnlyMemory<byte>.Empty);

        Assert.False(
            first["iv"].SequenceEqual(second["iv"]));
    }

    [Fact]
    public async Task DecryptAsync_WithModifiedCiphertext_ShouldThrowCryptographicException()
    {
        var components = await CreateEncryptedComponentsAsync();

        components["ct"][0] ^= 0x01;

        await Assert.ThrowsAnyAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task DecryptAsync_WithModifiedTag_ShouldThrowCryptographicException()
    {
        var components = await CreateEncryptedComponentsAsync();

        components["tag"][0] ^= 0x01;

        await Assert.ThrowsAnyAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task DecryptAsync_WithModifiedNonce_ShouldThrowCryptographicException()
    {
        var components = await CreateEncryptedComponentsAsync();

        components["iv"][0] ^= 0x01;

        await Assert.ThrowsAnyAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task DecryptAsync_WithInvalidNonceSize_ShouldThrowCryptographicException()
    {
        var components = await CreateEncryptedComponentsAsync();

        components["iv"] = new byte[NonceSize - 1];

        await Assert.ThrowsAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task DecryptAsync_WithInvalidTagSize_ShouldThrowCryptographicException()
    {
        var components = await CreateEncryptedComponentsAsync();

        components["tag"] = new byte[TagSize - 1];

        await Assert.ThrowsAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task DecryptAsync_WithMissingComponent_ShouldThrowCryptographicException()
    {
        var components = await CreateEncryptedComponentsAsync();

        components.Remove("tag");

        await Assert.ThrowsAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task DecryptAsync_WithUnknownComponent_ShouldThrowCryptographicException()
    {
        var components = await CreateEncryptedComponentsAsync();

        components["unknown"] = [0x01];

        await Assert.ThrowsAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task DecryptAsync_WithInvalidComponentCount_ShouldThrowCryptographicException()
    {
        var components = await CreateEncryptedComponentsAsync();

        components.Remove("tag");
        components["unknown"] = [0x01];

        await Assert.ThrowsAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task EncryptAsync_WithInvalidKeySize_ShouldThrowCryptographicException()
    {
        var invalidKey = new byte[16];

        await Assert.ThrowsAsync<CryptographicException>(
            async () => await _algorithm.EncryptAsync(
                "Test"u8.ToArray(),
                invalidKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task DecryptAsync_WithInvalidKeySize_ShouldThrowCryptographicException()
    {
        var components = await CreateEncryptedComponentsAsync();

        var invalidKey = new byte[16];

        await Assert.ThrowsAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                invalidKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task EncryptAsync_WithCanceledToken_ShouldThrowOperationCanceledException()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await _algorithm.EncryptAsync(
                "Test"u8.ToArray(),
                TestKey,
                ReadOnlyMemory<byte>.Empty,
                cancellationTokenSource.Token));
    }

    [Fact]
    public async Task DecryptAsync_WithCanceledToken_ShouldThrowOperationCanceledException()
    {
        var components = await CreateEncryptedComponentsAsync();

        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty,
                cancellationTokenSource.Token));
    }

    [Fact]
    public async Task EncryptAndDecrypt_WithAssociatedData_ShouldPreservePlaintext()
    {
        var plaintext = "Authenticated payload"u8.ToArray();
        var associatedData = "SecureRequest metadata"u8.ToArray();

        var components = await _algorithm.EncryptAsync(
            plaintext,
            TestKey,
            associatedData);

        var decrypted = await _algorithm.DecryptAsync(
            components,
            TestKey,
            associatedData);

        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public async Task DecryptAsync_WithModifiedAssociatedData_ShouldThrowCryptographicException()
    {
        var plaintext = "Authenticated payload"u8.ToArray();
        var associatedData = "Original metadata"u8.ToArray();

        var components = await _algorithm.EncryptAsync(
            plaintext,
            TestKey,
            associatedData);

        var modifiedAssociatedData = "Modified metadata"u8.ToArray();

        await Assert.ThrowsAnyAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                modifiedAssociatedData));
    }

    private async Task<Dictionary<string, byte[]>> CreateEncryptedComponentsAsync()
    {
        var components = await _algorithm.EncryptAsync(
            "SecureRequest test payload"u8.ToArray(),
            TestKey,
            ReadOnlyMemory<byte>.Empty);

        return components.ToDictionary(
            component => component.Key,
            component => component.Value.ToArray(),
            StringComparer.Ordinal);
    }
}
