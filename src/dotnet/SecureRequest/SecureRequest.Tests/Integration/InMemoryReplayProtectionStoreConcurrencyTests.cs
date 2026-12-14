
using SecureRequest.Security;

namespace SecureRequest.Tests.Integration;

public sealed class InMemoryReplayProtectionStoreConcurrencyTests
{
    [Fact]
    public async Task TryConsumeAsync_With100ConcurrentRequestsForSameId_ShouldAllowExactlyOne()
    {
        // Arrange
        const int concurrentAttempts = 100;

        var store = new InMemoryReplayProtectionStore();
        var requestId = Guid.NewGuid();
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        // Act
        var tasks = Enumerable
            .Range(0, concurrentAttempts)
            .Select(_ => Task.Run(async () =>
                await store.TryConsumeAsync(requestId, expiresAt)))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        // Assert
        Assert.Equal(concurrentAttempts, results.Length);

        Assert.Single(results, result => result);

        Assert.Equal(
            concurrentAttempts - 1,
            results.Count(result => !result));
    }

    [Fact]
    public async Task TryConsumeAsync_WithConcurrentDifferentIds_ShouldAllowAll()
    {
        // Arrange
        const int concurrentAttempts = 100;

        var store = new InMemoryReplayProtectionStore();
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        var requestIds = Enumerable
            .Range(0, concurrentAttempts)
            .Select(_ => Guid.NewGuid())
            .ToArray();

        // Act
        var tasks = requestIds
            .Select(requestId => Task.Run(async () =>
                await store.TryConsumeAsync(requestId, expiresAt)))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        // Assert
        Assert.Equal(concurrentAttempts, results.Length);
        Assert.All(results, Assert.True);
    }
}
