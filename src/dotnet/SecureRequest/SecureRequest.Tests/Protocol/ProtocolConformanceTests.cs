
using System.Security.Cryptography;
using System.Text;
using SecureRequest.Algorithms;
using SecureRequest.Cryptography;
using SecureRequest.Envelopes;

namespace SecureRequest.Tests.Protocol;

public sealed class ProtocolConformanceTests
{
    private static readonly byte[] Key = Convert.FromHexString(
        "000102030405060708090a0b0c0d0e0f" +
        "101112131415161718191a1b1c1d1e1f");

    private static readonly byte[] Nonce = Convert.FromHexString(
        "000102030405060708090a0b");

    private static readonly byte[] Plaintext = Encoding.UTF8.GetBytes(
        "{\"message\":\"SecureRequest V1\",\"value\":123}");

    private const string KeyId = "TEST_KEY_01";

    private const string ExpectedAadHex =
        "000000035352310000000b544553545f4b45595f3031" +
        "0000000300000002637400000002697600000003746167";

    private const string ExpectedCiphertextHex =
        "3c20bb7eb696a37ce863ada9e28c1b18" +
        "f1b3d551810e3a0f4c47b3b43f4522c4" +
        "607cdb998dfb23aa47d9";

    private const string ExpectedTagHex =
        "879a694bc0a6a56eafa7bd3cb84104b9";

    private const string ExpectedEnvelopeText =
        "SR1|TEST_KEY_01|" +
        "ct=PCC7fraWo3zoY62p4owbGPGz1VGBDjoPTEeztD9FIsRgfNuZjfsjqkfZ|" +
        "iv=AAECAwQFBgcICQoL|" +
        "tag=h5ppS8CmpW6vp708uEEEuQ";

    private const string ExpectedTransport =
        "U1IxfFRFU1RfS0VZXzAxfGN0PVBDQzdmcmFXbzN6b1k2MnA0b3diR1BHejFWR0JEam9QVEVlenREOUZJc1JnZk51Wmpmc2pxa2ZafGl2PUFBRUNBd1FGQmdjSUNRb0x8dGFnPWg1cHBTOENtcFc2dnA3MDh1RUVFdVE=";

    private static byte[] CreateExpectedAad()
    {
        return Convert.FromHexString(ExpectedAadHex);
    }

    private static Dictionary<string, byte[]> CreateExpectedComponents()
    {
        return new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["ct"] = Convert.FromHexString(ExpectedCiphertextHex),
            ["iv"] = Nonce.ToArray(),
            ["tag"] = Convert.FromHexString(ExpectedTagHex)
        };
    }

    [Fact]
    public void CreateAad_ShouldMatchOfficialVector()
    {
        var aad = EnvelopeAuthenticationData.Create(
            "SR1",
            KeyId,
            ["ct", "iv", "tag"]);

        Assert.Equal(CreateExpectedAad(), aad);
        Assert.Equal(45, aad.Length);
    }

    [Fact]
    public async Task DecryptAsync_ShouldDecryptOfficialVector()
    {
        var algorithm = new Aes256GcmAlgorithm();

        var plaintext = await algorithm.DecryptAsync(
            CreateExpectedComponents(),
            Key,
            CreateExpectedAad());

        Assert.Equal(Plaintext, plaintext);
    }

    [Fact]
    public async Task EncryptAsync_ShouldProduceValidComponentsAndRoundTrip()
    {
        var algorithm = new Aes256GcmAlgorithm();

        var encrypted = await algorithm.EncryptAsync(
            Plaintext,
            Key,
            CreateExpectedAad());

        Assert.Equal(
            new[] { "ct", "iv", "tag" },
            encrypted.Keys.OrderBy(x => x, StringComparer.Ordinal));

        Assert.Equal(Plaintext.Length, encrypted["ct"].Length);
        Assert.Equal(12, encrypted["iv"].Length);
        Assert.Equal(16, encrypted["tag"].Length);

        var decrypted = await algorithm.DecryptAsync(
            encrypted,
            Key,
            CreateExpectedAad());

        Assert.Equal(Plaintext, decrypted);
    }


    [Fact]
    public async Task DecryptAsync_ShouldRejectModifiedAuthenticationTag()
    {
        var algorithm = new Aes256GcmAlgorithm();
        var components = CreateExpectedComponents();

        components["tag"][0] ^= 0x01;

        await Assert.ThrowsAsync<AuthenticationTagMismatchException>(
            async () => await algorithm.DecryptAsync(
                components,
                Key,
                CreateExpectedAad()));
    }

    [Fact]
    public void Serialize_ShouldMatchOfficialTransportVector()
    {
        var envelope = new SecureRequestEnvelope
        {
            FormatVersion = "SR1",
            KeyId = KeyId,
            Components = CreateExpectedComponents()
        };

        var encoded = EnvelopeSerializer.Serialize(envelope);

        Assert.Equal(ExpectedTransport, encoded);

        var decodedText = Encoding.UTF8.GetString(
            Convert.FromBase64String(encoded));

        Assert.Equal(ExpectedEnvelopeText, decodedText);
    }

    [Fact]
    public void Deserialize_ShouldReadOfficialTransportVector()
    {
        var envelope = EnvelopeSerializer.Deserialize(ExpectedTransport);

        Assert.Equal("SR1", envelope.FormatVersion);
        Assert.Equal(KeyId, envelope.KeyId);

        Assert.Equal(
            Convert.FromHexString(ExpectedCiphertextHex),
            envelope.Components["ct"]);

        Assert.Equal(Nonce, envelope.Components["iv"]);

        Assert.Equal(
            Convert.FromHexString(ExpectedTagHex),
            envelope.Components["tag"]);
    }

    [Fact]
    public void SerializeAndDeserialize_ShouldPreserveComponents()
    {
        var original = new SecureRequestEnvelope
        {
            FormatVersion = "SR1",
            KeyId = KeyId,
            Components = CreateExpectedComponents()
        };

        var encoded = EnvelopeSerializer.Serialize(original);
        var decoded = EnvelopeSerializer.Deserialize(encoded);

        Assert.Equal(original.FormatVersion, decoded.FormatVersion);
        Assert.Equal(original.KeyId, decoded.KeyId);
        Assert.Equal(original.Components.Count, decoded.Components.Count);

        foreach (var component in original.Components)
        {
            Assert.Equal(
                component.Value,
                decoded.Components[component.Key]);
        }
    }
}
