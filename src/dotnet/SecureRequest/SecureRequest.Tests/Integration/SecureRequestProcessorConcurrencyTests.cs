
using System.Collections.Concurrent;
using SecureRequest;
using SecureRequest.Abstractions;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using SecureRequest.Models;

namespace SecureRequest.Tests.Integration;

public sealed class SecureRequestProcessorConcurrencyTests
{
    private static readonly byte[] TestKey =
        Enumerable.Range(0, 32)
            .Select(value => (byte)value)
            .ToArray();

    private static SecureRequestOptions CreateOptions()
    {
        return new SecureRequestOptions
        {
            Keys =
            [
                new SecureRequestKey
                {
                    Id = "KEY_TEST",
                    Value = TestKey.ToArray()
                }
            ],
            IncludeKeyId = true,
            RequireReplayProtection = true,
            RequestLifetime = TimeSpan.FromMinutes(5),
            AllowedClockSkew = TimeSpan.FromSeconds(30)
        };
    }

    [Fact]
    public async Task DecryptAsync_WithConcurrentRequestsAndSharedStore_ShouldAllowOnlyOneSuccess()
    {
        // Arrange
        const int concurrentRequests = 100;

        var sharedStore = new TestReplayProtectionStore();
        var options = CreateOptions();

        var encryptionProcessor = new SecureRequestProcessor(options);

        var processors = Enumerable
            .Range(0, concurrentRequests)
            .Select(_ => new SecureRequestProcessor(
                options,
                replayStore: sharedStore))
            .ToArray();

        var encrypted = await encryptionProcessor.EncryptAsync(
            new TestRequestData
            {
                Action = "GetUsers",
                UserId = 123
            });

        Assert.True(encrypted.IsSuccess);
        Assert.NotNull(encrypted.Data);

        var startSignal = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        var tasks = processors.Select(async processor =>
        {
            await startSignal.Task;

            return await processor.DecryptAsync<TestRequestData>(
                encrypted.Data!);
        }).ToArray();

        startSignal.SetResult();

        var results = await Task.WhenAll(tasks);

        // Assert
        var successfulResults = results
            .Where(result => result.IsSuccess)
            .ToArray();

        var replayResults = results
            .Where(result =>
                result.ErrorCode == SecureRequestErrorCode.ReplayDetected)
            .ToArray();

        var unexpectedResults = results
            .Where(result =>
                !result.IsSuccess &&
                result.ErrorCode != SecureRequestErrorCode.ReplayDetected)
            .ToArray();

        Assert.Single(successfulResults);

        Assert.Equal(
            concurrentRequests - 1,
            replayResults.Length);

        Assert.Empty(unexpectedResults);

        var successfulData = Assert.IsType<TestRequestData>(
            successfulResults[0].Data);

        Assert.Equal(123, successfulData.UserId);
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

            var now = DateTimeOffset.UtcNow;

            foreach (var entry in _requests)
            {
                if (entry.Value <= now)
                    _requests.TryRemove(entry.Key, out _);
            }

            return ValueTask.FromResult(
                _requests.TryAdd(requestId, expiresAt));
        }
    }
}
