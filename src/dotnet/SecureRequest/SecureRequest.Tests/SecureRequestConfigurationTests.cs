
using SecureRequest;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using Xunit;

namespace SecureRequest.Tests;

/// <summary>
/// Contains tests for SecureRequest configuration validation.
/// </summary>
public sealed class SecureRequestConfigurationTests
{
    [Fact]
    public void Constructor_ShouldRejectEmptyKeyCollection()
    {
        var options = CreateOptions();
        options.Keys.Clear();

        Assert.Throws<ArgumentException>(
            () => new SecureRequestProcessor(options));
    }

    [Fact]
    public void Constructor_ShouldRejectDuplicateKeyIdentifiers()
    {
        var options = CreateOptions();

        options.Keys.Add(new SecureRequestKey
        {
            Id = "TEST_KEY",
            Value = new byte[32]
        });

        Assert.Throws<ArgumentException>(
            () => new SecureRequestProcessor(options));
    }

    [Fact]
    public void Constructor_ShouldRejectMultipleKeysWithoutKeyId()
    {
        var options = CreateOptions();
        options.IncludeKeyId = false;

        options.Keys.Add(new SecureRequestKey
        {
            Id = "SECOND_KEY",
            Value = new byte[32]
        });

        Assert.Throws<ArgumentException>(
            () => new SecureRequestProcessor(options));
    }

    [Fact]
    public void Constructor_ShouldRejectZeroRequestLifetime()
    {
        var options = CreateOptions();
        options.RequestLifetime = TimeSpan.Zero;

        Assert.Throws<ArgumentException>(
            () => new SecureRequestProcessor(options));
    }

    [Fact]
    public void Constructor_ShouldRejectNegativeClockSkew()
    {
        var options = CreateOptions();
        options.AllowedClockSkew = TimeSpan.FromSeconds(-1);

        Assert.Throws<ArgumentException>(
            () => new SecureRequestProcessor(options));
    }

    [Fact]
    public void Constructor_ShouldAcceptValidConfiguration()
    {
        var options = CreateOptions();

        var processor = new SecureRequestProcessor(options);

        Assert.NotNull(processor);
    }


    [Fact]
    public async Task Constructor_ShouldPreserveOriginalKeyMaterial()
    {
        var options = CreateOptions();
        var referenceOptions = CreateOptions();

        var processor = new SecureRequestProcessor(options);
        var referenceProcessor = new SecureRequestProcessor(referenceOptions);

        // Modify the original key material after processor construction.
        Array.Fill(options.Keys[0].Value, (byte)2);

        var encrypted = await processor.EncryptAsync(new
        {
            Id = 1,
            Name = "Key isolation test"
        });

        Assert.True(encrypted.IsSuccess);

        // The independent processor must still decrypt using the original key.
        var decrypted = await referenceProcessor.DecryptAsync<object>(
            encrypted.Data!);

        Assert.True(decrypted.IsSuccess);
    }

    [Fact]
    public async Task Constructor_ShouldPreserveOriginalAuthenticationConfiguration()
    {
        var options = CreateOptions();
        var referenceOptions = CreateOptions();

        var processor = new SecureRequestProcessor(options);
        var referenceProcessor = new SecureRequestProcessor(referenceOptions);

        // Change the original authentication configuration.
        options.EnvelopeAuthentication =
            EnvelopeAuthenticationType.Algorithm;

        var encrypted = await processor.EncryptAsync(new
        {
            Id = 1,
            Name = "Authentication configuration test"
        });

        Assert.True(encrypted.IsSuccess);

        // The reference processor still uses AAD.
        var decrypted = await referenceProcessor.DecryptAsync<object>(
            encrypted.Data!);

        Assert.True(decrypted.IsSuccess);
    }

    private static SecureRequestOptions CreateOptions()
    {
        return new SecureRequestOptions
        {
            Algorithm = SecureRequestAlgorithmType.Aes256Gcm,
            EnvelopeFormat = EnvelopeFormatType.NamedComponents,
            EnvelopeAuthentication = EnvelopeAuthenticationType.Aad,
            IncludeKeyId = true,
            RequireReplayProtection = false,
            Keys =
            [
                new SecureRequestKey
                {
                    Id = "TEST_KEY",
                    Value = Enumerable.Repeat((byte)1, 32).ToArray()
                }
            ]
        };
    }
}
