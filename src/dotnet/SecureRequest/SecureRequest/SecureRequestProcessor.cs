
using System.Security.Cryptography;
using System.Text.Json;
using SecureRequest.Abstractions;
using SecureRequest.Algorithms;
using SecureRequest.Configuration;
using SecureRequest.Cryptography;
using SecureRequest.Enums;
using SecureRequest.Envelopes;
using SecureRequest.Models;
using SecureRequest.Security;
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
    private readonly IReadOnlyCollection<string> _componentNames;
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
    /// An optional replay protection storage implementation.
    /// When replay protection is enabled and no implementation is
    /// provided, an in-memory store is created automatically.
    /// </param>
    public SecureRequestProcessor(
        SecureRequestOptions options,
        ISecureRequestAlgorithm? customAlgorithm = null,
        IReplayProtectionStore? replayStore = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        ValidateOptions(options);

        _options = CreateOptionsSnapshot(options);

        ValidateOptions(_options);

        _algorithm = _options.Algorithm switch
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

        _componentNames = CreateComponentNamesSnapshot(_algorithm);

        _replayStore = _options.RequireReplayProtection
            ? replayStore ?? new InMemoryReplayProtectionStore()
            : replayStore;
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
        byte[]? plaintextBuffer = null;
        byte[]? keyBuffer = null;
        byte[]? associatedDataBuffer = null;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var now = DateTimeOffset.UtcNow;
            var createdAt = now.ToUnixTimeSeconds();

            var requestTimestamp = DateTimeOffset.FromUnixTimeSeconds(
                createdAt);

            SecureRequestKey key;

            try
            {
                key = SelectEncryptionKey(requestTimestamp);
            }
            catch (InvalidOperationException)
            {
                return Failure<string>(
                    SecureRequestErrorCode.InvalidConfiguration,
                    "Exactly one active encryption key is required.");
            }

            JsonElement? metadata;

            try
            {
                metadata = meta is null
                    ? null
                    : JsonSerializer.SerializeToElement(meta);
            }
            catch (JsonException)
            {
                return Failure<string>(
                    SecureRequestErrorCode.InvalidPayload,
                    "The application metadata could not be serialized.");
            }
            catch (NotSupportedException)
            {
                return Failure<string>(
                    SecureRequestErrorCode.InvalidPayload,
                    "The application metadata type is not supported.");
            }

            var payload = new SecureRequestPayload<TData>
            {
                Version = PayloadVersion,
                RequestId = Guid.NewGuid(),
                KeyId = key.Id,
                CreatedAt = createdAt,
                Data = data,
                Meta = metadata
            };

            try
            {
                plaintextBuffer = SecureRequestJson.Serialize(payload);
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

            var externalKeyId = _options.IncludeKeyId
                ? key.Id
                : null;

            associatedDataBuffer = CreateAssociatedData(externalKeyId);
            keyBuffer = key.Value.ToArray();

            var generatedComponents = await _algorithm.EncryptAsync(
                plaintextBuffer,
                keyBuffer,
                associatedDataBuffer,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            IReadOnlyDictionary<string, byte[]> components;

            try
            {
                components = CopyAndValidateComponents(
                    generatedComponents);
            }
            catch (FormatException)
            {
                return Failure<string>(
                    SecureRequestErrorCode.EncryptionFailed,
                    "The algorithm returned invalid components.");
            }

            var envelope = new SecureRequestEnvelope
            {
                FormatVersion = FormatVersion,
                KeyId = externalKeyId,
                Components = components
            };

            string encodedEnvelope;

            try
            {
                encodedEnvelope = EnvelopeSerializer.Serialize(envelope);
            }
            catch (FormatException)
            {
                return Failure<string>(
                    SecureRequestErrorCode.EncryptionFailed,
                    "The encrypted envelope could not be serialized.");
            }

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
        finally
        {
            if (keyBuffer is not null)
                CryptographicOperations.ZeroMemory(keyBuffer);

            if (plaintextBuffer is not null)
                CryptographicOperations.ZeroMemory(plaintextBuffer);

            if (associatedDataBuffer is not null)
                CryptographicOperations.ZeroMemory(associatedDataBuffer);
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
    /// Replay storage failures propagate to the caller and are not
    /// converted into invalid request results.
    /// </remarks>
    public async ValueTask<SecureRequestResult<TData>> DecryptAsync<TData>(
        string encodedEnvelope,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(encodedEnvelope))
        {
            return Failure<TData>(
                SecureRequestErrorCode.InvalidEnvelope,
                "The request envelope is empty.");
        }

        SecureRequestEnvelope envelope;

        try
        {
            envelope = EnvelopeSerializer.Deserialize(encodedEnvelope);
        }
        catch (FormatException)
        {
            return Failure<TData>(
                SecureRequestErrorCode.InvalidEnvelope,
                "The request envelope is invalid.");
        }

        if (!string.Equals(
                envelope.FormatVersion,
                FormatVersion,
                StringComparison.Ordinal))
        {
            return Failure<TData>(
                SecureRequestErrorCode.UnsupportedVersion,
                "The envelope version is not supported.");
        }

        // Enforce the external key identifier policy before key selection.
        if (_options.IncludeKeyId && string.IsNullOrEmpty(envelope.KeyId))
        {
            return Failure<TData>(
                SecureRequestErrorCode.InvalidEnvelope,
                "The envelope key identifier is required.");
        }

        if (!_options.IncludeKeyId && envelope.KeyId is not null)
        {
            return Failure<TData>(
                SecureRequestErrorCode.InvalidEnvelope,
                "The envelope must not contain an external key identifier.");
        }

        IReadOnlyDictionary<string, byte[]> components;

        try
        {
            components = CopyAndValidateComponents(
                envelope.Components);
        }
        catch (FormatException)
        {
            return Failure<TData>(
                SecureRequestErrorCode.InvalidEnvelope,
                "The request components are invalid.");
        }

        SecureRequestKey key;

        try
        {
            key = SelectDecryptionKey(envelope.KeyId);
        }
        catch (KeyNotFoundException)
        {
            return Failure<TData>(
                SecureRequestErrorCode.UnknownKey,
                "The requested encryption key was not found.");
        }

        byte[] associatedDataBuffer = CreateAssociatedData(
            envelope.KeyId);

        byte[] keyBuffer = key.Value.ToArray();

        byte[]? decryptedPlaintext = null;
        byte[]? plaintextBuffer = null;

        SecureRequestPayload<TData>? payload;

        try
        {
            try
            {
                decryptedPlaintext = await _algorithm.DecryptAsync(
                    components,
                    keyBuffer,
                    associatedDataBuffer,
                    cancellationToken);
            }
            catch (CryptographicException)
            {
                return Failure<TData>(
                    SecureRequestErrorCode.AuthenticationFailed,
                    "The request authentication failed.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (decryptedPlaintext is null)
            {
                return Failure<TData>(
                    SecureRequestErrorCode.AuthenticationFailed,
                    "The algorithm returned invalid plaintext.");
            }

            // Isolate the plaintext from the algorithm's returned buffer.
            plaintextBuffer = decryptedPlaintext.ToArray();

            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                payload = SecureRequestJson
                    .Deserialize<SecureRequestPayload<TData>>(
                        plaintextBuffer);
            }
            catch (JsonException)
            {
                return Failure<TData>(
                    SecureRequestErrorCode.InvalidPayload,
                    "The request payload is invalid.");
            }
            catch (NotSupportedException)
            {
                return Failure<TData>(
                    SecureRequestErrorCode.InvalidPayload,
                    "The request payload type is not supported.");
            }
        }
        finally
        {
            if (decryptedPlaintext is not null)
                CryptographicOperations.ZeroMemory(decryptedPlaintext);

            if (plaintextBuffer is not null)
                CryptographicOperations.ZeroMemory(plaintextBuffer);

            CryptographicOperations.ZeroMemory(keyBuffer);
            CryptographicOperations.ZeroMemory(associatedDataBuffer);
        }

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

        // Replay storage is deliberately outside cryptographic and
        // serialization exception handling. Infrastructure failures
        // must propagate to the application.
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

    /// <summary>
    /// Creates an independent snapshot of the supplied configuration,
    /// including copies of all cryptographic key material.
    /// </summary>
    private static SecureRequestOptions CreateOptionsSnapshot(
        SecureRequestOptions options)
    {
        return new SecureRequestOptions
        {
            Algorithm = options.Algorithm,
            EnvelopeFormat = options.EnvelopeFormat,
            EnvelopeAuthentication = options.EnvelopeAuthentication,

            Keys = options.Keys
                .Select(key => new SecureRequestKey
                {
                    Id = key.Id,
                    Value = key.Value.ToArray(),
                    ValidFrom = key.ValidFrom,
                    ValidUntil = key.ValidUntil
                })
                .ToList(),

            RequestLifetime = options.RequestLifetime,
            AllowedClockSkew = options.AllowedClockSkew,
            RequireReplayProtection = options.RequireReplayProtection,
            IncludeKeyId = options.IncludeKeyId
        };
    }

    /// <summary>
    /// Creates an immutable snapshot of the algorithm component names.
    /// </summary>
    private static IReadOnlyCollection<string> CreateComponentNamesSnapshot(
        ISecureRequestAlgorithm algorithm)
    {
        var names = algorithm.ComponentNames;

        if (names is null)
        {
            throw new ArgumentException(
                "The algorithm component definition is invalid.");
        }

        var snapshot = names.ToArray();

        if (snapshot.Length == 0 ||
            snapshot.Any(string.IsNullOrWhiteSpace) ||
            snapshot.Distinct(StringComparer.Ordinal).Count() != snapshot.Length ||
            snapshot.Any(name => name.Any(character =>
                !(char.IsAsciiLetterOrDigit(character) ||
                  character == '.' ||
                  character == '_' ||
                  character == '-'))))
        {
            throw new ArgumentException(
                "The algorithm component definition is invalid.");
        }

        return Array.AsReadOnly(snapshot);
    }

    /// <summary>
    /// Creates independent copies of the supplied components
    /// and validates their names and values.
    /// </summary>
    private IReadOnlyDictionary<string, byte[]> CopyAndValidateComponents(
        IReadOnlyDictionary<string, byte[]>? components)
    {
        if (components is null)
        {
            throw new FormatException(
                "The algorithm components are missing.");
        }

        var expectedNames = new HashSet<string>(
            _componentNames,
            StringComparer.Ordinal);

        if (components.Count != expectedNames.Count)
        {
            throw new FormatException(
                "The algorithm components are invalid.");
        }

        var copiedComponents = new Dictionary<string, byte[]>(
            StringComparer.Ordinal);

        try
        {
            foreach (var component in components)
            {
                if (component.Key is null ||
                    component.Value is null ||
                    !expectedNames.Contains(component.Key) ||
                    !copiedComponents.TryAdd(
                        component.Key,
                        component.Value.ToArray()))
                {
                    throw new FormatException(
                        "The algorithm components are invalid.");
                }
            }

            if (copiedComponents.Count != expectedNames.Count ||
                expectedNames.Any(name => !copiedComponents.ContainsKey(name)))
            {
                throw new FormatException(
                    "The algorithm components are invalid.");
            }

            return copiedComponents;
        }
        catch
        {
            foreach (var value in copiedComponents.Values)
                CryptographicOperations.ZeroMemory(value);

            throw;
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
    /// Creates the associated data using the configured authentication mode.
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
            _componentNames);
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

        if (options.Algorithm == SecureRequestAlgorithmType.Aes256Gcm &&
            options.Keys.Any(key => key.Value.Length != 32))
        {
            throw new ArgumentException(
                "AES-256-GCM requires all configured keys to contain exactly 32 bytes.",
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
