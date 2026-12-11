
using SecureRequest;
using SecureRequest.Abstractions;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using System.Runtime.InteropServices;
using Xunit;

namespace SecureRequest.Tests;

public sealed class CustomAlgorithmTests
{
    [Fact]
    public async Task Processor_ShouldKeepComponentNamesSnapshot()
    {
        var algorithm = new TestAlgorithm();
        var processor = CreateProcessor(algorithm);

        // Altera a coleção exposta pelo algoritmo após a construção.
        algorithm.MutableComponentNames[0] = "modified";

        var result = await processor.EncryptAsync(
            new { Message = "Snapshot test" });

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.False(string.IsNullOrWhiteSpace(result.Data));
    }

    [Fact]
    public async Task Processor_ShouldIsolateKeyBufferBetweenCalls()
    {
        var algorithm = new TestAlgorithm
        {
            MutateInputBuffers = true
        };

        var processor = CreateProcessor(algorithm);

        var expectedKey = Enumerable.Range(0, 32)
            .Select(value => (byte)value)
            .ToArray();

        var firstResult = await processor.EncryptAsync(
            new { Message = "First request" });

        var secondResult = await processor.EncryptAsync(
            new { Message = "Second request" });

        Assert.True(firstResult.IsSuccess, firstResult.ErrorMessage);
        Assert.True(secondResult.IsSuccess, secondResult.ErrorMessage);

        Assert.Equal(2, algorithm.ReceivedKeys.Count);

        Assert.Equal(expectedKey, algorithm.ReceivedKeys[0]);
        Assert.Equal(expectedKey, algorithm.ReceivedKeys[1]);
    }


    [Fact]
    public async Task Processor_ShouldRoundTripWithCustomAlgorithm()
    {
        var algorithm = new TestAlgorithm();
        var processor = CreateProcessor(algorithm);

        var original = new TestPayload
        {
            Message = "Custom algorithm round trip",
            Number = 123
        };

        var encryption = await processor.EncryptAsync(original);

        Assert.True(encryption.IsSuccess, encryption.ErrorMessage);
        Assert.False(string.IsNullOrWhiteSpace(encryption.Data));

        var decryption = await processor.DecryptAsync<TestPayload>(
            encryption.Data!);

        Assert.True(decryption.IsSuccess, decryption.ErrorMessage);
        Assert.NotNull(decryption.Data);

        Assert.Equal(original.Message, decryption.Data.Message);
        Assert.Equal(original.Number, decryption.Data.Number);
    }

    [Fact]
    public async Task Processor_ShouldSupportConcurrentEncryptionWithCustomAlgorithm()
    {
        var algorithm = new TestAlgorithm();
        var processor = CreateProcessor(algorithm);

        const int requestCount = 50;

        var tasks = Enumerable.Range(0, requestCount)
            .Select(async index =>
            {
                var result = await processor.EncryptAsync(
                    new TestPayload
                    {
                        Message = $"Concurrent request {index}",
                        Number = index
                    });

                Assert.True(result.IsSuccess, result.ErrorMessage);
                Assert.False(string.IsNullOrWhiteSpace(result.Data));

                return result.Data!;
            });

        var envelopes = await Task.WhenAll(tasks);

        Assert.Equal(requestCount, envelopes.Length);

        Assert.Equal(
            requestCount,
            envelopes.Distinct(StringComparer.Ordinal).Count());
    }

    private sealed class TestPayload
    {
        public string Message { get; set; } = string.Empty;

        public int Number { get; set; }
    }

    private static SecureRequestProcessor CreateProcessor(
        ISecureRequestAlgorithm algorithm)
    {
        var options = new SecureRequestOptions
        {
            Algorithm = SecureRequestAlgorithmType.Custom,
            EnvelopeFormat = EnvelopeFormatType.NamedComponents,
            EnvelopeAuthentication = EnvelopeAuthenticationType.Aad,
            RequireReplayProtection = false,
            Keys =
            [
                new SecureRequestKey
                {
                    Id = "KEY_TEST",
                    Value = Enumerable.Range(0, 32)
                        .Select(value => (byte)value)
                        .ToArray()
                }
            ]
        };

        return new SecureRequestProcessor(options, algorithm);
    }

    /// <summary>
    /// Algoritmo fictício utilizado exclusivamente nos testes.
    /// Não oferece proteção criptográfica.
    /// </summary>
    private sealed class TestAlgorithm : ISecureRequestAlgorithm
    {
        private readonly string[] _outputComponentNames =
        [
            "ct",
            "iv",
            "tag"
        ];

        public List<string> MutableComponentNames { get; } =
        [
            "ct",
            "iv",
            "tag"
        ];

        public IReadOnlyCollection<string> ComponentNames =>
            MutableComponentNames;

        public bool MutateInputBuffers { get; init; }

        public List<byte[]> ReceivedKeys { get; } = [];

        public ValueTask<IReadOnlyDictionary<string, byte[]>> EncryptAsync(
            ReadOnlyMemory<byte> plaintext,
            ReadOnlyMemory<byte> key,
            ReadOnlyMemory<byte> associatedData,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ReceivedKeys.Add(key.ToArray());

            var ciphertext = plaintext.ToArray();

            if (MutateInputBuffers)
            {
                Mutate(plaintext);
                Mutate(key);
                Mutate(associatedData);
            }

            IReadOnlyDictionary<string, byte[]> components =
                new Dictionary<string, byte[]>(StringComparer.Ordinal)
                {
                    [_outputComponentNames[0]] = ciphertext,
                    [_outputComponentNames[1]] = [1, 2, 3],
                    [_outputComponentNames[2]] = [4, 5, 6]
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

            return ValueTask.FromResult(
                components["ct"].ToArray());
        }

        private static void Mutate(ReadOnlyMemory<byte> memory)
        {
            if (MemoryMarshal.TryGetArray(
                    memory,
                    out ArraySegment<byte> segment)
                && segment.Array is not null
                && segment.Count > 0)
            {
                segment.Array[segment.Offset] ^= 0xFF;
            }
        }
    }
}
