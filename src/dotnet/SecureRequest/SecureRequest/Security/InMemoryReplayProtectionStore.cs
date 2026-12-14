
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
/// Expired entries are removed using a priority queue, avoiding a full
/// dictionary scan on every request.
///
/// This implementation is not shared between application instances
/// and must not be used as the sole replay protection mechanism
/// in distributed server environments.
/// </remarks>
public sealed class InMemoryReplayProtectionStore : IReplayProtectionStore
{
    private readonly Dictionary<Guid, DateTimeOffset> _requests = [];

    private readonly PriorityQueue<Guid, DateTimeOffset> _expirationQueue = new();

    private readonly Lock _lock = new();

    /// <inheritdoc />
    public ValueTask<bool> TryConsumeAsync(
        Guid requestId,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (requestId == Guid.Empty)
        {
            throw new ArgumentException(
                "The request identifier cannot be empty.",
                nameof(requestId));
        }

        lock (_lock)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var now = DateTimeOffset.UtcNow;

            RemoveExpiredEntries(now);

            if (expiresAt <= now)
                return ValueTask.FromResult(false);

            if (_requests.ContainsKey(requestId))
                return ValueTask.FromResult(false);

            _requests.Add(requestId, expiresAt);

            _expirationQueue.Enqueue(requestId, expiresAt);

            return ValueTask.FromResult(true);
        }
    }

    private void RemoveExpiredEntries(DateTimeOffset now)
    {
        while (_expirationQueue.TryPeek(
            out var requestId,
            out var expiration))
        {
            if (expiration > now)
                break;

            _expirationQueue.Dequeue();

            if (_requests.TryGetValue(
                requestId,
                out var currentExpiration) &&
                currentExpiration == expiration)
            {
                _requests.Remove(requestId);
            }
        }
    }
}
