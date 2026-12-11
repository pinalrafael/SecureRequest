
using SecureRequest.Abstractions;

namespace SecureRequest.Security;

/// <summary>
/// Provides an in-memory implementation of request replay protection.
/// </summary>
/// <remarks>
/// Request identifiers are stored with their expiration timestamps.
///
/// The implementation guarantees atomic consumption within the current
/// process, preventing concurrent requests from consuming the same identifier.
///
/// This implementation is not shared between application instances
/// and must not be used as the sole replay protection mechanism
/// in distributed server environments.
/// </remarks>
public sealed class InMemoryReplayProtectionStore : IReplayProtectionStore
{
    private readonly Dictionary<Guid, DateTimeOffset> _requests = [];
    private readonly Lock _lock = new();

    /// <inheritdoc />
    public ValueTask<bool> TryConsumeAsync(
        Guid requestId,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (requestId == Guid.Empty)
            throw new ArgumentException(
                "The request identifier cannot be empty.",
                nameof(requestId));

        var now = DateTimeOffset.UtcNow;

        if (expiresAt <= now)
            return ValueTask.FromResult(false);

        lock (_lock)
        {
            cancellationToken.ThrowIfCancellationRequested();

            RemoveExpiredEntries(now);

            if (_requests.ContainsKey(requestId))
                return ValueTask.FromResult(false);

            _requests.Add(requestId, expiresAt);

            return ValueTask.FromResult(true);
        }
    }

    private void RemoveExpiredEntries(DateTimeOffset now)
    {
        var expiredIds = _requests
            .Where(entry => entry.Value <= now)
            .Select(entry => entry.Key)
            .ToArray();

        foreach (var id in expiredIds)
            _requests.Remove(id);
    }
}
