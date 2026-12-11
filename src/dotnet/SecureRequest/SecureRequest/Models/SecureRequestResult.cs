
using SecureRequest.Enums;

namespace SecureRequest.Models;

/// <summary>
/// Represents the result of a SecureRequest operation.
/// </summary>
/// <typeparam name="T">
/// The type of data returned by the operation.
/// </typeparam>
/// <remarks>
/// Provides a consistent result structure for successful operations
/// and expected processing failures.
///
/// Sensitive cryptographic information and internal exception details
/// must not be exposed through the result.
/// </remarks>
public sealed class SecureRequestResult<T>
{
    /// <summary>
    /// Gets a value indicating whether the operation completed successfully.
    /// </summary>
    public bool IsSuccess { get; private init; }

    /// <summary>
    /// Gets the data returned by the operation.
    /// </summary>
    /// <remarks>
    /// This property is populated when the operation succeeds.
    /// </remarks>
    public T? Data { get; private init; }

    /// <summary>
    /// Gets the error code associated with the operation.
    /// </summary>
    /// <remarks>
    /// The value is <see cref="SecureRequestErrorCode.None"/>
    /// when the operation succeeds.
    /// </remarks>
    public SecureRequestErrorCode ErrorCode { get; private init; }

    /// <summary>
    /// Gets a safe, human-readable description of the error.
    /// </summary>
    /// <remarks>
    /// This message must not contain secret keys, plaintext payloads
    /// or other sensitive cryptographic information.
    /// </remarks>
    public string? ErrorMessage { get; private init; }

    /// <summary>
    /// Creates a successful operation result.
    /// </summary>
    /// <param name="data">The data returned by the operation.</param>
    /// <returns>A successful result containing the specified data.</returns>
    public static SecureRequestResult<T> Success(T data)
    {
        return new SecureRequestResult<T>
        {
            IsSuccess = true,
            Data = data,
            ErrorCode = SecureRequestErrorCode.None
        };
    }

    /// <summary>
    /// Creates a failed operation result.
    /// </summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="errorMessage">An optional safe error description.</param>
    /// <returns>A failed result containing the specified error information.</returns>
    public static SecureRequestResult<T> Failure(
        SecureRequestErrorCode errorCode,
        string? errorMessage = null)
    {
        if (errorCode == SecureRequestErrorCode.None)
            throw new ArgumentException(
                "A failure result must contain an error code.",
                nameof(errorCode));

        return new SecureRequestResult<T>
        {
            IsSuccess = false,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage
        };
    }
}
