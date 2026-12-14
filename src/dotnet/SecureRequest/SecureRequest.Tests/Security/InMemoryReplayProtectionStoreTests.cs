
using SecureRequest.Security;

namespace SecureRequest.Tests.Security;

public sealed class InMemoryReplayProtectionStoreTests
{
    [Fact]
    public async Task TryConsumeAsync_WithSameRequestIdConcurrently_ShouldAllowOnlyOneConsumption()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();
        var requestId = Guid.NewGuid();
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        const int concurrentRequests = 100;

        // Act
        var tasks = Enumerable
            .Range(0, concurrentRequests)
            .Select(_ => store.TryConsumeAsync(requestId, expiresAt).AsTask());

        var results = await Task.WhenAll(tasks);

        // Assert
        Assert.Single(results, result => result);
        Assert.Equal(
            concurrentRequests - 1,
            results.Count(result => !result));
    }

    [Fact]
    public async Task TryConsumeAsync_WithDifferentRequestIdsConcurrently_ShouldAllowAllConsumptions()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        const int concurrentRequests = 100;

        var requestIds = Enumerable
            .Range(0, concurrentRequests)
            .Select(_ => Guid.NewGuid())
            .ToArray();

        // Act
        var tasks = requestIds
            .Select(requestId =>
                store.TryConsumeAsync(requestId, expiresAt).AsTask());

        var results = await Task.WhenAll(tasks);

        // Assert
        Assert.Equal(concurrentRequests, results.Length);
        Assert.All(results, Assert.True);
    }

    [Fact]
    public async Task TryConsumeAsync_WithExpiredEntry_ShouldAllowRequestIdToBeConsumedAgain()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();
        var requestId = Guid.NewGuid();

        var firstExpiration = DateTimeOffset.UtcNow.AddMilliseconds(100);

        // Act
        var firstResult = await store.TryConsumeAsync(
            requestId,
            firstExpiration);

        await Task.Delay(250);

        var secondResult = await store.TryConsumeAsync(
            requestId,
            DateTimeOffset.UtcNow.AddMinutes(5));

        // Assert
        Assert.True(firstResult);
        Assert.True(secondResult);
    }

    [Fact]
    public async Task TryConsumeAsync_WithExpiredEntry_ShouldPreserveUnexpiredEntries()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();

        var expiredRequestId = Guid.NewGuid();
        var validRequestId = Guid.NewGuid();

        var expiredAt = DateTimeOffset.UtcNow.AddMilliseconds(100);
        var validUntil = DateTimeOffset.UtcNow.AddMinutes(5);

        // Act
        var expiredResult = await store.TryConsumeAsync(
            expiredRequestId,
            expiredAt);

        var validResult = await store.TryConsumeAsync(
            validRequestId,
            validUntil);

        await Task.Delay(250);

        // Trigger expiration cleanup.
        var triggerResult = await store.TryConsumeAsync(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddMinutes(5));

        var expiredRequestReuse = await store.TryConsumeAsync(
            expiredRequestId,
            DateTimeOffset.UtcNow.AddMinutes(5));

        var validRequestReuse = await store.TryConsumeAsync(
            validRequestId,
            DateTimeOffset.UtcNow.AddMinutes(5));

        // Assert
        Assert.True(expiredResult);
        Assert.True(validResult);
        Assert.True(triggerResult);
        Assert.True(expiredRequestReuse);
        Assert.False(validRequestReuse);
    }

    [Fact]
    public async Task TryConsumeAsync_WithExpirationOrderDifferentFromInsertionOrder_ShouldRemoveCorrectEntries()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();

        var longExpirationRequestId = Guid.NewGuid();
        var shortExpirationRequestId = Guid.NewGuid();

        var longExpiration = DateTimeOffset.UtcNow.AddMinutes(5);
        var shortExpiration = DateTimeOffset.UtcNow.AddMilliseconds(100);

        // Act
        var longExpirationResult = await store.TryConsumeAsync(
            longExpirationRequestId,
            longExpiration);

        var shortExpirationResult = await store.TryConsumeAsync(
            shortExpirationRequestId,
            shortExpiration);

        await Task.Delay(250);

        // Trigger expiration cleanup.
        var triggerResult = await store.TryConsumeAsync(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddMinutes(5));

        var shortExpirationReuse = await store.TryConsumeAsync(
            shortExpirationRequestId,
            DateTimeOffset.UtcNow.AddMinutes(5));

        var longExpirationReuse = await store.TryConsumeAsync(
            longExpirationRequestId,
            DateTimeOffset.UtcNow.AddMinutes(5));

        // Assert
        Assert.True(longExpirationResult);
        Assert.True(shortExpirationResult);
        Assert.True(triggerResult);
        Assert.True(shortExpirationReuse);
        Assert.False(longExpirationReuse);
    }

    [Fact]
    public async Task TryConsumeAsync_WithMultipleExpiredEntries_ShouldRemoveAllExpiredEntries()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();

        const int expiredEntryCount = 20;

        var expiredRequestIds = Enumerable
            .Range(0, expiredEntryCount)
            .Select(_ => Guid.NewGuid())
            .ToArray();

        var expiration = DateTimeOffset.UtcNow.AddMilliseconds(100);

        // Act
        var initialResults = await Task.WhenAll(
            expiredRequestIds.Select(requestId =>
                store.TryConsumeAsync(requestId, expiration).AsTask()));

        await Task.Delay(250);

        // Trigger expiration cleanup.
        var triggerResult = await store.TryConsumeAsync(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddMinutes(5));

        var reuseResults = await Task.WhenAll(
            expiredRequestIds.Select(requestId =>
                store.TryConsumeAsync(
                    requestId,
                    DateTimeOffset.UtcNow.AddMinutes(5)).AsTask()));

        // Assert
        Assert.All(initialResults, Assert.True);
        Assert.True(triggerResult);
        Assert.All(reuseResults, Assert.True);
    }

    [Fact]
    public async Task TryConsumeAsync_WithCanceledToken_ShouldThrowOperationCanceledException()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();

        using var cancellationTokenSource = new CancellationTokenSource();

        cancellationTokenSource.Cancel();

        // Act
        var action = async () =>
            await store.TryConsumeAsync(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow.AddMinutes(5),
                cancellationTokenSource.Token);

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(action);
    }

    [Fact]
    public async Task TryConsumeAsync_WhenCanceled_ShouldNotConsumeRequestId()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();
        var requestId = Guid.NewGuid();
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);

        using var cancellationTokenSource = new CancellationTokenSource();

        cancellationTokenSource.Cancel();

        // Act
        var action = async () =>
            await store.TryConsumeAsync(
                requestId,
                expiresAt,
                cancellationTokenSource.Token);

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(action);

        // The canceled operation must not register the request identifier.
        var subsequentResult = await store.TryConsumeAsync(
            requestId,
            expiresAt);

        Assert.True(subsequentResult);
    }

    [Fact]
    public async Task TryConsumeAsync_WithEmptyRequestId_ShouldThrowArgumentException()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();

        // Act
        var action = async () =>
            await store.TryConsumeAsync(
                Guid.Empty,
                DateTimeOffset.UtcNow.AddMinutes(5));

        // Assert
        await Assert.ThrowsAnyAsync<ArgumentException>(action);
    }

    [Fact]
    public async Task TryConsumeAsync_WithExpiredExpirationDate_ShouldReturnFalse()
    {
        // Arrange
        var store = new InMemoryReplayProtectionStore();

        // Act
        var result = await store.TryConsumeAsync(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddSeconds(-1));

        // Assert
        Assert.False(result);
    }
}
