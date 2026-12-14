
using SecureRequest.Security;

namespace SecureRequest.Tests.Security;

public sealed class InMemoryReplayProtectionStoreLoadTests
{
    [Fact]
    public async Task TryConsumeAsync_With1000DifferentIdsConcurrently_ShouldAcceptAll()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();

        const int requestCount = 1_000;

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        var requestIds = Enumerable
            .Range(0, requestCount)
            .Select(_ => Guid.NewGuid())
            .ToArray();

        // Act
        var tasks = requestIds.Select(requestId =>
            store.TryConsumeAsync(requestId, expiresAt).AsTask());

        var results = await Task.WhenAll(tasks);

        // Assert
        Assert.Equal(requestCount, results.Length);
        Assert.All(results, Assert.True);
    }

    [Fact]
    public async Task TryConsumeAsync_With1000ConcurrentAttemptsForSameId_ShouldAcceptOnlyOne()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();

        const int attemptCount = 1_000;

        var requestId = Guid.NewGuid();
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        // Act
        var tasks = Enumerable
            .Range(0, attemptCount)
            .Select(_ => Task.Run(async () =>
                await store.TryConsumeAsync(requestId, expiresAt)));

        var results = await Task.WhenAll(tasks);

        // Assert
        Assert.Single(results, result => result);

        Assert.Equal(
            attemptCount - 1,
            results.Count(result => !result));
    }

    [Fact]
    public async Task TryConsumeAsync_With10000SequentialIds_ShouldAcceptAll()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();

        const int requestCount = 10_000;

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        // Act
        var results = new List<bool>(requestCount);

        for (var index = 0; index < requestCount; index++)
        {
            var result = await store.TryConsumeAsync(
                Guid.NewGuid(),
                expiresAt);

            results.Add(result);
        }

        // Assert
        Assert.Equal(requestCount, results.Count);
        Assert.All(results, Assert.True);
    }

    [Fact]
    public async Task TryConsumeAsync_AfterCleanup_ShouldKeepUnexpiredEntriesBlocked()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();

        var expiredRequestId = Guid.NewGuid();
        var validRequestId = Guid.NewGuid();

        var expiredAt = DateTimeOffset.UtcNow.AddMilliseconds(100);
        var validUntil = DateTimeOffset.UtcNow.AddMinutes(5);

        // Act
        var expiredFirstResult = await store.TryConsumeAsync(
            expiredRequestId,
            expiredAt);

        var validFirstResult = await store.TryConsumeAsync(
            validRequestId,
            validUntil);

        await Task.Delay(250);

        var newRequestResult = await store.TryConsumeAsync(
            Guid.NewGuid(),
            validUntil);

        var expiredSecondResult = await store.TryConsumeAsync(
            expiredRequestId,
            validUntil);

        var validSecondResult = await store.TryConsumeAsync(
            validRequestId,
            validUntil);

        // Assert
        Assert.True(expiredFirstResult);
        Assert.True(validFirstResult);

        Assert.True(newRequestResult);
        Assert.True(expiredSecondResult);

        Assert.False(validSecondResult);
    }
}
