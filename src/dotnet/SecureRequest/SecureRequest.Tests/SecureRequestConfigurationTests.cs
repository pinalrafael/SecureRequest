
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
