
using System.Collections.Concurrent;
using SecureRequest;
using SecureRequest.Abstractions;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using SecureRequest.Models;

namespace SecureRequest.Tests;

public class SecureRequestReplayProtectionTests
{
    private static readonly byte[] TestKey =
        Enumerable.Range(0, 32)
            .Select(value => (byte)value)
            .ToArray();

    [Fact]
    public async Task Decrypt_FirstRequest_ShouldSucceed()
    {
        var store = new TestReplayProtectionStore();
        var processor = CreateProcessor(store);

        var encrypted = await EncryptRequestAsync(processor);

        Assert.True(encrypted.IsSuccess);

        var result = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.True(result.IsSuccess);
        Assert.Equal(SecureRequestErrorCode.None, result.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_RepeatedRequest_ShouldReturnReplayDetected()
    {
        var store = new TestReplayProtectionStore();
        var processor = CreateProcessor(store);

        var encrypted = await EncryptRequestAsync(processor);

        Assert.True(encrypted.IsSuccess);

        var firstResult = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.True(firstResult.IsSuccess);

        var secondResult = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.False(secondResult.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.ReplayDetected,
            secondResult.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_DifferentRequests_ShouldSucceed()
    {
        var store = new TestReplayProtectionStore();
        var processor = CreateProcessor(store);

        var firstEncrypted = await EncryptRequestAsync(
            processor,
            "First");

        var secondEncrypted = await EncryptRequestAsync(
            processor,
            "Second");

        Assert.True(firstEncrypted.IsSuccess);
        Assert.True(secondEncrypted.IsSuccess);

        var firstResult = await processor.DecryptAsync<TestRequestData>(
            firstEncrypted.Data!);

        var secondResult = await processor.DecryptAsync<TestRequestData>(
            secondEncrypted.Data!);

        Assert.True(firstResult.IsSuccess);
        Assert.True(secondResult.IsSuccess);

        Assert.Equal("First", firstResult.Data!.Name);
        Assert.Equal("Second", secondResult.Data!.Name);
    }

    [Fact]
    public async Task Decrypt_ConcurrentRequestsWithSameEnvelope_ShouldAcceptOnlyOne()
    {
        var store = new TestReplayProtectionStore();
        var processor = CreateProcessor(store);

        var encrypted = await EncryptRequestAsync(processor);

        Assert.True(encrypted.IsSuccess);

        var firstTask = processor
            .DecryptAsync<TestRequestData>(encrypted.Data!)
            .AsTask();

        var secondTask = processor
            .DecryptAsync<TestRequestData>(encrypted.Data!)
            .AsTask();

        var results = await Task.WhenAll(
            firstTask,
            secondTask);

        var successfulResults = results.Count(
            result => result.IsSuccess);

        var replayResults = results.Count(
            result => result.ErrorCode ==
                      SecureRequestErrorCode.ReplayDetected);

        Assert.Equal(1, successfulResults);
        Assert.Equal(1, replayResults);
    }

    [Fact]
    public async Task Decrypt_ReplayStoreFailure_ShouldPropagateException()
    {
        var store = new FailingReplayProtectionStore();
        var processor = CreateProcessor(store);

        var encrypted = await EncryptRequestAsync(processor);

        Assert.True(encrypted.IsSuccess);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
            {
                await processor.DecryptAsync<TestRequestData>(
                    encrypted.Data!);
            });

        Assert.Equal(
            "Simulated replay store failure.",
            exception.Message);
    }

    [Fact]
    public async Task Decrypt_AutomaticReplayStore_ShouldDetectRepeatedRequest()
    {
        var processor = CreateProcessor();

        var encrypted = await EncryptRequestAsync(processor);

        Assert.True(encrypted.IsSuccess);

        var firstResult = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        var secondResult = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.True(firstResult.IsSuccess);

        Assert.False(secondResult.IsSuccess);
        Assert.Equal(
            SecureRequestErrorCode.ReplayDetected,
            secondResult.ErrorCode);
    }

    [Fact]
    public async Task Decrypt_SeparateProcessors_ShouldHaveIndependentReplayStores()
    {
        var firstProcessor = CreateProcessor();
        var secondProcessor = CreateProcessor();

        var encrypted = await EncryptRequestAsync(firstProcessor);

        Assert.True(encrypted.IsSuccess);

        var firstResult = await firstProcessor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        var secondResult = await secondProcessor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.True(firstResult.IsSuccess);
        Assert.True(secondResult.IsSuccess);

        Assert.Equal("Test", firstResult.Data!.Name);
        Assert.Equal("Test", secondResult.Data!.Name);
    }

    [Fact]
    public async Task Decrypt_ReplayProtectionDisabled_ShouldAllowRepeatedRequests()
    {
        var processor = CreateProcessor(
            replayStore: null,
            requireReplayProtection: false);

        var encrypted = await EncryptRequestAsync(processor);

        Assert.True(encrypted.IsSuccess);

        var firstResult = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        var secondResult = await processor.DecryptAsync<TestRequestData>(
            encrypted.Data!);

        Assert.True(firstResult.IsSuccess);
        Assert.True(secondResult.IsSuccess);

        Assert.Equal("Test", firstResult.Data!.Name);
        Assert.Equal("Test", secondResult.Data!.Name);
    }

    private static async Task<SecureRequestResult<string>> EncryptRequestAsync(
        SecureRequestProcessor processor,
        string name = "Test")
    {
        var result = await processor.EncryptAsync(
            new TestRequestData
            {
                Name = name
            });

        if (!result.IsSuccess || result.Data is null)
        {
            throw new InvalidOperationException(
                "Failed to encrypt the test request.");
        }

        return SecureRequestResult<string>.Success(result.Data);
    }

    private static SecureRequestProcessor CreateProcessor(
        IReplayProtectionStore? replayStore = null,
        bool requireReplayProtection = true)
    {
        var options = new SecureRequestOptions
        {
            Algorithm = SecureRequestAlgorithmType.Aes256Gcm,

            Keys =
            [
                new SecureRequestKey
                {
                    Id = "KEY_TEST",
                    Value = TestKey.ToArray()
                }
            ],

            IncludeKeyId = true,
            RequireReplayProtection = requireReplayProtection,
            RequestLifetime = TimeSpan.FromMinutes(5),
            AllowedClockSkew = TimeSpan.FromSeconds(30)
        };

        return new SecureRequestProcessor(
            options,
            replayStore: replayStore);
    }

    private sealed class TestRequestData
    {
        public string Name { get; init; } = string.Empty;
    }

    private sealed class TestReplayProtectionStore
        : IReplayProtectionStore
    {
        private readonly ConcurrentDictionary<Guid, DateTimeOffset>
            _requests = new();

        public ValueTask<bool> TryConsumeAsync(
            Guid requestId,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var consumed = _requests.TryAdd(
                requestId,
                expiresAt);

            return ValueTask.FromResult(consumed);
        }
    }

    private sealed class FailingReplayProtectionStore
        : IReplayProtectionStore
    {
        public ValueTask<bool> TryConsumeAsync(
            Guid requestId,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            throw new InvalidOperationException(
                "Simulated replay store failure.");
        }
    }
}
