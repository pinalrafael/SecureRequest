
using SecureRequest.Envelopes;

namespace SecureRequest.Tests.Envelopes;

public class EnvelopeSerializerTests
{
    [Fact]
    public void Serialize_ValidEnvelope_ReturnsBase64()
    {
        var envelope = CreateEnvelope();

        var result = EnvelopeSerializer.Serialize(envelope);

        Assert.False(string.IsNullOrWhiteSpace(result));

        var decoded = Convert.FromBase64String(result);

        Assert.NotEmpty(decoded);
    }

    [Fact]
    public void Serialize_AndDeserialize_PreservesEnvelope()
    {
        var envelope = CreateEnvelope();

        var serialized = EnvelopeSerializer.Serialize(envelope);
        var result = EnvelopeSerializer.Deserialize(serialized);

        Assert.Equal(envelope.FormatVersion, result.FormatVersion);
        Assert.Equal(envelope.KeyId, result.KeyId);
        Assert.Equal(envelope.Components.Count, result.Components.Count);

        foreach (var component in envelope.Components)
        {
            Assert.True(result.Components.ContainsKey(component.Key));
            Assert.Equal(component.Value, result.Components[component.Key]);
        }
    }

    [Fact]
    public void Serialize_WithoutKeyId_AndDeserialize_PreservesNullKeyId()
    {
        var envelope = CreateEnvelope(keyId: null);

        var serialized = EnvelopeSerializer.Serialize(envelope);
        var result = EnvelopeSerializer.Deserialize(serialized);

        Assert.Null(result.KeyId);
    }

    [Fact]
    public void Serialize_ComponentsInDifferentOrders_ProducesSameOutput()
    {
        var first = new SecureRequestEnvelope
        {
            FormatVersion = "SR1",
            KeyId = "KEY_2026_01",
            Components = new Dictionary<string, byte[]>
            {
                ["tag"] = [1, 2, 3],
                ["ct"] = [4, 5, 6],
                ["iv"] = [7, 8, 9]
            }
        };

        var second = new SecureRequestEnvelope
        {
            FormatVersion = "SR1",
            KeyId = "KEY_2026_01",
            Components = new Dictionary<string, byte[]>
            {
                ["iv"] = [7, 8, 9],
                ["ct"] = [4, 5, 6],
                ["tag"] = [1, 2, 3]
            }
        };

        var firstResult = EnvelopeSerializer.Serialize(first);
        var secondResult = EnvelopeSerializer.Serialize(second);

        Assert.Equal(firstResult, secondResult);
    }

    [Fact]
    public void Deserialize_ValidBase64UrlComponents_DecodesCorrectly()
    {
        var envelope = CreateEnvelope();

        var serialized = EnvelopeSerializer.Serialize(envelope);
        var result = EnvelopeSerializer.Deserialize(serialized);

        Assert.Equal(
            new byte[] { 1, 2, 3, 4 },
            result.Components["ct"]);

        Assert.Equal(
            new byte[] { 5, 6, 7 },
            result.Components["iv"]);

        Assert.Equal(
            new byte[] { 8, 9, 10, 11 },
            result.Components["tag"]);
    }

    [Fact]
    public void Serialize_NullEnvelope_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => EnvelopeSerializer.Serialize(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Deserialize_EmptyInput_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(
            () => EnvelopeSerializer.Deserialize(input));
    }

    [Theory]
    [InlineData("not-base64")]
    [InlineData("SR1|KEY_1|ct=AAAA")]
    [InlineData("U1Ix")]
    [InlineData("U1Ix|")]
    public void Deserialize_InvalidBase64_ThrowsFormatException(string input)
    {
        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(input));
    }

    [Fact]
    public void Deserialize_NonCanonicalBase64_ThrowsFormatException()
    {
        var canonical = Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes("SR1|KEY_1|ct=AQI"));

        var nonCanonical = canonical.TrimEnd('=');

        Assert.NotEqual(canonical, nonCanonical);

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(nonCanonical));
    }

    [Fact]
    public void Serialize_UnsupportedVersion_ThrowsFormatException()
    {
        var envelope = CreateEnvelope();
        envelope = new SecureRequestEnvelope
        {
            FormatVersion = "SR2",
            KeyId = envelope.KeyId,
            Components = envelope.Components
        };

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Serialize(envelope));
    }

    [Fact]
    public void Deserialize_UnsupportedVersion_ThrowsFormatException()
    {
        var input = EncodeTransport("SR2|KEY_1|ct=AQ");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(input));
    }

    [Fact]
    public void Serialize_EmptyComponents_ThrowsFormatException()
    {
        var envelope = new SecureRequestEnvelope
        {
            FormatVersion = "SR1",
            KeyId = "KEY_1",
            Components = new Dictionary<string, byte[]>()
        };

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Serialize(envelope));
    }

    [Fact]
    public void Serialize_NullComponents_ThrowsFormatException()
    {
        var envelope = new SecureRequestEnvelope
        {
            FormatVersion = "SR1",
            KeyId = "KEY_1",
            Components = null!
        };

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Serialize(envelope));
    }

    [Fact]
    public void Serialize_EmptyComponentValue_ThrowsFormatException()
    {
        var envelope = CreateEnvelope();

        envelope = new SecureRequestEnvelope
        {
            FormatVersion = envelope.FormatVersion,
            KeyId = envelope.KeyId,
            Components = new Dictionary<string, byte[]>
            {
                ["ct"] = [],
                ["iv"] = [5, 6, 7],
                ["tag"] = [8, 9, 10, 11]
            }
        };

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Serialize(envelope));
    }

    [Fact]
    public void Deserialize_EmptyComponentValue_ThrowsFormatException()
    {
        var input = EncodeTransport("SR1|KEY_1|ct=");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(input));
    }

    [Theory]
    [InlineData("invalid id")]
    [InlineData("invalid|id")]
    [InlineData("invalid=id")]
    [InlineData("á")]
    public void Serialize_InvalidKeyId_ThrowsFormatException(string keyId)
    {
        var envelope = CreateEnvelope(keyId);

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Serialize(envelope));
    }

    [Theory]
    [InlineData("invalid name")]
    [InlineData("invalid|name")]
    [InlineData("invalid=name")]
    [InlineData("á")]
    public void Serialize_InvalidComponentName_ThrowsFormatException(string name)
    {
        var envelope = CreateEnvelope();

        var components = new Dictionary<string, byte[]>(envelope.Components)
        {
            [name] = [1, 2, 3]
        };

        envelope = new SecureRequestEnvelope
        {
            FormatVersion = envelope.FormatVersion,
            KeyId = envelope.KeyId,
            Components = components
        };

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Serialize(envelope));
    }

    [Fact]
    public void Serialize_NullComponentValue_ThrowsFormatException()
    {
        var envelope = CreateEnvelope();

        envelope = new SecureRequestEnvelope
        {
            FormatVersion = envelope.FormatVersion,
            KeyId = envelope.KeyId,
            Components = new Dictionary<string, byte[]>
            {
                ["ct"] = null!,
                ["iv"] = [5, 6, 7],
                ["tag"] = [8, 9, 10, 11]
            }
        };

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Serialize(envelope));
    }

    [Theory]
    [InlineData("SR1|KEY 1|ct=AQ")]
    [InlineData("SR1|KEY=1|ct=AQ")]
    [InlineData("SR1|KEY:1|ct=AQ")]
    [InlineData("SR1|KÉY|ct=AQ")]
    public void Deserialize_InvalidKeyId_ThrowsFormatException(string text)
    {
        var input = EncodeTransport(text);

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(input));
    }

    [Theory]
    [InlineData("SR1|KEY_1|invalid name=AQ")]
    [InlineData("SR1|KEY_1|invalid=name=AQ")]
    [InlineData("SR1|KEY_1|á=AQ")]
    public void Deserialize_InvalidComponentName_ThrowsFormatException(string text)
    {
        var input = EncodeTransport(text);

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(input));
    }

    [Fact]
    public void Deserialize_DuplicateComponents_ThrowsFormatException()
    {
        var input = EncodeTransport("SR1|KEY_1|ct=AQ|ct=Ag");

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(input));
    }

    [Theory]
    [InlineData("SR1|KEY_1")]
    [InlineData("SR1|KEY_1|")]
    [InlineData("SR1|KEY_1|ct")]
    [InlineData("SR1|KEY_1|=AQ")]
    [InlineData("SR1|KEY_1|ct=AQ=AA")]
    public void Deserialize_InvalidStructure_ThrowsFormatException(string text)
    {
        var input = EncodeTransport(text);

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(input));
    }

    [Theory]
    [InlineData("SR1|KEY_1|ct=A")]
    [InlineData("SR1|KEY_1|ct=A+")]
    [InlineData("SR1|KEY_1|ct=A/")]
    [InlineData("SR1|KEY_1|ct=AQ==")]
    [InlineData("SR1|KEY_1|ct=AQ!")]
    public void Deserialize_InvalidBase64Url_ThrowsFormatException(string text)
    {
        var input = EncodeTransport(text);

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(input));
    }

    [Fact]
    public void Deserialize_InvalidUtf8_ThrowsFormatException()
    {
        var invalidUtf8 = new byte[] { 0xFF, 0xFE, 0xFD };
        var input = Convert.ToBase64String(invalidUtf8);

        Assert.Throws<FormatException>(
            () => EnvelopeSerializer.Deserialize(input));
    }

    private static SecureRequestEnvelope CreateEnvelope(string? keyId = "KEY_2026_01")
    {
        return new SecureRequestEnvelope
        {
            FormatVersion = "SR1",
            KeyId = keyId,
            Components = new Dictionary<string, byte[]>
            {
                ["ct"] = [1, 2, 3, 4],
                ["iv"] = [5, 6, 7],
                ["tag"] = [8, 9, 10, 11]
            }
        };
    }

    private static string EncodeTransport(string value)
    {
        return Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes(value));
    }
}
