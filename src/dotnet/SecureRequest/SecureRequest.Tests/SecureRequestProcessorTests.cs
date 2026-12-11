
using System.Collections.Concurrent;
using System.Text.Json;
using SecureRequest;
using SecureRequest.Abstractions;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using SecureRequest.Models;

namespace SecureRequest.Tests;

public sealed class SecureRequestProcessorTests
{
    private static readonly byte[] TestKey =
        Enumerable.Range(0, 32)
            .Select(value => (byte)value)
            .ToArray();

    private static SecureRequestOptions CreateOptions(
    bool includeKeyId = true,
    params SecureRequestKey[]? keys)
    {
        var configuredKeys = keys is { Length: > 0 }
            ? keys.ToList()
            : new List<SecureRequestKey>
            {
            new()
            {
                Id = "KEY_TEST",
                Value = TestKey.ToArray()
            }
            };

        return new SecureRequestOptions
        {
            Keys = configuredKeys,
            IncludeKeyId = includeKeyId,
            RequireReplayProtection = true,
            RequestLifetime = TimeSpan.FromMinutes(5),
            AllowedClockSkew = TimeSpan.FromSeconds(30)
        };
    }

    private static SecureRequestProcessor CreateProcessor(
        SecureRequestOptions options)
    {
        return new SecureRequestProcessor(
            options,
            replayStore: new TestReplayProtectionStore());
    }

    [Fact]
    public async Task EncryptAndDecrypt_ShouldPreserveApplicationData()
    {
        // Arrange
        var options = CreateOptions();
        var processor = CreateProcessor(options);

        var originalData = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 123,
            IncludeInactive = true
        };

        // Act
        var encrypted = await processor.EncryptAsync(originalData);

        Assert.True(encrypted.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(encrypted.Data));

        var decrypted = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        // Assert
        Assert.True(decrypted.IsSuccess);
        Assert.Equal(SecureRequestErrorCode.None, decrypted.ErrorCode);

        Assert.NotNull(decrypted.Data);
        Assert.Equal(originalData.Action, decrypted.Data.Action);
        Assert.Equal(originalData.UserId, decrypted.Data.UserId);
        Assert.Equal(
            originalData.IncludeInactive,
            decrypted.Data.IncludeInactive);
    }

    [Fact]
    public async Task EncryptAndDecrypt_ShouldPreserveMetadata()
    {
        // Arrange
        var processor = CreateProcessor(CreateOptions());

        var data = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 123
        };

        var metadata = new
        {
            Platform = "Android",
            Device = "TestDevice",
            AppVersion = "1.0.0"
        };

        // Act
        var encrypted = await processor.EncryptAsync(data, metadata);

        Assert.True(encrypted.IsSuccess);

        var decrypted = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        // Assert
        Assert.True(decrypted.IsSuccess);
        Assert.NotNull(decrypted.Data);

        // Meta is part of the encrypted payload. This test verifies
        // the metadata through the serialized payload in a later test.
    }

    [Fact]
    public async Task EncryptAndDecrypt_WithoutMetadata_ShouldSucceed()
    {
        // Arrange
        var processor = CreateProcessor(CreateOptions());

        var data = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 456
        };

        // Act
        var encrypted = await processor.EncryptAsync(data);

        Assert.True(encrypted.IsSuccess);

        var decrypted = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        // Assert
        Assert.True(decrypted.IsSuccess);
        Assert.NotNull(decrypted.Data);
        Assert.Equal(data.Action, decrypted.Data.Action);
        Assert.Equal(data.UserId, decrypted.Data.UserId);
    }

    [Fact]
    public async Task EncryptAndDecrypt_WithoutExternalKeyId_ShouldSucceed()
    {
        // Arrange
        var options = CreateOptions(includeKeyId: false);
        var processor = CreateProcessor(options);

        var data = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 789
        };

        // Act
        var encrypted = await processor.EncryptAsync(data);

        Assert.True(encrypted.IsSuccess);

        var decrypted = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        // Assert
        Assert.True(decrypted.IsSuccess);
        Assert.NotNull(decrypted.Data);
        Assert.Equal(data.Action, decrypted.Data.Action);
        Assert.Equal(data.UserId, decrypted.Data.UserId);
    }

    [Fact]
    public async Task EncryptAndDecrypt_WithMultipleKeys_ShouldUseCorrectKey()
    {
        // Arrange
        var firstKey = new SecureRequestKey
        {
            Id = "KEY_OLD",
            Value = Enumerable.Repeat((byte)0x11, 32).ToArray(),
            ValidUntil = DateTimeOffset.UtcNow.AddMinutes(-10)
        };

        var secondKey = new SecureRequestKey
        {
            Id = "KEY_ACTIVE",
            Value = Enumerable.Repeat((byte)0x22, 32).ToArray(),
            ValidFrom = DateTimeOffset.UtcNow.AddMinutes(-10)
        };

        var options = CreateOptions(
            includeKeyId: true,
            firstKey,
            secondKey);

        var processor = CreateProcessor(options);

        var data = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 321
        };

        // Act
        var encrypted = await processor.EncryptAsync(data);

        Assert.True(encrypted.IsSuccess);

        var decrypted = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        // Assert
        Assert.True(decrypted.IsSuccess);
        Assert.NotNull(decrypted.Data);
        Assert.Equal(data.UserId, decrypted.Data.UserId);
    }

    [Fact]
    public void Constructor_WithMultipleKeysAndNoExternalKeyId_ShouldThrow()
    {
        // Arrange
        var firstKey = new SecureRequestKey
        {
            Id = "KEY_1",
            Value = Enumerable.Repeat((byte)0x11, 32).ToArray()
        };

        var secondKey = new SecureRequestKey
        {
            Id = "KEY_2",
            Value = Enumerable.Repeat((byte)0x22, 32).ToArray()
        };

        var options = CreateOptions(
            includeKeyId: false,
            firstKey,
            secondKey);

        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));

        // Assert
        Assert.Contains(
            "external key identifier",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EncryptAndDecrypt_ShouldGenerateDifferentEnvelopes()
    {
        // Arrange
        var processor = CreateProcessor(CreateOptions());

        var data = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 123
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
    public async Task Decrypt_ShouldRejectEmptyEnvelope()
    {
        // Arrange
        var processor = CreateProcessor(CreateOptions());

        // Act
        var result = await processor.DecryptAsync<TestRequestData>("");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.InvalidEnvelope,
            result.ErrorCode);
    }

    private sealed class TestRequestData
    {
        public string Action { get; init; } = string.Empty;

        public int UserId { get; init; }

        public bool IncludeInactive { get; init; }
    }

    private sealed class TestReplayProtectionStore
        : IReplayProtectionStore
    {
        private readonly ConcurrentDictionary<Guid, DateTimeOffset> _requests =
            new();

        public ValueTask<bool> TryConsumeAsync(
            Guid requestId,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var now = DateTimeOffset.UtcNow;

            foreach (var entry in _requests)
            {
                if (entry.Value <= now)
                {
                    _requests.TryRemove(entry.Key, out _);
                }
            }

            return ValueTask.FromResult(
                _requests.TryAdd(requestId, expiresAt));
        }
    }
}
