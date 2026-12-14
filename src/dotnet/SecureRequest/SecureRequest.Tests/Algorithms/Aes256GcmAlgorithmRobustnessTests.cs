
using System.Security.Cryptography;
using SecureRequest.Algorithms;

namespace SecureRequest.Tests.Algorithms;

public sealed class Aes256GcmAlgorithmRobustnessTests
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
    public async Task DecryptAsync_WithNullComponents_ShouldThrowArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            async () => await _algorithm.DecryptAsync(
                null!,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Theory]
    [InlineData("ct")]
    [InlineData("iv")]
    [InlineData("tag")]
    public async Task DecryptAsync_WithNullComponentValue_ShouldThrowCryptographicException(
        string componentName)
    {
        var components = await CreateEncryptedComponentsAsync();

        components[componentName] = null!;

        await Assert.ThrowsAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public async Task EncryptAndDecrypt_WithEmptyPlaintext_ShouldPreserveEmptyPayload()
    {
        var plaintext = Array.Empty<byte>();

        var components = await _algorithm.EncryptAsync(
            plaintext,
            TestKey,
            ReadOnlyMemory<byte>.Empty);

        var decrypted = await _algorithm.DecryptAsync(
            components,
            TestKey,
            ReadOnlyMemory<byte>.Empty);

        Assert.Empty(decrypted);
        Assert.Empty(components["ct"]);
        Assert.Equal(NonceSize, components["iv"].Length);
        Assert.Equal(TagSize, components["tag"].Length);
    }

    [Fact]
    public async Task EncryptAndDecrypt_WithBinaryPayload_ShouldPreserveAllBytes()
    {
        var plaintext = Enumerable.Range(0, 256)
            .Select(value => (byte)value)
            .ToArray();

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
    public async Task EncryptAndDecrypt_WithLargePayload_ShouldPreservePlaintext()
    {
        var plaintext = RandomNumberGenerator.GetBytes(1024 * 1024);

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

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(13)]
    public async Task DecryptAsync_WithInvalidNonceLength_ShouldThrowCryptographicException(
        int nonceLength)
    {
        var components = await CreateEncryptedComponentsAsync();

        components["iv"] = new byte[nonceLength];

        await Assert.ThrowsAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    [InlineData(17)]
    public async Task DecryptAsync_WithInvalidTagLength_ShouldThrowCryptographicException(
        int tagLength)
    {
        var components = await CreateEncryptedComponentsAsync();

        components["tag"] = new byte[tagLength];

        await Assert.ThrowsAsync<CryptographicException>(
            async () => await _algorithm.DecryptAsync(
                components,
                TestKey,
                ReadOnlyMemory<byte>.Empty));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    [InlineData(33)]
    public async Task EncryptAsync_WithInvalidKeyLength_ShouldThrowCryptographicException(
        int keyLength)
    {
        var invalidKey = new byte[keyLength];

        await Assert.ThrowsAsync<CryptographicException>(
            async () => await _algorithm.EncryptAsync(
                "Test payload"u8.ToArray(),
                invalidKey,
                ReadOnlyMemory<byte>.Empty));
    }

    private async Task<Dictionary<string, byte[]>> CreateEncryptedComponentsAsync()
    {
        var components = await _algorithm.EncryptAsync(
            "SecureRequest robustness test"u8.ToArray(),
            TestKey,
            ReadOnlyMemory<byte>.Empty);

        return components.ToDictionary(
            component => component.Key,
            component => component.Value.ToArray(),
            StringComparer.Ordinal);
    }
}
