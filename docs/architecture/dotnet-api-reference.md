# SecureRequest .NET — API Reference

## 1. Overview

This document describes the public API and the main implementation components of the SecureRequest .NET library.

The library provides a centralized processor for encrypting and decrypting application requests.

The same processor can be used by applications on either side of a communication.

The implementation targets .NET 10.

The main API components are:

- `SecureRequestProcessor`
- `SecureRequestOptions`
- `SecureRequestKey`
- `SecureRequestPayload<TData>`
- `SecureRequestResult<T>`
- `SecureRequestEnvelope`
- `ISecureRequestAlgorithm`
- `IReplayProtectionStore`

The API reference distinguishes between public contracts and supporting implementation components.

## 2. SecureRequestProcessor

`SecureRequestProcessor` is the central component responsible for request encryption and decryption.

**Namespace:** `SecureRequest`

**Visibility:** `public sealed`

It coordinates:

- Payload serialization.
- Request encryption.
- Envelope generation.
- Envelope parsing.
- Key selection.
- Request decryption.
- Payload validation.
- Timestamp and expiration validation.
- Replay protection.

The same processor can be reused by client and server applications.

### Constructor

```csharp
public SecureRequestProcessor(
    SecureRequestOptions options,
    ISecureRequestAlgorithm? customAlgorithm = null,
    IReplayProtectionStore? replayStore = null)
```

| Parameter | Description |
|---|---|
| `options` | Required processor configuration. |
| `customAlgorithm` | Custom cryptographic algorithm implementation. Required when the configured algorithm is `Custom`. |
| `replayStore` | Optional replay protection storage implementation. |

When replay protection is enabled and no store is supplied, the processor automatically creates an `InMemoryReplayProtectionStore`.

When replay protection is disabled, no automatic store is created.

The processor creates an independent configuration snapshot during initialization. This includes copies of the configured key material.

Changes made to the original options object or its key arrays after construction do not modify the processor's internal configuration.

The processor should be reused rather than instantiated independently for every operation when its replay protection state must be shared.

### EncryptAsync

```csharp
public async ValueTask<SecureRequestResult<string>> EncryptAsync<TData>(
    TData data,
    object? meta = null,
    CancellationToken cancellationToken = default)
```

Encrypts application data and generates a Base64-encoded SecureRequest envelope.

The optional `meta` parameter allows additional metadata to be included in the payload.

Metadata is serialized as JSON and must not be treated as proof of client identity or authorization.

The processor selects exactly one active encryption key for the current request timestamp.

If there is not exactly one active key, the operation returns `InvalidConfiguration`.

Expected serialization and cryptographic failures are returned through `SecureRequestResult<string>`.

Cancellation is propagated through `OperationCanceledException`.

### DecryptAsync

```csharp
public async ValueTask<SecureRequestResult<TData>> DecryptAsync<TData>(
    string encodedEnvelope,
    CancellationToken cancellationToken = default)
```

Parses, validates, authenticates, and decrypts an encoded envelope.

The operation performs:

1. Envelope decoding and structural validation.
2. Envelope version validation.
3. Component validation.
4. Decryption key selection.
5. Cryptographic authentication and decryption.
6. Payload deserialization and validation.
7. Payload version and key identifier validation.
8. Timestamp, expiration, and key validity checks.
9. Atomic request identifier consumption when replay protection is enabled.

The request identifier is consumed before `DecryptAsync` returns a successful result.

The application must perform its own authentication and authorization checks after successful processing and before executing the protected operation.

Replay storage failures propagate to the caller and are not converted into `SecureRequestResult` failures.

Cancellation is propagated through `OperationCanceledException`.

## 3. SecureRequestOptions

**Namespace:** `SecureRequest.Configuration`

`SecureRequestOptions` defines the behavior of a processor instance.

| Property | Type | Default |
|---|---|---|
| `Algorithm` | `SecureRequestAlgorithmType` | `Aes256Gcm` |
| `EnvelopeFormat` | `EnvelopeFormatType` | `NamedComponents` |
| `EnvelopeAuthentication` | `EnvelopeAuthenticationType` | `Aad` |
| `Keys` | `List<SecureRequestKey>` | Empty collection |
| `RequestLifetime` | `TimeSpan` | 5 minutes |
| `AllowedClockSkew` | `TimeSpan` | 30 seconds |
| `RequireReplayProtection` | `bool` | `true` |
| `IncludeKeyId` | `bool` | `true` |

The configuration should be prepared before constructing the processor.

The processor takes an independent snapshot of the options and key material during initialization.

The configured keys must have unique identifiers and nonempty cryptographic material.

When multiple keys are configured, `IncludeKeyId` must be enabled. The external identifier allows the processor to select the correct key without attempting decryption with every configured key.

When only one key is configured, the external key identifier may be omitted.

The algorithm is selected locally. Its identifier is not transmitted in the envelope or payload.

The current implementation supports `Algorithm` and `Aad` authentication modes. Other enum values are not currently accepted by the processor.

## 4. SecureRequestKey

**Namespace:** `SecureRequest.Configuration`

`SecureRequestKey` represents a cryptographic key available to the processor.

| Property | Type | Description |
|---|---|---|
| `Id` | `string` | Unique key identifier. |
| `Value` | `byte[]` | Cryptographic key material. |
| `ValidFrom` | `DateTimeOffset?` | Optional beginning of the key validity period. |
| `ValidUntil` | `DateTimeOffset?` | Optional end of the key validity period. |

The `Id` and `Value` properties are required during initialization.

Key identifiers must contain only ASCII letters, digits, periods, underscores, or hyphens.

Key material must be protected and must not be exposed in logs or transmitted through the envelope.

### IsValidAt

```csharp
public bool IsValidAt(DateTimeOffset timestamp)
```

Determines whether the key is valid at the specified timestamp according to its configured validity limits.

The validity boundaries are inclusive:

- The key is valid at exactly `ValidFrom`.
- The key is valid at exactly `ValidUntil`.
- A missing boundary does not impose a restriction on that side.

## 5. SecureRequestPayload<TData>

`SecureRequestPayload<TData>` represents the logical request payload serialized before encryption.

| Property | Type | Description |
|---|---|---|
| `Version` | `int` | Payload schema version. |
| `RequestId` | `Guid` | Unique request identifier. |
| `KeyId` | `string` | Identifier of the key associated with the request. |
| `CreatedAt` | `long` | Creation timestamp in Unix seconds. |
| `Data` | `TData` | Application data. |
| `Meta` | `JsonElement?` | Optional additional metadata. |

The payload version is independent of the envelope format version.

The `RequestId` is used for replay protection and request correlation.

The `KeyId` identifies the key associated with the request and must match the selected key after decryption.

Metadata is application-provided information and must not be treated as proof of identity or authorization.

## 6. SecureRequestResult<T>

**Namespace:** `SecureRequest.Models`

`SecureRequestResult<T>` represents the result of a SecureRequest operation.

| Property | Type | Description |
|---|---|---|
| `IsSuccess` | `bool` | Indicates whether the operation succeeded. |
| `Data` | `T?` | Operation result when successful. |
| `ErrorCode` | `SecureRequestErrorCode` | Error identifier. |
| `ErrorMessage` | `string?` | Optional safe error description. |

The properties have private initialization and cannot be modified by consumers after construction.

### Factory methods

Creates a successful result:

```csharp
public static SecureRequestResult<T> Success(T data)
```

A successful result contains the supplied data and sets `ErrorCode` to `SecureRequestErrorCode.None`.

Creates a failed result:

```csharp
public static SecureRequestResult<T> Failure(
    SecureRequestErrorCode errorCode,
    string? errorMessage = null)
```

A failure cannot use `SecureRequestErrorCode.None`. Attempting to do so throws `ArgumentException`.

Consumers should check `IsSuccess` before accessing the returned data.

Error codes are intended for programmatic handling. Error messages are complementary information and must not expose secret keys, plaintext payloads, or other sensitive cryptographic details.

### Usage example

```csharp
var result = await processor.DecryptAsync<MyRequest>(encodedEnvelope);

if (!result.IsSuccess)
{
    Console.WriteLine(
        $"Error: {result.ErrorCode} - {result.ErrorMessage}");

    return;
}

var request = result.Data;

// Perform application authorization before executing the operation.
```

## 7. SecureRequestEnvelope

`SecureRequestEnvelope` represents the parsed envelope structure.

The envelope contains:

- Format version.
- Optional key identifier.
- Named binary components.

The initial envelope format uses `SR1` and named components such as:

- `ct`: ciphertext.
- `iv`: nonce.
- `tag`: authentication tag.

The component collection is represented as a dictionary of names and binary values.

Component order has no semantic meaning.

Unknown, duplicated, missing, or unexpected components are rejected according to the configured algorithm and envelope validation rules.

## 8. ISecureRequestAlgorithm

**Namespace:** `SecureRequest.Abstractions`

`ISecureRequestAlgorithm` defines the contract for cryptographic algorithm implementations.

```csharp
public interface ISecureRequestAlgorithm
{
    IReadOnlyCollection<string> ComponentNames { get; }

    ValueTask<IReadOnlyDictionary<string, byte[]>> EncryptAsync(
        ReadOnlyMemory<byte> plaintext,
        ReadOnlyMemory<byte> key,
        ReadOnlyMemory<byte> associatedData,
        CancellationToken cancellationToken = default);

    ValueTask<byte[]> DecryptAsync(
        IReadOnlyDictionary<string, byte[]> components,
        ReadOnlyMemory<byte> key,
        ReadOnlyMemory<byte> associatedData,
        CancellationToken cancellationToken = default);
}
```

### ComponentNames

Returns the component names produced and consumed by the algorithm.

These names must remain stable for the implementation.

The processor creates a snapshot of the component names during initialization.

Names must be nonempty, unique, and contain only ASCII letters, digits, periods, underscores, or hyphens.

### EncryptAsync

Receives:

- Plaintext.
- Key material.
- Associated authenticated data.
- Cancellation token.

Returns the encrypted components as a dictionary of names and binary values.

### DecryptAsync

Receives:

- Encrypted components.
- Key material.
- Associated authenticated data.
- Cancellation token.

Returns the decrypted plaintext.

### Implementation requirements

Implementations must:

- Support concurrent calls when used by a shared processor.
- Avoid modifying or retaining input buffers.
- Avoid modifying output buffers after returning them.
- Return independent output buffers.
- Respect cancellation tokens.
- Validate the components required by their algorithm.

The processor provides isolated input buffers and copies returned component data and plaintext to protect its internal state.

Implementations must follow the buffer ownership and concurrency contract documented for the interface.

A custom algorithm must be supplied through the processor constructor when `SecureRequestAlgorithmType.Custom` is selected.

## 9. IReplayProtectionStore

**Namespace:** `SecureRequest.Abstractions`

`IReplayProtectionStore` defines the contract for atomic request identifier consumption.

```csharp
public interface IReplayProtectionStore
{
    ValueTask<bool> TryConsumeAsync(
        Guid requestId,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
}
```

The method must atomically register a request identifier if it has not already been consumed.

Returns:

- `true` when the identifier is successfully consumed.
- `false` when the identifier has already been consumed.

Implementations must guarantee atomic behavior under concurrent calls.

For distributed applications, the implementation must provide atomicity across all participating application instances.

Storage failures must not be interpreted as successful consumption.

The processor propagates storage exceptions to the caller.

## 10. InMemoryReplayProtectionStore

`InMemoryReplayProtectionStore` provides an in-memory implementation of `IReplayProtectionStore`.

Characteristics:

- Thread-safe consumption within one instance.
- Atomic duplicate detection.
- Expired entry cleanup.
- No persistence between application restarts.
- No state sharing between instances or processes.

The processor automatically creates this implementation when replay protection is enabled and no external store is supplied.

It is suitable for single-process applications where process-local replay protection is sufficient.

For distributed deployments, use a shared external implementation.

The processor should be registered as a singleton when relying on its automatically created in-memory store. Creating multiple processors with independent in-memory stores creates independent replay protection states.

## 11. Supporting implementation components

The following components describe important implementation responsibilities. Their public visibility and namespaces should be checked against their source declarations before being treated as stable public API.

### SecureRequestJson

Responsible for JSON serialization and deserialization used by the implementation.

The initial .NET serializer configuration uses:

- Camel-case property naming.
- Case-sensitive property matching.
- Null-value preservation.
- No indentation.
- UTF-8 encoding before encryption.

### EnvelopeSerializer

Responsible for serializing and deserializing SecureRequest envelopes.

The initial representation follows this structure:

```text
SR1|KEY_ID|ct=BASE64URL|iv=BASE64URL|tag=BASE64URL
```

The complete UTF-8 envelope is encoded using standard Base64 for transport.

Binary components use Base64URL encoding without padding.

Component order has no semantic meaning.

The serializer validates the envelope version, component names, key identifier, duplicate components, and encoded values.

### EnvelopeAuthenticationData

Responsible for generating canonical associated authenticated data.

The generated data binds the envelope format version, external key identifier, and component names.

String values are encoded using UTF-8 with unsigned 32-bit big-endian length prefixes.

Component names are sorted before encoding to ensure deterministic output.

The exact canonical field sequence must follow the protocol specification and shared test vectors.

### Aes256GcmAlgorithm

Provides the AES-256-GCM implementation of `ISecureRequestAlgorithm`.

Characteristics:

| Parameter | Value |
|---|---|
| Key size | 32 bytes |
| Nonce size | 12 bytes |
| Authentication tag size | 16 bytes |
| Ciphertext component | `ct` |
| Nonce component | `iv` |
| Authentication component | `tag` |

The implementation generates a random nonce for encryption.

Nonce uniqueness under the same key is a critical AES-GCM security requirement.

## 12. Enums

The following enum values describe the current .NET configuration and error model.

### SecureRequestAlgorithmType

| Value | Description |
|---|---|
| `Custom` | Custom algorithm implementation. |
| `Aes256Gcm` | AES-256-GCM. |

### EnvelopeFormatType

| Value | Description |
|---|---|
| `NamedComponents` | Envelope using named binary components. |

### EnvelopeAuthenticationType

| Value | Description |
|---|---|
| `Algorithm` | Authentication provided by the cryptographic algorithm. |
| `Aad` | Authentication using associated authenticated data. |
| `Hmac` | HMAC authentication mode identifier; not accepted by the current processor implementation. |
| `Custom` | Custom authentication mode identifier; not accepted by the current processor implementation. |

The existence of an enum value does not by itself guarantee that its corresponding processing strategy is implemented or available.

The current processor accepts only `Algorithm` and `Aad` for both built-in and custom algorithm selections.

### SecureRequestErrorCode

| Value | Numeric value | Description |
|---|---:|---|
| `None` | 0 | No error. |
| `InvalidEnvelope` | 1 | Invalid envelope structure or encoding. |
| `UnsupportedVersion` | 2 | Unsupported envelope or payload version. |
| `UnknownKey` | 3 | Key identifier not found or key not valid for the message. |
| `InvalidKey` | 4 | Invalid cryptographic key. |
| `DecryptionFailed` | 5 | Decryption operation failed. |
| `InvalidPayload` | 6 | Invalid payload structure or content. |
| `InvalidTimestamp` | 7 | Invalid request timestamp or timestamp outside the allowed future tolerance. |
| `RequestExpired` | 8 | Request is outside its allowed lifetime. |
| `ReplayDetected` | 9 | Request identifier has already been consumed. |
| `UnsupportedAlgorithm` | 10 | Unsupported algorithm. |
| `InvalidConfiguration` | 11 | Invalid processor configuration for the operation. |
| `AuthenticationFailed` | 12 | Authentication or integrity validation failed. |
| `EncryptionFailed` | 13 | Encryption operation failed. |

Numeric values are part of the implementation contract and must not be renumbered or reused.

Not every error code is necessarily returned by the current processor implementation.

## 13. Lifecycle Recommendations

`SecureRequestProcessor` is designed to be reused.

Recommended registration for an application using the automatic in-memory replay store:

```csharp
builder.Services.AddSingleton(
    new SecureRequestProcessor(options));
```

For distributed applications, provide a shared `IReplayProtectionStore`.

Do not register independent processors with independent in-memory stores when replay protection must be shared across requests.

A singleton processor with an in-memory store shares replay state only within its own process.

A custom algorithm registered for reuse must support concurrent calls and comply with the `ISecureRequestAlgorithm` buffer ownership contract.

See [Lifecycle and Dependency Injection](lifecycle-and-dependency-injection.md) for details.

## 14. Related Documentation

- [Architecture Overview](overview.md)
- [Security Model](security-model.md)
- [Lifecycle and Dependency Injection](lifecycle-and-dependency-injection.md)
- [Getting Started — .NET](../getting-started/dotnet.md)
- [Protocol Specification v1](../protocol/specification-v1.md)
- [Error Codes](../protocol/error-codes.md)