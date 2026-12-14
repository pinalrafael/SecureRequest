
using System.Collections.Concurrent;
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
        var options = CreateOptions();
        var processor = CreateProcessor(options);

        var originalData = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 123,
            IncludeInactive = true
        };

        var encrypted = await processor.EncryptAsync(originalData);

        Assert.True(encrypted.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(encrypted.Data));

        var decrypted = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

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

        var encrypted = await processor.EncryptAsync(data, metadata);

        Assert.True(encrypted.IsSuccess);

        var decrypted = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.True(decrypted.IsSuccess);
        Assert.NotNull(decrypted.Data);
    }

    [Fact]
    public async Task EncryptAndDecrypt_WithoutMetadata_ShouldSucceed()
    {
        var processor = CreateProcessor(CreateOptions());

        var data = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 456
        };

        var encrypted = await processor.EncryptAsync(data);

        Assert.True(encrypted.IsSuccess);

        var decrypted = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.True(decrypted.IsSuccess);
        Assert.NotNull(decrypted.Data);
        Assert.Equal(data.Action, decrypted.Data.Action);
        Assert.Equal(data.UserId, decrypted.Data.UserId);
    }

    [Fact]
    public async Task EncryptAndDecrypt_WithoutExternalKeyId_ShouldSucceed()
    {
        var options = CreateOptions(includeKeyId: false);
        var processor = CreateProcessor(options);

        var data = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 789
        };

        var encrypted = await processor.EncryptAsync(data);

        Assert.True(encrypted.IsSuccess);

        var decrypted = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.True(decrypted.IsSuccess);
        Assert.NotNull(decrypted.Data);
        Assert.Equal(data.Action, decrypted.Data.Action);
        Assert.Equal(data.UserId, decrypted.Data.UserId);
    }

    [Fact]
    public async Task EncryptAndDecrypt_WithMultipleKeys_ShouldUseCorrectKey()
    {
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

        var encrypted = await processor.EncryptAsync(data);

        Assert.True(encrypted.IsSuccess);

        var decrypted = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.True(decrypted.IsSuccess);
        Assert.NotNull(decrypted.Data);
        Assert.Equal(data.UserId, decrypted.Data.UserId);
    }

    [Fact]
    public void Constructor_WithMultipleKeysAndNoExternalKeyId_ShouldThrow()
    {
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

        var exception = Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));

        Assert.Contains(
            "external key identifier",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EncryptAndDecrypt_ShouldGenerateDifferentEnvelopes()
    {
        var processor = CreateProcessor(CreateOptions());

        var data = new TestRequestData
        {
            Action = "GetUsers",
            UserId = 123
        };

        var first = await processor.EncryptAsync(data);
        var second = await processor.EncryptAsync(data);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);

        Assert.NotEqual(first.Data, second.Data);
    }

    [Fact]
    public async Task Decrypt_ShouldRejectEmptyEnvelope()
    {
        var processor = CreateProcessor(CreateOptions());

        var result = await processor.DecryptAsync<TestRequestData>("");

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.InvalidEnvelope,
            result.ErrorCode);
    }

    [Fact]
    public void Constructor_WithDuplicateKeyIds_ShouldThrow()
    {
        var firstKey = new SecureRequestKey
        {
            Id = "KEY_DUPLICATE",
            Value = Enumerable.Repeat((byte)0x11, 32).ToArray()
        };

        var secondKey = new SecureRequestKey
        {
            Id = "KEY_DUPLICATE",
            Value = Enumerable.Repeat((byte)0x22, 32).ToArray()
        };

        var options = CreateOptions(
            includeKeyId: true,
            firstKey,
            secondKey);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));

        Assert.Contains(
            "unique",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("KEY WITH SPACE")]
    [InlineData("KEY@INVALID")]
    [InlineData("CHAVE_Á")]
    public void Constructor_WithInvalidKeyIdCharacters_ShouldThrow(
        string keyId)
    {
        var key = new SecureRequestKey
        {
            Id = keyId,
            Value = TestKey.ToArray()
        };

        var options = CreateOptions(keys: [key]);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));

        Assert.Contains(
            "identifier is invalid",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_WithEmptyKeyId_ShouldThrow()
    {
        var key = new SecureRequestKey
        {
            Id = "",
            Value = TestKey.ToArray()
        };

        var options = CreateOptions(keys: [key]);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));

        Assert.Contains(
            "key configuration is invalid",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_WithEmptyKeyValue_ShouldThrow()
    {
        var key = new SecureRequestKey
        {
            Id = "KEY_EMPTY",
            Value = []
        };

        var options = CreateOptions(keys: [key]);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));

        Assert.Contains(
            "key configuration is invalid",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_WithInvalidKeyValidityInterval_ShouldThrow()
    {
        var key = new SecureRequestKey
        {
            Id = "KEY_INVALID_INTERVAL",
            Value = TestKey.ToArray(),
            ValidFrom = DateTimeOffset.UtcNow.AddHours(1),
            ValidUntil = DateTimeOffset.UtcNow
        };

        var options = CreateOptions(keys: [key]);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));

        Assert.Contains(
            "validity interval",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }


    [Fact]
    public void Constructor_WithUnsupportedAlgorithm_ShouldThrow()
    {
        var options = CreateOptions();
        options.Algorithm = (SecureRequestAlgorithmType)999;

        Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));
    }

    [Fact]
    public void Constructor_WithUnsupportedEnvelopeFormat_ShouldThrow()
    {
        var options = CreateOptions();
        options.EnvelopeFormat = (EnvelopeFormatType)999;

        Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));
    }

    [Fact]
    public void Constructor_WithUnsupportedEnvelopeAuthentication_ShouldThrow()
    {
        var options = CreateOptions();
        options.EnvelopeAuthentication =
            (EnvelopeAuthenticationType)999;

        Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidRequestLifetime_ShouldThrow(
        int minutes)
    {
        var options = CreateOptions();
        options.RequestLifetime = TimeSpan.FromMinutes(minutes);

        Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));
    }

    [Fact]
    public void Constructor_WithNegativeAllowedClockSkew_ShouldThrow()
    {
        var options = CreateOptions();
        options.AllowedClockSkew = TimeSpan.FromSeconds(-1);

        Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));
    }

    [Fact]
    public void Constructor_WithEmptyKeys_ShouldThrow()
    {
        var options = CreateOptions();
        options.Keys = [];

        Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));
    }


    [Theory]
    [InlineData(EnvelopeAuthenticationType.Aad)]
    [InlineData(EnvelopeAuthenticationType.Algorithm)]
    public void Constructor_WithAes256GcmAndSupportedAuthentication_ShouldSucceed(
        EnvelopeAuthenticationType authentication)
    {
        var options = CreateOptions();
        options.Algorithm = SecureRequestAlgorithmType.Aes256Gcm;
        options.EnvelopeAuthentication = authentication;

        var processor = CreateProcessor(options);

        Assert.NotNull(processor);
    }

    [Fact]
    public void Constructor_WithCustomAlgorithmAndNoImplementation_ShouldThrow()
    {
        var options = CreateOptions();
        options.Algorithm = SecureRequestAlgorithmType.Custom;

        var exception = Assert.Throws<ArgumentException>(
            () => CreateProcessor(options));

        Assert.Contains(
            "custom algorithm implementation is required",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(EnvelopeAuthenticationType.Aad)]
    [InlineData(EnvelopeAuthenticationType.Algorithm)]
    public void Constructor_WithCustomAlgorithmAndSupportedAuthentication_ShouldSucceed(
        EnvelopeAuthenticationType authentication)
    {
        var options = CreateOptions();
        options.Algorithm = SecureRequestAlgorithmType.Custom;
        options.EnvelopeAuthentication = authentication;

        var processor = new SecureRequestProcessor(
            options,
            customAlgorithm: new TestCustomAlgorithm(),
            replayStore: new TestReplayProtectionStore());

        Assert.NotNull(processor);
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


    private sealed class TestCustomAlgorithm : ISecureRequestAlgorithm
    {
        public IReadOnlyCollection<string> ComponentNames { get; } =
            ["data"];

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

            return ValueTask.FromResult(components["data"].ToArray());
        }
    }

}
