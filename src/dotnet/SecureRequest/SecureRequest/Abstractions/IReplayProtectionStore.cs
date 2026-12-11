
namespace SecureRequest.Abstractions;

/// <summary>
/// Defines the contract for storing and atomically consuming request identifiers
/// to prevent replay attacks.
/// </summary>
/// <remarks>
/// Implementations must guarantee atomic consumption of request identifiers.
///
/// In distributed environments, the storage implementation must be shared
/// across all server instances.
///
/// An in-memory implementation is suitable only for single-process scenarios.
/// </remarks>
public interface IReplayProtectionStore
{
    /// <summary>
    /// Attempts to consume a request identifier.
    /// </summary>
    /// <param name="requestId">The unique identifier of the request.</param>
    /// <param name="expiresAt">
    /// The expiration date and time of the identifier.
    /// </param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>
    /// <see langword="true"/> if the identifier was successfully consumed;
    /// otherwise, <see langword="false"/> if it had already been consumed.
    /// </returns>
    ValueTask<bool> TryConsumeAsync(
        Guid requestId,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
}
