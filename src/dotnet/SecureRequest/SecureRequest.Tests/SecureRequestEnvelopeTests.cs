
using System.Text;
using SecureRequest;
using SecureRequest.Configuration;
using SecureRequest.Enums;
using SecureRequest.Models;

namespace SecureRequest.Tests;

/// <summary>
/// Contains tests for SecureRequest envelope validation.
/// </summary>
public sealed class SecureRequestEnvelopeTests
{
    [Fact]
    public async Task DecryptAsync_ShouldRejectModifiedCiphertext()
    {
        // Arrange
        var processor = new SecureRequestProcessor(CreateOptions());

        var encrypted = await processor.EncryptAsync(new TestData
        {
            Id = 789,
            Name = "Envelope integrity test"
        });

        Assert.True(encrypted.IsSuccess);

        var modifiedEnvelope = ModifyCiphertext(encrypted.Data!);

        // Act
        var result = await processor.DecryptAsync<TestData>(
            modifiedEnvelope);

        // Assert
        Assert.False(result.IsSuccess);

        Assert.Equal(
            SecureRequestErrorCode.AuthenticationFailed,
            result.ErrorCode);
    }

    private static string ModifyCiphertext(string encodedEnvelope)
    {
        var envelopeBytes = Convert.FromBase64String(encodedEnvelope);
        var envelopeText = Encoding.UTF8.GetString(envelopeBytes);

        var components = envelopeText.Split('|');

        var ciphertextIndex = Array.FindIndex(
            components,
            component => component.StartsWith(
                "ct=",
                StringComparison.Ordinal));

        if (ciphertextIndex < 0)
            throw new InvalidOperationException(
                "Ciphertext component was not found.");

        var ciphertext = components[ciphertextIndex][3..];

        if (ciphertext.Length == 0)
            throw new InvalidOperationException(
                "Ciphertext component is empty.");

        var replacement = ciphertext[0] == 'A' ? 'B' : 'A';

        components[ciphertextIndex] =
            "ct=" + replacement + ciphertext[1..];

        var modifiedText = string.Join('|', components);

        return Convert.ToBase64String(
            Encoding.UTF8.GetBytes(modifiedText));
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

    private sealed class TestData
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
