
using System.Collections.Concurrent;
using System.Security.Cryptography;
using SecureRequest.Abstractions;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using SecureRequest.Envelopes;
using SecureRequest.Models;
using SecureRequest.Serialization;

namespace SecureRequest.Tests.Integration;

public sealed class SecureRequestProcessorIntegrationTests
{
    private static readonly byte[] TestKey =
        Enumerable.Range(0, 32)
            .Select(value => (byte)value)
            .ToArray();

    private static SecureRequestOptions CreateOptions(
        bool requireReplayProtection = true,
        SecureRequestKey? key = null)
    {
        return new SecureRequestOptions
        {
            Keys =
            [
                key ?? new SecureRequestKey
                {
                    Id = "KEY_TEST",
                    Value = TestKey.ToArray()
                }
            ],
            IncludeKeyId = true,
            RequireReplayProtection = requireReplayProtection,
            RequestLifetime = TimeSpan.FromMinutes(5),
            AllowedClockSkew = TimeSpan.Zero
        };
    }

    private static SecureRequestProcessor CreateProcessor(
        SecureRequestOptions options,
        IReplayProtectionStore? replayStore = null)
    {
        return new SecureRequestProcessor(
            options,
            replayStore: replayStore);
    }

    [Fact]
    public async Task DecryptAsync_WithTwoInstancesAndSharedReplayStore_ShouldRejectSecondConsumption()
    {
        var sharedStore = new TestReplayProtectionStore();

        var encryptionProcessor = CreateProcessor(
            CreateOptions(),
            sharedStore);

        var firstDecryptionProcessor = CreateProcessor(
            CreateOptions(),
            sharedStore);

        var secondDecryptionProcessor = CreateProcessor(
            CreateOptions(),
            sharedStore);

        var originalData = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 123
        };

        var encrypted = await encryptionProcessor.EncryptAsync(originalData);

        Assert.True(encrypted.IsSuccess);
        Assert.NotNull(encrypted.Data);

        var firstResult =
            await firstDecryptionProcessor.DecryptAsync<TestRequestData>(
                encrypted.Data);

        var secondResult =
            await secondDecryptionProcessor.DecryptAsync<TestRequestData>(
                encrypted.Data);

        Assert.True(firstResult.IsSuccess);
        Assert.NotNull(firstResult.Data);
        Assert.Equal(originalData.UserId, firstResult.Data.UserId);

        Assert.False(secondResult.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.ReplayDetected,
            secondResult.ErrorCode);
    }

    [Fact]
    public async Task DecryptAsync_WithModifiedCiphertext_ShouldReturnAuthenticationFailed()
    {
        var processor = CreateProcessor(
            CreateOptions(),
            new TestReplayProtectionStore());

        var encrypted = await processor.EncryptAsync(
            new TestRequestData
            {
                Action = "GetUsers",
                UserId = 123
            });

        Assert.True(encrypted.IsSuccess);
        Assert.NotNull(encrypted.Data);

        var envelope = EnvelopeSerializer.Deserialize(encrypted.Data);

        var modifiedComponents = envelope.Components.ToDictionary(
            component => component.Key,
            component => component.Value.ToArray(),
            StringComparer.Ordinal);

        modifiedComponents["ct"][0] ^= 0x01;

        var modifiedEnvelope = EnvelopeSerializer.Serialize(
            new SecureRequestEnvelope
            {
                FormatVersion = envelope.FormatVersion,
                KeyId = envelope.KeyId,
                Components = modifiedComponents
            });

        var result =
            await processor.DecryptAsync<TestRequestData>(modifiedEnvelope);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.AuthenticationFailed,
            result.ErrorCode);
    }

    [Fact]
    public async Task DecryptAsync_WithUnknownKeyId_ShouldReturnUnknownKey()
    {
        var processor = CreateProcessor(
            CreateOptions(),
            new TestReplayProtectionStore());

        var encrypted = await processor.EncryptAsync(
            new TestRequestData
            {
                Action = "GetUsers",
                UserId = 456
            });

        Assert.True(encrypted.IsSuccess);
        Assert.NotNull(encrypted.Data);

        var envelope = EnvelopeSerializer.Deserialize(encrypted.Data);

        var modifiedEnvelope = EnvelopeSerializer.Serialize(
            new SecureRequestEnvelope
            {
                FormatVersion = envelope.FormatVersion,
                KeyId = "UNKNOWN_KEY",
                Components = envelope.Components
            });

        var result =
            await processor.DecryptAsync<TestRequestData>(modifiedEnvelope);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.UnknownKey,
            result.ErrorCode);
    }

    [Fact]
    public async Task DecryptAsync_WithExpiredPayload_ShouldReturnRequestExpired()
    {
        var options = CreateOptions(requireReplayProtection: false);
        options.Algorithm = SecureRequestAlgorithmType.Custom;

        var processor = new SecureRequestProcessor(
            options,
            customAlgorithm: new TestPayloadAlgorithm());

        var payload = new SecureRequestPayload<TestRequestData>
        {
            Version = 1,
            RequestId = Guid.NewGuid(),
            KeyId = "KEY_TEST",
            CreatedAt = DateTimeOffset.UtcNow
                .AddMinutes(-10)
                .ToUnixTimeSeconds(),
            Data = new TestRequestData
            {
                Action = "GetUsers",
                UserId = 789
            }
        };

        var payloadBytes = SecureRequestJson.Serialize(payload);

        var envelope = EnvelopeSerializer.Serialize(
            new SecureRequestEnvelope
            {
                FormatVersion = "SR1",
                KeyId = "KEY_TEST",
                Components = new Dictionary<string, byte[]>
                {
                    ["data"] = payloadBytes
                }
            });

        var result =
            await processor.DecryptAsync<TestRequestData>(envelope);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.RequestExpired,
            result.ErrorCode);
    }

    [Fact]
    public async Task DecryptAsync_WhenReplayProtectionIsDisabled_ShouldAllowRepeatedRequests()
    {
        var options = CreateOptions(requireReplayProtection: false);

        var encryptionProcessor = CreateProcessor(options);
        var decryptionProcessor = CreateProcessor(options);

        var originalData = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 987
        };

        var encrypted = await encryptionProcessor.EncryptAsync(originalData);

        Assert.True(encrypted.IsSuccess);
        Assert.NotNull(encrypted.Data);

        var firstResult =
            await decryptionProcessor.DecryptAsync<TestRequestData>(
                encrypted.Data);

        var secondResult =
            await decryptionProcessor.DecryptAsync<TestRequestData>(
                encrypted.Data);

        Assert.True(firstResult.IsSuccess);
        Assert.True(secondResult.IsSuccess);

        Assert.NotNull(firstResult.Data);
        Assert.NotNull(secondResult.Data);

        Assert.Equal(originalData.UserId, firstResult.Data.UserId);
        Assert.Equal(originalData.UserId, secondResult.Data.UserId);
    }

    private sealed class TestRequestData
    {
        public string Action { get; init; } = string.Empty;

        public int UserId { get; init; }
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

            return ValueTask.FromResult(
                _requests.TryAdd(requestId, expiresAt));
        }
    }

    private sealed class TestPayloadAlgorithm : ISecureRequestAlgorithm
    {
        private static readonly IReadOnlyCollection<string> Names =
            Array.AsReadOnly(["data"]);

        public IReadOnlyCollection<string> ComponentNames => Names;

        public ValueTask<IReadOnlyDictionary<string, byte[]>> EncryptAsync(
            ReadOnlyMemory<byte> plaintext,
            ReadOnlyMemory<byte> key,
            ReadOnlyMemory<byte> associatedData,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            IReadOnlyDictionary<string, byte[]> components =
                new Dictionary<string, byte[]>
                {
                    ["data"] = plaintext.ToArray()
                };

            return ValueTask.FromResult(components);
        }

        public ValueTask<byte[]> DecryptAsync(
            IReadOnlyDictionary<string, byte[]> components,
            ReadOnlyMemory<byte> key,
            ReadOnlyMemory<byte> associatedData,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!components.TryGetValue("data", out var data))
            {
                throw new CryptographicException(
                    "Missing test payload.");
            }

            return ValueTask.FromResult(data.ToArray());
        }
    }
}
