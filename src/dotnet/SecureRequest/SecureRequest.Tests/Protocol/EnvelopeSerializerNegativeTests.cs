
using System.Text;
using SecureRequest.Envelopes;

namespace SecureRequest.Tests.Protocol;

public sealed class EnvelopeSerializerNegativeTests
{
    private static string EncodeTransport(string envelope)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(envelope));
    }

    [Fact]
    public void Deserialize_ShouldRejectInvalidTransportBase64()
    {
        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize("%%%invalid%%%"));
    }

    [Fact]
    public void Deserialize_ShouldRejectInvalidUtf8()
    {
        var invalidUtf8 = Convert.ToBase64String(
            [0x53, 0x52, 0x31, 0x7C, 0xC3, 0x28]);

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(invalidUtf8));
    }

    [Fact]
    public void Deserialize_ShouldRejectUnsupportedVersion()
    {
        var encoded = EncodeTransport(
            "SR2|TEST_KEY_01|ct=AQ");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(encoded));
    }

    [Fact]
    public void Deserialize_ShouldRejectDuplicateComponents()
    {
        var encoded = EncodeTransport(
            "SR1|TEST_KEY_01|ct=AQ|ct=Ag");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(encoded));
    }

    [Fact]
    public void Deserialize_ShouldRejectInvalidKeyIdentifier()
    {
        var encoded = EncodeTransport(
            "SR1|INVALID KEY|ct=AQ");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(encoded));
    }

    [Fact]
    public void Deserialize_ShouldRejectInvalidComponentIdentifier()
    {
        var encoded = EncodeTransport(
            "SR1|TEST_KEY_01|invalid/name=AQ");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(encoded));
    }

    [Fact]
    public void Deserialize_ShouldRejectInvalidBase64UrlCharacters()
    {
        var encoded = EncodeTransport(
            "SR1|TEST_KEY_01|ct=A+");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(encoded));
    }

    [Fact]
    public void Deserialize_ShouldRejectNonCanonicalBase64Url()
    {
        var encoded = EncodeTransport(
            "SR1|TEST_KEY_01|ct=AB");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(encoded));
    }

    [Fact]
    public void Deserialize_ShouldRejectEmptyComponentValue()
    {
        var encoded = EncodeTransport(
            "SR1|TEST_KEY_01|ct=");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(encoded));
    }

    [Fact]
    public void Deserialize_ShouldRejectEnvelopeWithoutComponents()
    {
        var encoded = EncodeTransport(
            "SR1|TEST_KEY_01");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(encoded));
    }

    [Fact]
    public void Deserialize_ShouldRejectMalformedComponent()
    {
        var encoded = EncodeTransport(
            "SR1|TEST_KEY_01|=AQ");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(encoded));
    }

    [Fact]
    public void Deserialize_ShouldRejectComponentWithMultipleSeparators()
    {
        var encoded = EncodeTransport(
            "SR1|TEST_KEY_01|ct=AQ=Ag");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(encoded));
    }
}
