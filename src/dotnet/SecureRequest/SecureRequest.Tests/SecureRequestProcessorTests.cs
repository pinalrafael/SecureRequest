
using SecureRequest;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using SecureRequest.Models;

namespace SecureRequest.Tests;

public sealed class SecureRequestProcessorTests
{
    private static SecureRequestOptions CreateOptions()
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
                    Value = new byte[32]
                }
            ]
        };
    }

    [Fact]
    public async Task EncryptAndDecrypt_ShouldPreserveOriginalData()
    {
        // Arrange
        var options = CreateOptions();
        var processor = new SecureRequestProcessor(options);

        var originalData = new TestData
        {
            Id = 123,
            Name = "SecureRequest"
        };

        // Act
        var encrypted = await processor.EncryptAsync(originalData);

        Assert.True(encrypted.IsSuccess);

        var decrypted = await processor.DecryptAsync<TestData>(
            encrypted.Data!);

        // Assert
        Assert.True(decrypted.IsSuccess);
        Assert.Equal(originalData.Id, decrypted.Data!.Id);
        Assert.Equal(originalData.Name, decrypted.Data.Name);
    }

    [Fact]
    public async Task EncryptAsync_ShouldGenerateDifferentEnvelopes()
    {
        // Arrange
        var processor = new SecureRequestProcessor(CreateOptions());

        var data = new TestData
        {
            Id = 1,
            Name = "Test"
        };

        // Act
        var first = await processor.EncryptAsync(data);
        var second = await processor.EncryptAsync(data);

        // Assert
        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);

        Assert.NotEqual(first.Data, second.Data);
    }

    [Fact]
    public async Task DecryptAsync_ShouldRejectInvalidEnvelope()
    {
        // Arrange
        var processor = new SecureRequestProcessor(CreateOptions());

        // Act
        var result = await processor.DecryptAsync<TestData>(
            "INVALID_ENVELOPE");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.InvalidEnvelope,
            result.ErrorCode);
    }

    private sealed class TestData
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
