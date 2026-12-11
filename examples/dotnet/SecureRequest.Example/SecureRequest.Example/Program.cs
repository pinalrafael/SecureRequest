
using SecureRequest;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using SecureRequest.Models;
using SecureRequest.Security;

// Demonstration key only.
// Never hardcode production encryption keys in source code.
var key = Convert.FromHexString(
    "00112233445566778899AABBCCDDEEFF" +
    "00112233445566778899AABBCCDDEEFF");

var options = new SecureRequestOptions
{
    Algorithm = SecureRequestAlgorithmType.Aes256Gcm,
    EnvelopeFormat = EnvelopeFormatType.NamedComponents,
    EnvelopeAuthentication = EnvelopeAuthenticationType.Aad,

    IncludeKeyId = true,
    RequireReplayProtection = true,

    RequestLifetime = TimeSpan.FromMinutes(5),
    AllowedClockSkew = TimeSpan.FromSeconds(30),

    Keys =
    [
        new SecureRequestKey
        {
            Id = "EXAMPLE_KEY_01",
            Value = key
        }
    ]
};

// In-memory replay protection for demonstration purposes.
var replayStore = new InMemoryReplayProtectionStore();

// The same processor API is used for encryption and decryption.
var processor = new SecureRequestProcessor(
    options,
    replayStore: replayStore);

// Example application data.
var request = new ExampleRequest
{
    Action = "GetUsers",
    IncludeInactive = false,
    Page = 1,
    PageSize = 20
};

var metadata = new
{
    Platform = "DotNet",
    Application = "SecureRequest.Example",
    ApplicationVersion = "1.0.0"
};

Console.WriteLine("=== SecureRequest Example ===");
Console.WriteLine();

// 1. Encrypt the request.
Console.WriteLine("Encrypting request...");

var encryptionResult = await processor.EncryptAsync(
    request,
    metadata);

if (!encryptionResult.IsSuccess)
{
    Console.WriteLine(
        $"Encryption failed: {encryptionResult.ErrorCode} - " +
        encryptionResult.ErrorMessage);

    return;
}

var envelope = encryptionResult.Data!;

Console.WriteLine("Encryption successful.");
Console.WriteLine();
Console.WriteLine("Encoded envelope:");
Console.WriteLine(envelope);
Console.WriteLine();

// 2. Decrypt the request.
Console.WriteLine("Decrypting request...");

var decryptionResult =
    await processor.DecryptAsync<ExampleRequest>(envelope);

if (!decryptionResult.IsSuccess)
{
    Console.WriteLine(
        $"Decryption failed: {decryptionResult.ErrorCode} - " +
        decryptionResult.ErrorMessage);

    return;
}

var decryptedRequest = decryptionResult.Data!;

Console.WriteLine("Decryption successful.");
Console.WriteLine();
Console.WriteLine("Recovered application data:");
Console.WriteLine($"Action: {decryptedRequest.Action}");
Console.WriteLine($"Include inactive: {decryptedRequest.IncludeInactive}");
Console.WriteLine($"Page: {decryptedRequest.Page}");
Console.WriteLine($"Page size: {decryptedRequest.PageSize}");
Console.WriteLine();

// 3. Demonstrate replay protection.
Console.WriteLine("Testing replay protection...");

var replayResult =
    await processor.DecryptAsync<ExampleRequest>(envelope);

if (!replayResult.IsSuccess)
{
    Console.WriteLine(
        $"Replay rejected: {replayResult.ErrorCode}");
}
else
{
    Console.WriteLine("Unexpected: replay was accepted.");
}

Console.WriteLine();
Console.WriteLine("Example completed.");

public sealed class ExampleRequest
{
    public string Action { get; set; } = string.Empty;

    public bool IncludeInactive { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}
