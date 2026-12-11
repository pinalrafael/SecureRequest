
using System.Security.Cryptography;
using System.Text.Json;
using SecureRequest.Abstractions;
using SecureRequest.Algorithms;
using SecureRequest.Configuration;
using SecureRequest.Cryptography;
using SecureRequest.Enums;
using SecureRequest.Envelopes;
using SecureRequest.Models;
using SecureRequest.Serialization;

namespace SecureRequest;

/// <summary>
/// Provides the main API for encrypting and decrypting SecureRequest messages.
/// </summary>
/// <remarks>
/// This class coordinates cryptographic operations, key selection,
/// envelope serialization, payload validation and replay protection.
///
/// The cryptographic algorithm and authentication mechanism are selected
/// exclusively through local configuration.
///
/// The client and server must use compatible protocol configurations.
/// </remarks>
public sealed class SecureRequestProcessor
{
    private readonly SecureRequestOptions _options;
    private readonly ISecureRequestAlgorithm _algorithm;
    private readonly IReplayProtectionStore? _replayStore;

    private const string FormatVersion = "SR1";
    private const int PayloadVersion = 1;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="SecureRequestProcessor"/> class.
    /// </summary>
    /// <param name="options">The SecureRequest configuration.</param>
    /// <param name="customAlgorithm">
    /// A custom cryptographic algorithm implementation.
    /// Required when the configured algorithm type is Custom.
    /// </param>
    /// <param name="replayStore">
    /// The replay protection storage implementation.
    /// Required when replay protection is enabled.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// The configuration is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The configuration is invalid or required dependencies are missing.
    /// </exception>
    public SecureRequestProcessor(
        SecureRequestOptions options,
        ISecureRequestAlgorithm? customAlgorithm = null,
        IReplayProtectionStore? replayStore = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        ValidateOptions(options);

        if (options.RequireReplayProtection && replayStore is null)
        {
            throw new ArgumentException(
                "A replay protection store is required.",
                nameof(replayStore));
        }

        _algorithm = options.Algorithm switch
        {
            SecureRequestAlgorithmType.Aes256Gcm =>
                new Aes256GcmAlgorithm(),

            SecureRequestAlgorithmType.Custom when customAlgorithm is not null =>
                customAlgorithm,

            SecureRequestAlgorithmType.Custom =>
                throw new ArgumentException(
                    "A custom algorithm implementation is required.",
                    nameof(customAlgorithm)),

            _ => throw new ArgumentException(
                "Unsupported cryptographic algorithm.",
                nameof(options))
        };

        _options = options;
        _replayStore = replayStore;

        ValidateAlgorithmComponents();
    }

    /// <summary>
    /// Encrypts application data into a SecureRequest envelope.
    /// </summary>
    /// <typeparam name="TData">The application data type.</typeparam>
    /// <param name="data">The application data to encrypt.</param>
    /// <param name="meta">Optional client-supplied metadata.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>
    /// A result containing the Base64-encoded encrypted envelope.
    /// </returns>
    public async ValueTask<SecureRequestResult<string>> EncryptAsync<TData>(
        TData data,
        object? meta = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var now = DateTimeOffset.UtcNow;
            var key = SelectEncryptionKey(now);

            var requestId = Guid.NewGuid();
            var createdAt = now.ToUnixTimeSeconds();

            JsonElement? metadata = meta is null
                ? null
                : JsonSerializer.SerializeToElement(meta);

            var payload = new SecureRequestPayload<TData>
            {
                Version = PayloadVersion,
                RequestId = requestId,
                KeyId = key.Id,
                CreatedAt = createdAt,
                Data = data,
                Meta = metadata
            };

            var plaintext = SecureRequestJson.Serialize(payload);

            var externalKeyId = _options.IncludeKeyId
                ? key.Id
                : null;

            var associatedData = CreateAssociatedData(externalKeyId);

            var components = await _algorithm.EncryptAsync(
                plaintext,
                key.Value,
                associatedData,
                cancellationToken);

            ValidateComponents(components);

            var envelope = new SecureRequestEnvelope
            {
                FormatVersion = FormatVersion,
                KeyId = externalKeyId,
                Components = components
            };

            var encodedEnvelope = EnvelopeSerializer.Serialize(envelope);

            return SecureRequestResult<string>.Success(encodedEnvelope);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (CryptographicException)
        {
            return Failure<string>(
                SecureRequestErrorCode.EncryptionFailed,
                "The encryption operation failed.");
        }
        catch (JsonException)
        {
            return Failure<string>(
                SecureRequestErrorCode.InvalidPayload,
                "The application data could not be serialized.");
        }
        catch (NotSupportedException)
        {
            return Failure<string>(
                SecureRequestErrorCode.InvalidPayload,
                "The application data type is not supported.");
        }
        catch (ArgumentException)
        {
            return Failure<string>(
                SecureRequestErrorCode.InvalidConfiguration,
                "The encryption configuration is invalid.");
        }
        catch (InvalidOperationException)
        {
            return Failure<string>(
                SecureRequestErrorCode.InvalidConfiguration,
                "The encryption configuration is invalid.");
        }
    }

    /// <summary>
    /// Decrypts and validates a SecureRequest envelope.
    /// </summary>
    /// <typeparam name="TData">The expected application data type.</typeparam>
    /// <param name="encodedEnvelope">The Base64-encoded envelope.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>
    /// A result containing the decrypted application data.
    /// </returns>
    /// <remarks>
    /// When replay protection is enabled, the request identifier is
    /// atomically consumed before the operation returns successfully.
    ///
    /// The caller must perform the application operation only after
    /// receiving a successful result.
    ///
    /// Storage failures are allowed to propagate so that infrastructure
    /// failures are not mistaken for invalid messages.
    /// </remarks>
    public async ValueTask<SecureRequestResult<TData>> DecryptAsync<TData>(
        string encodedEnvelope,
        CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(encodedEnvelope))
            {
                return Failure<TData>(
                    SecureRequestErrorCode.InvalidEnvelope,
                    "The request envelope is empty.");
            }

            var envelope = EnvelopeSerializer.Deserialize(encodedEnvelope);

            if (!string.Equals(
                    envelope.FormatVersion,
                    FormatVersion,
                    StringComparison.Ordinal))
            {
                return Failure<TData>(
                    SecureRequestErrorCode.UnsupportedVersion,
                    "The envelope version is not supported.");
            }

            ValidateComponents(envelope.Components);

            var key = SelectDecryptionKey(envelope.KeyId);

            var associatedData = CreateAssociatedData(envelope.KeyId);

            var plaintext = await _algorithm.DecryptAsync(
                envelope.Components,
                key.Value,
                associatedData,
                cancellationToken);

            var payload = SecureRequestJson
                .Deserialize<SecureRequestPayload<TData>>(plaintext);

            if (payload is null ||
                payload.RequestId == Guid.Empty ||
                string.IsNullOrWhiteSpace(payload.KeyId))
            {
                return Failure<TData>(
                    SecureRequestErrorCode.InvalidPayload,
                    "The request payload is invalid.");
            }

            if (payload.Version != PayloadVersion)
            {
                return Failure<TData>(
                    SecureRequestErrorCode.UnsupportedVersion,
                    "The payload version is not supported.");
            }

            if (!string.Equals(
                    payload.KeyId,
                    key.Id,
                    StringComparison.Ordinal))
            {
                return Failure<TData>(
                    SecureRequestErrorCode.AuthenticationFailed,
                    "The request authentication failed.");
            }

            DateTimeOffset createdAt;

            try
            {
                createdAt = DateTimeOffset.FromUnixTimeSeconds(
                    payload.CreatedAt);
            }
            catch (ArgumentOutOfRangeException)
            {
                return Failure<TData>(
                    SecureRequestErrorCode.InvalidTimestamp,
                    "The request timestamp is invalid.");
            }

            var now = DateTimeOffset.UtcNow;

            if (createdAt > now &&
                createdAt - now > _options.AllowedClockSkew)
            {
                return Failure<TData>(
                    SecureRequestErrorCode.InvalidTimestamp,
                    "The request timestamp is in the future.");
            }

            DateTimeOffset expiresAt;

            try
            {
                expiresAt = createdAt
                    .Add(_options.RequestLifetime)
                    .Add(_options.AllowedClockSkew);
            }
            catch (ArgumentOutOfRangeException)
            {
                return Failure<TData>(
                    SecureRequestErrorCode.InvalidTimestamp,
                    "The request expiration timestamp is outside the supported range.");
            }

            if (now >= expiresAt)
            {
                return Failure<TData>(
                    SecureRequestErrorCode.RequestExpired,
                    "The request has expired.");
            }

            if (!key.IsValidAt(createdAt))
            {
                return Failure<TData>(
                    SecureRequestErrorCode.UnknownKey,
                    "The selected key is not valid for this request.");
            }

            if (_options.RequireReplayProtection)
            {
                var consumed = await _replayStore!.TryConsumeAsync(
                    payload.RequestId,
                    expiresAt,
                    cancellationToken);

                if (!consumed)
                {
                    return Failure<TData>(
                        SecureRequestErrorCode.ReplayDetected,
                        "The request has already been processed.");
                }
            }

            return SecureRequestResult<TData>.Success(payload.Data);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (KeyNotFoundException)
        {
            return Failure<TData>(
                SecureRequestErrorCode.UnknownKey,
                "The requested encryption key was not found.");
        }
        catch (FormatException)
        {
            return Failure<TData>(
                SecureRequestErrorCode.InvalidEnvelope,
                "The request envelope is invalid.");
        }
        catch (JsonException)
        {
            return Failure<TData>(
                SecureRequestErrorCode.InvalidPayload,
                "The request payload is invalid.");
        }
        catch (CryptographicException)
        {
            return Failure<TData>(
                SecureRequestErrorCode.AuthenticationFailed,
                "The request authentication failed.");
        }
        catch (ArgumentException)
        {
            return Failure<TData>(
                SecureRequestErrorCode.InvalidEnvelope,
                "The request envelope is invalid.");
        }
    }

    /// <summary>
    /// Selects the single active key for encryption.
    /// </summary>
    private SecureRequestKey SelectEncryptionKey(DateTimeOffset now)
    {
        var activeKeys = _options.Keys
            .Where(key => key.IsValidAt(now))
            .ToArray();

        if (activeKeys.Length != 1)
        {
            throw new InvalidOperationException(
                "Exactly one active encryption key is required.");
        }

        return activeKeys[0];
    }

    /// <summary>
    /// Selects a decryption key using the external key identifier.
    /// </summary>
    private SecureRequestKey SelectDecryptionKey(string? externalKeyId)
    {
        if (string.IsNullOrEmpty(externalKeyId))
        {
            if (_options.Keys.Count != 1)
            {
                throw new KeyNotFoundException(
                    "An external key identifier is required.");
            }

            return _options.Keys[0];
        }

        return _options.Keys.FirstOrDefault(
            key => string.Equals(
                key.Id,
                externalKeyId,
                StringComparison.Ordinal))
            ?? throw new KeyNotFoundException(
                "The requested key was not found.");
    }

    /// <summary>
    /// Creates the associated data used by the configured authentication mode.
    /// </summary>
    private byte[] CreateAssociatedData(string? externalKeyId)
    {
        if (_options.EnvelopeAuthentication ==
            EnvelopeAuthenticationType.Algorithm)
        {
            return [];
        }

        return EnvelopeAuthenticationData.Create(
            FormatVersion,
            externalKeyId,
            _algorithm.ComponentNames);
    }

    /// <summary>
    /// Validates the component names returned by the algorithm or parsed
    /// from the envelope.
    /// </summary>
    private void ValidateComponents(
        IReadOnlyDictionary<string, byte[]>? components)
    {
        if (components is null)
        {
            throw new CryptographicException(
                "The algorithm components are missing.");
        }

        var expected = _algorithm.ComponentNames
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        var actual = components.Keys
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        if (!expected.SequenceEqual(actual, StringComparer.Ordinal) ||
            components.Any(component =>
                component.Key is null ||
                component.Value is null))
        {
            throw new CryptographicException(
                "The algorithm components are invalid.");
        }
    }

    /// <summary>
    /// Validates the configured algorithm component definitions.
    /// </summary>
    private void ValidateAlgorithmComponents()
    {
        var names = _algorithm.ComponentNames;

        if (names is null ||
            names.Count == 0 ||
            names.Any(string.IsNullOrWhiteSpace) ||
            names.Distinct(StringComparer.Ordinal).Count() != names.Count ||
            names.Any(name => name.Any(character =>
                !(char.IsAsciiLetterOrDigit(character) ||
                  character == '.' ||
                  character == '_' ||
                  character == '-'))))
        {
            throw new ArgumentException(
                "The algorithm component definition is invalid.");
        }
    }

    /// <summary>
    /// Validates the processor configuration.
    /// </summary>
    private static void ValidateOptions(SecureRequestOptions options)
    {
        if (!Enum.IsDefined(options.Algorithm))
        {
            throw new ArgumentException(
                "The configured algorithm is invalid.",
                nameof(options));
        }

        if (!Enum.IsDefined(options.EnvelopeFormat) ||
            options.EnvelopeFormat != EnvelopeFormatType.NamedComponents)
        {
            throw new ArgumentException(
                "The configured envelope format is not supported.",
                nameof(options));
        }

        if (!Enum.IsDefined(options.EnvelopeAuthentication))
        {
            throw new ArgumentException(
                "The configured envelope authentication mode is invalid.",
                nameof(options));
        }

        if (options.Keys is null || options.Keys.Count == 0)
        {
            throw new ArgumentException(
                "At least one key is required.",
                nameof(options));
        }

        if (options.Keys.Any(key =>
                key is null ||
                string.IsNullOrWhiteSpace(key.Id) ||
                key.Value is null ||
                key.Value.Length == 0))
        {
            throw new ArgumentException(
                "The key configuration is invalid.",
                nameof(options));
        }

        if (options.Keys
            .Select(key => key.Id)
            .Distinct(StringComparer.Ordinal)
            .Count() != options.Keys.Count)
        {
            throw new ArgumentException(
                "Key identifiers must be unique.",
                nameof(options));
        }

        if (options.Keys.Any(key =>
                key.Id.Any(character =>
                    !(char.IsAsciiLetterOrDigit(character) ||
                      character == '.' ||
                      character == '_' ||
                      character == '-'))))
        {
            throw new ArgumentException(
                "A key identifier is invalid.",
                nameof(options));
        }

        if (options.Keys.Any(key =>
                key.ValidFrom.HasValue &&
                key.ValidUntil.HasValue &&
                key.ValidFrom.Value >= key.ValidUntil.Value))
        {
            throw new ArgumentException(
                "A key validity interval is invalid.",
                nameof(options));
        }

        if (options.Keys.Count > 1 && !options.IncludeKeyId)
        {
            throw new ArgumentException(
                "An external key identifier is required when multiple keys are configured.",
                nameof(options));
        }

        if (options.RequestLifetime <= TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Request lifetime must be positive.",
                nameof(options));
        }

        if (options.AllowedClockSkew < TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Clock skew cannot be negative.",
                nameof(options));
        }

        if (options.Algorithm == SecureRequestAlgorithmType.Aes256Gcm &&
            options.EnvelopeAuthentication != EnvelopeAuthenticationType.Algorithm &&
            options.EnvelopeAuthentication != EnvelopeAuthenticationType.Aad)
        {
            throw new ArgumentException(
                "The configured authentication mode is not supported by AES-GCM.",
                nameof(options));
        }

        if (options.Algorithm == SecureRequestAlgorithmType.Custom &&
            options.EnvelopeAuthentication != EnvelopeAuthenticationType.Algorithm &&
            options.EnvelopeAuthentication != EnvelopeAuthenticationType.Aad)
        {
            throw new ArgumentException(
                "The configured authentication mode is not supported by this implementation.",
                nameof(options));
        }
    }

    /// <summary>
    /// Creates a failed operation result.
    /// </summary>
    private static SecureRequestResult<T> Failure<T>(
        SecureRequestErrorCode code,
        string message)
    {
        return SecureRequestResult<T>.Failure(code, message);
    }
}
