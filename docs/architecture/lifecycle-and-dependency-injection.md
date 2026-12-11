# SecureRequest — Lifecycle and Dependency Injection

## 1. Overview

This document describes the lifecycle requirements and Dependency Injection recommendations for applications using the SecureRequest .NET implementation.

The main component is `SecureRequestProcessor`, which handles request encryption, decryption, validation, and replay protection.

Its lifecycle directly affects the behavior of the replay protection mechanism, especially when the default in-memory implementation is used.

## 2. SecureRequestProcessor Lifecycle

`SecureRequestProcessor` is designed to be reused across multiple operations.

The processor stores its configuration, algorithm implementation, and replay protection store in instance fields.

When replay protection is enabled and no external store is supplied, the processor automatically creates an `InMemoryReplayProtectionStore`.

Consequently, the processor's lifetime also determines the lifetime of this automatically created replay store.

## 3. In-Memory Replay Protection

The default replay protection implementation stores consumed request identifiers in memory.

Its guarantees are limited to the lifetime and scope of its own instance.

- Requests processed by the same store instance share replay protection state.
- Different store instances do not share consumed identifiers.
- Different application processes do not share consumed identifiers.
- Restarting the application removes the in-memory records.

The implementation provides atomic consumption within its own process and instance.

It is suitable for applications running as a single process when process-local replay protection is sufficient.

## 4. Dependency Injection Registration

For applications using the default in-memory replay store, register `SecureRequestProcessor` as a Singleton.

Example:

```csharp
var options = new SecureRequestOptions
{
    Keys =
    [
        new SecureRequestKey
        {
            Id = "KEY_2026_01",
            Value = keyBytes
        }
    ],

    RequireReplayProtection = true
};

builder.Services.AddSingleton(
    new SecureRequestProcessor(options));
```

Inject the processor into application services:

```csharp
public sealed class RequestService(
    SecureRequestProcessor processor)
{
    public async Task ProcessAsync(
        string envelope,
        CancellationToken cancellationToken)
    {
        var result = await processor.DecryptAsync<MyRequest>(
            envelope,
            cancellationToken);

        if (!result.IsSuccess)
        {
            // Handle the processing failure.
            return;
        }

        var request = result.Data;

        // Continue application processing.
    }
}
```

The example illustrates the registration and injection pattern. Adapt the payload type and error handling to the application.

## 5. Why Singleton?

A Singleton processor maintains one shared instance of its automatically created in-memory replay store.

This allows all requests handled by that processor instance to share the same replay protection state.

Using Transient or Scoped registration creates multiple processor instances. Each instance can create its own independent in-memory replay store.

As a result, the same request identifier might be accepted by different processor instances.

For the default in-memory implementation, Singleton registration is therefore recommended.

## 6. Distributed Applications

A Singleton processor does not provide distributed replay protection.

In applications with multiple processes, containers, or server instances, each process has its own memory.

For these environments, provide an external implementation of `IReplayProtectionStore` backed by shared infrastructure.

Supported architectural options include:

- Redis.
- SQL Server with an appropriate uniqueness constraint.
- Another storage system providing atomic consumption.

Example:

```csharp
builder.Services.AddSingleton<IReplayProtectionStore>(
    distributedReplayStore);

builder.Services.AddSingleton(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<
        SecureRequestOptions>();

    var replayStore = serviceProvider.GetRequiredService<
        IReplayProtectionStore>();

    return new SecureRequestProcessor(
        options,
        replayStore: replayStore);
});
```

The `distributedReplayStore` instance in this example represents an implementation configured by the application.

All application instances must use the same logical replay protection storage.

## 7. External Store Lifecycle

When an external `IReplayProtectionStore` is supplied, its lifecycle must be compatible with the processor lifecycle.

If the processor is registered as Singleton, its dependencies must also be safe to use for the lifetime of that Singleton.

In particular:

- Avoid injecting a Scoped dependency directly into a Singleton processor.
- Prefer a thread-safe shared store implementation.
- Ensure the store supports concurrent consumption attempts.
- Ensure the store is shared by all application instances when distributed protection is required.

A distributed store must provide atomic consumption across all participating instances.

## 8. Custom Algorithm Lifecycle

A custom `ISecureRequestAlgorithm` can also be supplied to the processor.

When the processor is reused concurrently, the algorithm implementation must support concurrent calls.

Implementations must follow the buffer ownership and immutability requirements defined by `ISecureRequestAlgorithm`.

If the custom algorithm uses disposable resources, its lifecycle must be managed consistently with the processor's lifecycle.

## 9. Configuration and Key Rotation

The processor receives its configuration through `SecureRequestOptions`.

The configured options and key collection should not be modified while the processor is processing requests.

For key rotation, prepare the new configuration and processor instance according to the application's deployment strategy.

Do not mutate key material concurrently with encryption or decryption operations.

The application remains responsible for securely loading, storing, and rotating cryptographic keys.

## 10. Disabling Replay Protection

Replay protection can be disabled through:

```csharp
var options = new SecureRequestOptions
{
    RequireReplayProtection = false
};
```

When disabled, the processor does not require a replay store and does not prevent an otherwise valid envelope from being processed repeatedly.

This setting should only be used when the application has explicitly evaluated the consequences and has suitable alternative controls.

## 11. Lifecycle Recommendations

| Environment | Processor lifecycle | Replay store |
|---|---|---|
| Single-process application | Singleton | Automatic in-memory |
| ASP.NET Core, single instance | Singleton | Automatic in-memory |
| Multiple application instances | Singleton per process | Shared distributed store |
| Containerized deployment with multiple replicas | Singleton per container | Shared distributed store |
| Application with replay protection disabled | Based on application architecture | Not required |

## 12. Security Considerations

- Singleton registration does not replace distributed replay protection.
- In-memory records are lost when the process terminates.
- Independent processor instances do not share automatic replay state.
- External stores must guarantee atomic consumption.
- Cryptographic keys must be protected independently of Dependency Injection.
- HTTPS remains mandatory.
- Replay protection does not replace authentication, authorization, or business-level idempotency.

## 13. Summary

`SecureRequestProcessor` is intended to be reused.

For applications using the default in-memory replay protection, Singleton registration is recommended to maintain shared replay state within the process.

Distributed applications must provide a shared `IReplayProtectionStore` implementation to ensure replay protection across all application instances.