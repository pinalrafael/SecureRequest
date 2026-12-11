
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using SecureRequest;
using SecureRequest.Abstractions;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using SecureRequest.Models;

namespace SecureRequest.Tests;

public class SecureRequestProcessorErrorTests
{
    private static readonly byte[] TestKey =
        Enumerable.Range(0, 32)
            .Select(value => (byte)value)
            .ToArray();

    [Fact]
    public async Task Decrypt_InvalidBase64_ShouldReturnInvalidEnvelope()
    {
        var processor = CreateProcessor();

        var result = await processor.DecryptAsync<TestRequestData>(
            "not-valid-base64!");

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.InvalidEnvelope,
            result.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_UnsupportedEnvelopeVersion_ShouldReturnInvalidEnvelope()
    {
        var processor = CreateProcessor();

        var envelope = Convert.ToBase64String(
            Encoding.UTF8.GetBytes("SR2|KEY_TEST|data=AA"));

        var result = await processor.DecryptAsync<TestRequestData>(
            envelope);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.InvalidEnvelope,
            result.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_UnknownComponent_ShouldReturnInvalidEnvelope()
    {
        var processor = CreateProcessor();

        var envelope = Convert.ToBase64String(
            Encoding.UTF8.GetBytes("SR1|KEY_TEST|unknown=AA"));

        var result = await processor.DecryptAsync<TestRequestData>(
            envelope);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.InvalidEnvelope,
            result.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_UnknownExternalKey_ShouldReturnUnknownKey()
    {
        var encryptionProcessor = CreateProcessor(
            keyId: "KEY_OTHER");

        var decryptionProcessor = CreateProcessor(
            keyId: "KEY_TEST");

        var encrypted = await encryptionProcessor.EncryptAsync(
            new TestRequestData
            {
                Name = "Test"
            });

        Assert.True(encrypted.IsSuccess);

        var result = await decryptionProcessor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.UnknownKey,
            result.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_AlgorithmAuthenticationFailure_ShouldReturnAuthenticationFailed()
    {
        var algorithm = new TestAlgorithm
        {
            ThrowAuthenticationExceptionOnDecrypt = true
        };

        var processor = CreateProcessor(
            algorithm: algorithm);

        var encrypted = await processor.EncryptAsync(
            new TestRequestData
            {
                Name = "Test"
            });

        Assert.True(encrypted.IsSuccess);

        var result = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.AuthenticationFailed,
            result.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_InvalidPayloadJson_ShouldReturnInvalidPayload()
    {
        var algorithm = new TestAlgorithm
        {
            PlaintextTransform = _ =>
                Encoding.UTF8.GetBytes("{invalid-json")
        };

        var processor = CreateProcessor(
            algorithm: algorithm);

        var encrypted = await processor.EncryptAsync(
            new TestRequestData
            {
                Name = "Test"
            });

        Assert.True(encrypted.IsSuccess);

        var result = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.InvalidPayload,
            result.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_UnsupportedPayloadVersion_ShouldReturnUnsupportedVersion()
    {
        var algorithm = new TestAlgorithm
        {
            PlaintextTransform = plaintext =>
            {
                var json = JsonNode.Parse(plaintext)!;
                json["version"] = 999;

                return Encoding.UTF8.GetBytes(json.ToJsonString());
            }
        };

        var processor = CreateProcessor(
            algorithm: algorithm);

        var encrypted = await processor.EncryptAsync(
            new TestRequestData
            {
                Name = "Test"
            });

        Assert.True(encrypted.IsSuccess);

        var result = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.UnsupportedVersion,
            result.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_FutureTimestamp_ShouldReturnInvalidTimestamp()
    {
        var algorithm = new TestAlgorithm
        {
            PlaintextTransform = plaintext =>
            {
                var json = JsonNode.Parse(plaintext)!;

                json["createdAt"] = DateTimeOffset.UtcNow
                    .AddMinutes(10)
                    .ToUnixTimeSeconds();

                return Encoding.UTF8.GetBytes(json.ToJsonString());
            }
        };

        var processor = CreateProcessor(
            algorithm: algorithm);

        var encrypted = await processor.EncryptAsync(
            new TestRequestData
            {
                Name = "Test"
            });

        Assert.True(encrypted.IsSuccess);

        var result = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.InvalidTimestamp,
            result.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_ExpiredRequest_ShouldReturnRequestExpired()
    {
        var algorithm = new TestAlgorithm
        {
            PlaintextTransform = plaintext =>
            {
                var json = JsonNode.Parse(plaintext)!;

                json["createdAt"] = DateTimeOffset.UtcNow
                    .AddMinutes(-10)
                    .ToUnixTimeSeconds();

                return Encoding.UTF8.GetBytes(json.ToJsonString());
            }
        };

        var processor = CreateProcessor(
            algorithm: algorithm);

        var encrypted = await processor.EncryptAsync(
            new TestRequestData
            {
                Name = "Test"
            });

        Assert.True(encrypted.IsSuccess);

        var result = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.RequestExpired,
            result.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_InternalKeyIdMismatch_ShouldReturnAuthenticationFailed()
    {
        var algorithm = new TestAlgorithm
        {
            PlaintextTransform = plaintext =>
            {
                var json = JsonNode.Parse(plaintext)!;
                json["keyId"] = "KEY_OTHER";

                return Encoding.UTF8.GetBytes(json.ToJsonString());
            }
        };

        var processor = CreateProcessor(
            algorithm: algorithm);

        var encrypted = await processor.EncryptAsync(
            new TestRequestData
            {
                Name = "Test"
            });

        Assert.True(encrypted.IsSuccess);

        var result = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.AuthenticationFailed,
            result.ErrorCode);
    }

    private static SecureRequestProcessor CreateProcessor(
        string keyId = "KEY_TEST",
        TestAlgorithm? algorithm = null)
    {
        var options = new SecureRequestOptions
        {
            Algorithm = algorithm is null
                ? SecureRequestAlgorithmType.Aes256Gcm
                : SecureRequestAlgorithmType.Custom,

            Keys =
            [
                new SecureRequestKey
                {
                    Id = keyId,
                    Value = TestKey.ToArray()
                }
            ],

            IncludeKeyId = true,
            RequireReplayProtection = false,
            RequestLifetime = TimeSpan.FromMinutes(5),
            AllowedClockSkew = TimeSpan.FromSeconds(30)
        };

        return new SecureRequestProcessor(
            options,
            customAlgorithm: algorithm);
    }

    private sealed class TestRequestData
    {
        public string Name { get; init; } = string.Empty;
    }

    private sealed class TestAlgorithm : ISecureRequestAlgorithm
    {
        public IReadOnlyCollection<string> ComponentNames { get; } =
        [
            "data"
        ];

        public Func<byte[], byte[]>? PlaintextTransform { get; init; }

        public bool ThrowAuthenticationExceptionOnDecrypt { get; init; }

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

            if (ThrowAuthenticationExceptionOnDecrypt)
            {
                throw new CryptographicException(
                    "Simulated authentication failure.");
            }

            if (!components.TryGetValue("data", out var data))
            {
                throw new CryptographicException(
                    "Missing test data component.");
            }

            var plaintext = data.ToArray();

            if (PlaintextTransform is not null)
            {
                plaintext = PlaintextTransform(plaintext);
            }

            return ValueTask.FromResult(plaintext);
        }
    }
}
