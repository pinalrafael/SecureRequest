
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
        SecureRequestKey? key = null,
        bool includeKeyId = true)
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
            IncludeKeyId = includeKeyId,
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
    public async Task DecryptAsync_WithoutExternalKeyId_WhenRequired_ShouldReturnInvalidEnvelope()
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

        var modifiedEnvelope = EnvelopeSerializer.Serialize(
            new SecureRequestEnvelope
            {
                FormatVersion = envelope.FormatVersion,
                KeyId = null,
                Components = envelope.Components
            });

        var result =
            await processor.DecryptAsync<TestRequestData>(modifiedEnvelope);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.InvalidEnvelope,
            result.ErrorCode);
    }

    [Fact]
    public async Task DecryptAsync_WithExternalKeyId_WhenDisabled_ShouldReturnInvalidEnvelope()
    {
        var options = CreateOptions(
            includeKeyId: false);

        var processor = CreateProcessor(
            options,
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

        Assert.Null(envelope.KeyId);

        var modifiedEnvelope = EnvelopeSerializer.Serialize(
            new SecureRequestEnvelope
            {
                FormatVersion = envelope.FormatVersion,
                KeyId = "KEY_TEST",
                Components = envelope.Components
            });

        var result =
            await processor.DecryptAsync<TestRequestData>(modifiedEnvelope);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.InvalidEnvelope,
            result.ErrorCode);
    }

    [Fact]
    public void Constructor_WithInvalidAes256KeySize_ShouldThrowArgumentException()
    {
        var invalidKey = new SecureRequestKey
        {
            Id = "KEY_INVALID",
            Value = new byte[16]
        };

        var options = CreateOptions(key: invalidKey);

        Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));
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


    [Theory]
    [InlineData(EnvelopeAuthenticationType.Aad, true)]
    [InlineData(EnvelopeAuthenticationType.Algorithm, false)]
    public async Task EncryptAndDecrypt_WithCustomAlgorithm_ShouldPreserveDataAndAuthenticationMode(
        EnvelopeAuthenticationType authentication,
        bool expectsAssociatedData)
    {
        var algorithm = new TrackingCustomAlgorithm();

        var options = new SecureRequestOptions
        {
            Algorithm = SecureRequestAlgorithmType.Custom,
            EnvelopeAuthentication = authentication,
            Keys =
            [
                new SecureRequestKey
            {
                Id = "CUSTOM_TEST",
                Value = Enumerable.Range(0, 32)
                    .Select(value => (byte)value)
                    .ToArray()
            }
            ],
            IncludeKeyId = true,
            RequireReplayProtection = false,
            RequestLifetime = TimeSpan.FromMinutes(5),
            AllowedClockSkew = TimeSpan.FromSeconds(30)
        };

        var processor = new SecureRequestProcessor(
            options,
            customAlgorithm: algorithm);

        const string originalData = "SecureRequest custom algorithm integration";

        var encrypted = await processor.EncryptAsync(originalData);

        Assert.True(encrypted.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(encrypted.Data));

        var decrypted = await processor.DecryptAsync<string>(
            encrypted.Data!);

        Assert.True(decrypted.IsSuccess);
        Assert.Equal(originalData, decrypted.Data);

        Assert.Equal(
            expectsAssociatedData,
            algorithm.LastAssociatedDataLength > 0);
    }


    [Theory]
    [InlineData(EnvelopeAuthenticationType.Aad)]
    [InlineData(EnvelopeAuthenticationType.Algorithm)]
    public async Task DecryptAsync_WithCustomAlgorithmAndModifiedData_ShouldReturnAuthenticationFailed(
        EnvelopeAuthenticationType authentication)
    {
        var options = CreateOptions(requireReplayProtection: false);
        options.Algorithm = SecureRequestAlgorithmType.Custom;
        options.EnvelopeAuthentication = authentication;

        var processor = new SecureRequestProcessor(
            options,
            customAlgorithm: new HmacTestAlgorithm());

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

        modifiedComponents["data"][0] ^= 0x01;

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
    public async Task DecryptAsync_WithCustomAlgorithmAndSharedReplayStore_ShouldRejectSecondConsumption()
    {
        var sharedStore = new TestReplayProtectionStore();

        var encryptionOptions = CreateOptions();
        encryptionOptions.Algorithm = SecureRequestAlgorithmType.Custom;

        var decryptionOptions = CreateOptions();
        decryptionOptions.Algorithm = SecureRequestAlgorithmType.Custom;

        var encryptionProcessor = new SecureRequestProcessor(
            encryptionOptions,
            customAlgorithm: new HmacTestAlgorithm());

        var firstDecryptionProcessor = new SecureRequestProcessor(
            decryptionOptions,
            customAlgorithm: new HmacTestAlgorithm(),
            replayStore: sharedStore);

        var secondDecryptionProcessor = new SecureRequestProcessor(
            decryptionOptions,
            customAlgorithm: new HmacTestAlgorithm(),
            replayStore: sharedStore);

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
    public async Task DecryptAsync_WithCustomAlgorithmAndMissingTag_ShouldReturnInvalidEnvelope()
    {
        var options = CreateOptions(requireReplayProtection: false);
        options.Algorithm = SecureRequestAlgorithmType.Custom;

        var processor = new SecureRequestProcessor(
            options,
            customAlgorithm: new HmacTestAlgorithm());

        var encrypted = await processor.EncryptAsync(
            new TestRequestData
            {
                Action = "GetUsers",
                UserId = 123
            });

        Assert.True(encrypted.IsSuccess);
        Assert.NotNull(encrypted.Data);

        var envelope = EnvelopeSerializer.Deserialize(encrypted.Data);

        var modifiedComponents = envelope.Components
            .Where(component => component.Key != "tag")
            .ToDictionary(
                component => component.Key,
                component => component.Value.ToArray(),
                StringComparer.Ordinal);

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
            SecureRequestErrorCode.InvalidEnvelope,
            result.ErrorCode);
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


    private sealed class TrackingCustomAlgorithm : ISecureRequestAlgorithm
    {
        public IReadOnlyCollection<string> ComponentNames { get; } =
            ["data"];

        public int LastAssociatedDataLength { get; private set; }

        public ValueTask<IReadOnlyDictionary<string, byte[]>> EncryptAsync(
            ReadOnlyMemory<byte> plaintext,
            ReadOnlyMemory<byte> key,
            ReadOnlyMemory<byte> associatedData,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            LastAssociatedDataLength = associatedData.Length;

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

            LastAssociatedDataLength = associatedData.Length;

            return ValueTask.FromResult(components["data"].ToArray());
        }
    }


    private sealed class HmacTestAlgorithm : ISecureRequestAlgorithm
    {
        public IReadOnlyCollection<string> ComponentNames { get; } =
            ["data", "tag"];

        public ValueTask<IReadOnlyDictionary<string, byte[]>> EncryptAsync(
            ReadOnlyMemory<byte> plaintext,
            ReadOnlyMemory<byte> key,
            ReadOnlyMemory<byte> associatedData,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var authenticatedData = Combine(
                associatedData.Span,
                plaintext.Span);

            try
            {
                var tag = HMACSHA256.HashData(
                    key.Span,
                    authenticatedData);

                IReadOnlyDictionary<string, byte[]> components =
                    new Dictionary<string, byte[]>
                    {
                        ["data"] = plaintext.ToArray(),
                        ["tag"] = tag
                    };

                return ValueTask.FromResult(components);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(authenticatedData);
            }
        }

        public ValueTask<byte[]> DecryptAsync(
            IReadOnlyDictionary<string, byte[]> components,
            ReadOnlyMemory<byte> key,
            ReadOnlyMemory<byte> associatedData,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!components.TryGetValue("data", out var data) ||
                !components.TryGetValue("tag", out var receivedTag))
            {
                throw new CryptographicException(
                    "Missing authentication components.");
            }

            var authenticatedData = Combine(
                associatedData.Span,
                data);

            try
            {
                var expectedTag = HMACSHA256.HashData(
                    key.Span,
                    authenticatedData);

                try
                {
                    if (!CryptographicOperations.FixedTimeEquals(
                        expectedTag,
                        receivedTag))
                    {
                        throw new CryptographicException(
                            "Authentication failed.");
                    }

                    return ValueTask.FromResult(data.ToArray());
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(expectedTag);
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(authenticatedData);
            }
        }

        private static byte[] Combine(
            ReadOnlySpan<byte> associatedData,
            ReadOnlySpan<byte> data)
        {
            var result = new byte[
                associatedData.Length + data.Length];

            associatedData.CopyTo(result);
            data.CopyTo(result.AsSpan(associatedData.Length));

            return result;
        }
    }

}
