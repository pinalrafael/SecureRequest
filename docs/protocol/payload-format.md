# Payload Format

## 1. Overview

The SecureRequest payload defines the logical data structure exchanged between applications.

It is serialized as JSON, encoded as UTF-8, and encrypted before being included in the SecureRequest envelope.

The payload format is independent of the cryptographic algorithm and programming language.

All implementations must follow the same field definitions, serialization rules, and validation requirements.

## 2. JSON Structure

The initial payload version uses the following structure:

```json
{
  "version": 1,
  "requestId": "550e8400-e29b-41d4-a716-446655440000",
  "keyId": "KEY_2026_01",
  "createdAt": 1797000000,
  "data": {
    "action": "GetUsers"
  },
  "meta": {
    "platform": "Android",
    "device": "DeviceModel",
    "appVersion": "1.0.0"
  }
}
```

The example is illustrative. Applications must provide their own application data and metadata.

## 3. Fields

| Field | Type | Required | Description |
|---|---|---|---|
| `version` | Integer | Yes | Payload schema version. |
| `requestId` | UUID | Yes | Unique request identifier. |
| `keyId` | String | Yes | Identifier of the cryptographic key associated with the request. |
| `createdAt` | Integer | Yes | Request creation timestamp in Unix seconds. |
| `data` | JSON value | Yes | Application-specific data. |
| `meta` | JSON object or null | No | Optional application metadata. |

### 3.1. version

Identifies the payload schema version.

The initial version is `1`.

Payload versions are independent of envelope format versions.

An implementation must reject unsupported payload versions.

### 3.2. requestId

Identifies a unique request.

The identifier is represented as a UUID and is used for:

- Replay protection.
- Request correlation.
- Request tracking.

When replay protection is enabled, the identifier must be consumed atomically by the configured replay protection store.

Applications should generate a new identifier for each new logical request.

### 3.3. keyId

Identifies the cryptographic key associated with the request.

The value must correspond to the key selected for encryption and must match the key identifier expected during decryption.

The field is mandatory in the logical payload, even when the external `keyId` is omitted from the envelope.

The payload identifier must be validated against the externally selected key identifier when both are available.

The key identifier is not secret and must not be treated as authentication by itself.

### 3.4. createdAt

Indicates when the request was created.

The value is represented as an integer containing Unix time in seconds.

The receiver uses this value together with its configured request lifetime and allowed clock skew to validate the request timestamp.

The client does not control the server's configured request lifetime.

### 3.5. data

Contains the application-specific information being protected.

The field may contain any valid JSON value supported by the receiving application.

Examples include:

```json
{
  "action": "GetUsers"
}
```

```json
{
  "action": "UpdateUser",
  "userId": 123,
  "name": "Example"
}
```

The application is responsible for validating the structure, types, authorization, and business rules of this data.

### 3.6. meta

Contains optional metadata associated with the request.

Example:

```json
{
  "platform": "Android",
  "device": "DeviceModel",
  "appVersion": "1.0.0"
}
```

Metadata can be used for diagnostics, compatibility, telemetry, and request analysis.

It must be treated as untrusted application-provided information.

Metadata does not prove the identity, integrity, or legitimacy of the device or application.

## 4. Serialization

The payload is serialized as JSON and encoded using UTF-8 before encryption.

The initial .NET implementation uses the following JSON conventions:

- Camel-case property names.
- Case-sensitive property matching.
- Null values preserved.
- No indentation.

Implementations in other languages must produce JSON compatible with the logical payload contract.

JSON property ordering is not semantically significant unless a future protocol profile explicitly defines otherwise.

The JSON representation must preserve the meaning and types of the payload fields.

## 5. Validation Requirements

Before application data is accepted, the receiver must validate the payload.

At minimum, validation includes:

1. Valid JSON structure.
2. Supported payload version.
3. Valid non-empty request identifier.
4. Valid key identifier.
5. Valid request timestamp.
6. Presence of the required `data` field.
7. Consistency between the payload `keyId` and the selected external key identifier when available.
8. Replay protection when required by configuration.

Unsupported versions must not be silently interpreted as version 1.

Invalid or missing required fields must result in rejection.

Application-specific validation must occur after successful protocol validation.

## 6. Timestamp Validation

The `createdAt` field represents the request creation time in Unix seconds.

The receiver validates the timestamp using its local configuration:

- `RequestLifetime`
- `AllowedClockSkew`

The receiver is responsible for calculating the request expiration time.

The client does not provide an independent expiration value that overrides the receiver's configured lifetime.

A request outside the accepted time window must be rejected.

## 7. Replay Protection

The `requestId` field is the identifier used by the replay protection mechanism.

When replay protection is enabled:

- The identifier must be consumed atomically.
- A previously consumed identifier must be rejected.
- The storage expiration must be derived from the receiver's validation policy.
- Distributed deployments must use shared atomic storage.

Expiration alone does not prevent replay.

Replay protection also does not guarantee that the original sender wins a race against someone who captured the same valid request.

## 8. Payload and Envelope Versions

The payload version and envelope version are independent.

| Version | Purpose |
|---|---|
| Payload `version` | Identifies the JSON payload schema. |
| Envelope `SR1` | Identifies the external envelope representation. |

Changing the payload schema does not automatically require changing the envelope format.

Likewise, changing the envelope representation does not automatically change the logical payload schema.

Compatibility must be evaluated independently for both layers.

## 9. Security Considerations

- The payload must be encrypted before transport according to the selected cryptographic profile.
- The receiver must authenticate the protected data before using it.
- The `requestId` must not be reused for distinct logical requests.
- Metadata must not be treated as trusted identity information.
- The application must validate all business data.
- The receiver must enforce its own timestamp policy.
- HTTPS remains mandatory.

## 10. Related Documentation

- [Protocol Specification v1](specification-v1.md)
- [Envelope Format](envelope-format.md)
- [Encryption](encryption.md)
- [Key Management](key-management.md)
- [Replay Protection](replay-protection.md)
- [Security Model](../architecture/security-model.md)