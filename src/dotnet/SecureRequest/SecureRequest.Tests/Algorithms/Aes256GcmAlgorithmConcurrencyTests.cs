
using SecureRequest.Algorithms;

namespace SecureRequest.Tests.Algorithms;

public sealed class Aes256GcmAlgorithmConcurrencyTests
{
    private const int OperationCount = 100;
    private const int KeySize = 32;

    private static readonly byte[] TestKey =
        Enumerable.Range(0, KeySize)
            .Select(value => (byte)value)
            .ToArray();

    private readonly Aes256GcmAlgorithm _algorithm = new();

    [Fact]
    public async Task EncryptAsync_WhenCalledConcurrently_ShouldGenerateUniqueNonces()
    {
        var operations = Enumerable.Range(0, OperationCount)
            .Select(index => Task.Run(async () =>
            {
                var plaintext = CreatePlaintext(index);

                return await _algorithm.EncryptAsync(
                    plaintext,
                    TestKey,
                    ReadOnlyMemory<byte>.Empty);
            }));

        var results = await Task.WhenAll(operations);

        var nonces = results
            .Select(result => Convert.ToHexString(result["iv"]))
            .ToArray();

        Assert.Equal(OperationCount, nonces.Length);
        Assert.Equal(OperationCount, nonces.Distinct().Count());
    }

    [Fact]
    public async Task EncryptAsync_WhenCalledConcurrently_ShouldPreserveIndependentCiphertexts()
    {
        var operations = Enumerable.Range(0, OperationCount)
            .Select(async index =>
            {
                var plaintext = CreatePlaintext(index);

                var components = await _algorithm.EncryptAsync(
                    plaintext,
                    TestKey,
                    ReadOnlyMemory<byte>.Empty);

                return (Index: index, Plaintext: plaintext, Components: components);
            });

        var results = await Task.WhenAll(operations);

        Assert.Equal(OperationCount, results.Length);

        foreach (var result in results)
        {
            var decrypted = await _algorithm.DecryptAsync(
                result.Components,
                TestKey,
                ReadOnlyMemory<byte>.Empty);

            Assert.Equal(result.Plaintext, decrypted);
        }
    }

    [Fact]
    public async Task DecryptAsync_WhenCalledConcurrently_ShouldPreserveIndependentPlaintexts()
    {
        var encryptedMessages = new List<(byte[] Plaintext, IReadOnlyDictionary<string, byte[]> Components)>();

        for (var index = 0; index < OperationCount; index++)
        {
            var plaintext = CreatePlaintext(index);

            var components = await _algorithm.EncryptAsync(
                plaintext,
                TestKey,
                ReadOnlyMemory<byte>.Empty);

            encryptedMessages.Add((plaintext, components));
        }

        var operations = encryptedMessages.Select(async message =>
        {
            var decrypted = await _algorithm.DecryptAsync(
                message.Components,
                TestKey,
                ReadOnlyMemory<byte>.Empty);

            return (Expected: message.Plaintext, Actual: decrypted);
        });

        var results = await Task.WhenAll(operations);

        Assert.Equal(OperationCount, results.Length);

        foreach (var result in results)
        {
            Assert.Equal(result.Expected, result.Actual);
        }
    }

    [Fact]
    public async Task EncryptAndDecrypt_WhenCalledConcurrently_ShouldPreserveAllMessages()
    {
        var operations = Enumerable.Range(0, OperationCount)
            .Select(async index =>
            {
                var plaintext = CreatePlaintext(index);
                var associatedData = CreateAssociatedData(index);

                var components = await _algorithm.EncryptAsync(
                    plaintext,
                    TestKey,
                    associatedData);

                var decrypted = await _algorithm.DecryptAsync(
                    components,
                    TestKey,
                    associatedData);

                return (Expected: plaintext, Actual: decrypted);
            });

        var results = await Task.WhenAll(operations);

        Assert.Equal(OperationCount, results.Length);

        foreach (var result in results)
        {
            Assert.Equal(result.Expected, result.Actual);
        }
    }

    [Fact]
    public async Task DecryptAsync_WhenCalledConcurrentlyWithDifferentAssociatedData_ShouldNotMixContexts()
    {
        var encryptedMessages = new List<(
            byte[] Plaintext,
            byte[] AssociatedData,
            IReadOnlyDictionary<string, byte[]> Components)>();

        for (var index = 0; index < OperationCount; index++)
        {
            var plaintext = CreatePlaintext(index);
            var associatedData = CreateAssociatedData(index);

            var components = await _algorithm.EncryptAsync(
                plaintext,
                TestKey,
                associatedData);

            encryptedMessages.Add((plaintext, associatedData, components));
        }

        var operations = encryptedMessages.Select(async message =>
        {
            var decrypted = await _algorithm.DecryptAsync(
                message.Components,
                TestKey,
                message.AssociatedData);

            return (Expected: message.Plaintext, Actual: decrypted);
        });

        var results = await Task.WhenAll(operations);

        Assert.Equal(OperationCount, results.Length);

        foreach (var result in results)
        {
            Assert.Equal(result.Expected, result.Actual);
        }
    }

    private static byte[] CreatePlaintext(int index)
    {
        return System.Text.Encoding.UTF8.GetBytes(
            $"SecureRequest concurrent payload #{index:D4}");
    }

    private static byte[] CreateAssociatedData(int index)
    {
        return System.Text.Encoding.UTF8.GetBytes(
            $"SecureRequest associated data #{index:D4}");
    }
}
