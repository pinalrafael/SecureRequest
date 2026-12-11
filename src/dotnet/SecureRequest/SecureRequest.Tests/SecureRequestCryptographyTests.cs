
using SecureRequest;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using SecureRequest.Models;

namespace SecureRequest.Tests;

/// <summary>
/// Contains tests for SecureRequest cryptographic operations.
/// </summary>
public sealed class SecureRequestCryptographyTests
{
    [Fact]
    public async Task DecryptAsync_ShouldRejectDifferentKey()
    {
        // Arrange
        var encryptionProcessor = new SecureRequestProcessor(
            CreateOptions(CreateKey(1)));

        var decryptionProcessor = new SecureRequestProcessor(
            CreateOptions(CreateKey(2)));

        var encrypted = await encryptionProcessor.EncryptAsync(
            new TestData
            {
                Id = 456,
                Name = "Cryptography test"
            });

        Assert.True(encrypted.IsSuccess);

        // Act
        var result = await decryptionProcessor.DecryptAsync<TestData>(
            encrypted.Data!);

        // Assert
        Assert.False(result.IsSuccess);

        Assert.Equal(
            SecureRequestErrorCode.AuthenticationFailed,
            result.ErrorCode);
    }

    private static SecureRequestOptions CreateOptions(byte[] key)
    {
        return new SecureRequestOptions
        {
            Algorithm = SecureRequestAlgorithmType.Aes256Gcm,
            EnvelopeFormat = EnvelopeFormatType.NamedComponents,
            EnvelopeAuthentication = EnvelopeAuthenticationType.Aad,
            IncludeKeyId = true,
            RequireReplayProtection = false,
            Keys =
            [
                new SecureRequestKey
                {
                    Id = "TEST_KEY",
                    Value = key
                }
            ]
        };
    }

    private static byte[] CreateKey(byte value)
    {
        return Enumerable.Repeat(value, 32).ToArray();
    }

    private sealed class TestData
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
