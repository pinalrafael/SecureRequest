
using SecureRequest;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using SecureRequest.Models;
using SecureRequest.Security;

namespace SecureRequest.Tests;

/// <summary>
/// Contains tests for SecureRequest replay protection.
/// </summary>
public sealed class SecureRequestReplayProtectionTests
{
    [Fact]
    public async Task DecryptAsync_ShouldRejectPreviouslyProcessedMessage()
    {
        // Arrange
        var replayStore = new InMemoryReplayProtectionStore();

        var options = CreateOptions();
        options.RequireReplayProtection = true;

        var processor = new SecureRequestProcessor(
            options,
            replayStore: replayStore);

        var encrypted = await processor.EncryptAsync(new TestData
        {
            Id = 123,
            Name = "Replay test"
        });

        Assert.True(encrypted.IsSuccess);

        // Act
        var firstResult = await processor.DecryptAsync<TestData>(
            encrypted.Data!);

        var secondResult = await processor.DecryptAsync<TestData>(
            encrypted.Data!);

        // Assert
        Assert.True(firstResult.IsSuccess);

        Assert.False(secondResult.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.ReplayDetected,
            secondResult.ErrorCode);
    }

    [Fact]
    public void Constructor_ShouldRequireReplayStoreWhenReplayProtectionIsEnabled()
    {
        // Arrange
        var options = CreateOptions();
        options.RequireReplayProtection = true;

        // Act
        var action = () => new SecureRequestProcessor(options);

        // Assert
        Assert.Throws<ArgumentException>(action);
    }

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

    private sealed class TestData
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
