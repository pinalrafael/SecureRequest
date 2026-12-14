
using System.Security.Cryptography;
using SecureRequest.Abstractions;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using SecureRequest.Envelopes;
using SecureRequest.Models;
using SecureRequest.Serialization;

namespace SecureRequest.Tests.Integration;

public sealed class SecureRequestProcessorMemoryTests
{
    private static readonly byte[] TestKey = new byte[32];

    [Fact]
    public async Task DecryptAsync_WhenSuccessful_ShouldClearAlgorithmPlaintextBuffer()
    {
        var payload = new SecureRequestPayload<TestRequestData>
        {
            Version = 1,
            RequestId = Guid.NewGuid(),
            KeyId = "KEY_TEST",
            CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Data = new TestRequestData
            {
                Action = "GetUsers",
                UserId = 123
            }
        };

        var plaintext = SecureRequestJson.Serialize(payload);

        var algorithm = new TrackingPayloadAlgorithm(plaintext);
        var processor = CreateProcessor(algorithm);

        var result = await processor.DecryptAsync<TestRequestData>(
            CreateEnvelope());

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(123, result.Data.UserId);

        AssertBufferIsCleared(algorithm.ReturnedPlaintext);
    }

    [Fact]
    public async Task DecryptAsync_WhenPayloadIsInvalid_ShouldClearAlgorithmPlaintextBuffer()
    {
        var plaintext = new byte[]
        {
            0x01, 0x02, 0x03, 0x04,
            0x05, 0x06, 0x07, 0x08
        };

        var algorithm = new TrackingPayloadAlgorithm(plaintext);
        var processor = CreateProcessor(algorithm);

        var result = await processor.DecryptAsync<TestRequestData>(
            CreateEnvelope());

        Assert.False(result.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.InvalidPayload,
            result.ErrorCode);

        AssertBufferIsCleared(algorithm.ReturnedPlaintext);
    }

    private static SecureRequestProcessor CreateProcessor(
        ISecureRequestAlgorithm algorithm)
    {
        var options = new SecureRequestOptions
        {
            Algorithm = SecureRequestAlgorithmType.Custom,
            EnvelopeAuthentication = EnvelopeAuthenticationType.Aad,
            IncludeKeyId = true,
            RequireReplayProtection = false,
            RequestLifetime = TimeSpan.FromMinutes(5),
            AllowedClockSkew = TimeSpan.Zero,
            Keys =
            [
                new SecureRequestKey
                {
                    Id = "KEY_TEST",
                    Value = TestKey.ToArray()
                }
            ]
        };

        return new SecureRequestProcessor(
            options,
            customAlgorithm: algorithm);
    }

    private static string CreateEnvelope()
    {
        return EnvelopeSerializer.Serialize(
            new SecureRequestEnvelope
            {
                FormatVersion = "SR1",
                KeyId = "KEY_TEST",
                Components = new Dictionary<string, byte[]>
                {
                    ["data"] = [0x01]
                }
            });
    }

    private static void AssertBufferIsCleared(byte[] buffer)
    {
        Assert.NotEmpty(buffer);

        Assert.All(
            buffer,
            value => Assert.Equal((byte)0, value));
    }

    private sealed class TestRequestData
    {
        public string Action { get; init; } = string.Empty;

        public int UserId { get; init; }
    }

    private sealed class TrackingPayloadAlgorithm(
        byte[] plaintext) : ISecureRequestAlgorithm
    {
        private static readonly IReadOnlyCollection<string> Names =
            Array.AsReadOnly(["data"]);

        public byte[] ReturnedPlaintext { get; } = plaintext;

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

            return ValueTask.FromResult(ReturnedPlaintext);
        }
    }
}
