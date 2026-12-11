
using System.Buffers.Binary;
using System.Text;
using SecureRequest.Cryptography;

namespace SecureRequest.Tests.Cryptography;

public class EnvelopeAuthenticationDataTests
{
    [Fact]
    public void Create_ValidInput_ReturnsExpectedBinaryRepresentation()
    {
        var result = EnvelopeAuthenticationData.Create(
            "SR1",
            "KEY_2026_01",
            ["tag", "ct", "iv"]);

        using var stream = new MemoryStream();

        WriteExpectedString(stream, "SR1");
        WriteExpectedString(stream, "KEY_2026_01");

        WriteExpectedUInt32(stream, 3);

        WriteExpectedString(stream, "ct");
        WriteExpectedString(stream, "iv");
        WriteExpectedString(stream, "tag");

        Assert.Equal(stream.ToArray(), result);
    }

    [Fact]
    public void Create_ComponentOrderDoesNotAffectResult()
    {
        var first = EnvelopeAuthenticationData.Create(
            "SR1",
            "KEY_2026_01",
            ["ct", "iv", "tag"]);

        var second = EnvelopeAuthenticationData.Create(
            "SR1",
            "KEY_2026_01",
            ["tag", "ct", "iv"]);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Create_ComponentNamesAreSortedOrdinally()
    {
        var result = EnvelopeAuthenticationData.Create(
            "SR1",
            null,
            ["z", "A", "a", "B"]);

        var parsedNames = ReadComponentNames(result);

        Assert.Equal(
            ["A", "B", "a", "z"],
            parsedNames);
    }

    [Fact]
    public void Create_NullKeyId_UsesEmptyString()
    {
        var result = EnvelopeAuthenticationData.Create(
            "SR1",
            null,
            ["ct"]);

        var expected = EnvelopeAuthenticationData.Create(
            "SR1",
            string.Empty,
            ["ct"]);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Create_DifferentKeyIds_ProduceDifferentResults()
    {
        var first = EnvelopeAuthenticationData.Create(
            "SR1",
            "KEY_1",
            ["ct"]);

        var second = EnvelopeAuthenticationData.Create(
            "SR1",
            "KEY_2",
            ["ct"]);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Create_DifferentFormatVersions_ProduceDifferentResults()
    {
        var first = EnvelopeAuthenticationData.Create(
            "SR1",
            "KEY_1",
            ["ct"]);

        var second = EnvelopeAuthenticationData.Create(
            "SR2",
            "KEY_1",
            ["ct"]);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Create_DifferentComponentNames_ProduceDifferentResults()
    {
        var first = EnvelopeAuthenticationData.Create(
            "SR1",
            "KEY_1",
            ["ct"]);

        var second = EnvelopeAuthenticationData.Create(
            "SR1",
            "KEY_1",
            ["data"]);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Create_WritesStringLengthsAsUInt32BigEndian()
    {
        var result = EnvelopeAuthenticationData.Create(
            "SR1",
            "K",
            ["ct"]);

        Assert.Equal(
            3u,
            BinaryPrimitives.ReadUInt32BigEndian(result.AsSpan(0, 4)));

        Assert.Equal(
            1u,
            BinaryPrimitives.ReadUInt32BigEndian(result.AsSpan(7, 4)));
    }

    [Fact]
    public void Create_WritesComponentCountAsUInt32BigEndian()
    {
        var result = EnvelopeAuthenticationData.Create(
            "SR1",
            null,
            ["ct", "iv", "tag"]);

        // SR1: 4 bytes length + 3 bytes content.
        // Empty KeyId: 4 bytes length.
        // Component count starts at offset 11.
        var count = BinaryPrimitives.ReadUInt32BigEndian(
            result.AsSpan(11, 4));

        Assert.Equal(3u, count);
    }

    [Fact]
    public void Create_EnumeratesComponentNamesOnlyOnce()
    {
        var names = new SingleEnumerationEnumerable(
            ["ct", "iv", "tag"]);

        var result = EnvelopeAuthenticationData.Create(
            "SR1",
            "KEY_1",
            names);

        Assert.NotEmpty(result);
        Assert.Equal(1, names.EnumerationCount);
    }

    [Fact]
    public void Create_EmptyComponentNames_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => EnvelopeAuthenticationData.Create(
                "SR1",
                "KEY_1",
                []));
    }

    [Fact]
    public void Create_NullComponentNames_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => EnvelopeAuthenticationData.Create(
                "SR1",
                "KEY_1",
                null!));
    }

    [Fact]
    public void Create_DuplicateComponentNames_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => EnvelopeAuthenticationData.Create(
                "SR1",
                "KEY_1",
                ["ct", "iv", "ct"]));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("SR 1")]
    [InlineData("SR|1")]
    [InlineData("SR=1")]
    [InlineData("SR_á")]
    public void Create_InvalidFormatVersion_ThrowsArgumentException(
        string formatVersion)
    {
        Assert.Throws<ArgumentException>(
            () => EnvelopeAuthenticationData.Create(
                formatVersion,
                "KEY_1",
                ["ct"]));
    }

    [Theory]
    [InlineData("invalid id")]
    [InlineData("KEY|1")]
    [InlineData("KEY=1")]
    [InlineData("KÉY")]
    public void Create_InvalidKeyId_ThrowsArgumentException(string keyId)
    {
        Assert.Throws<ArgumentException>(
            () => EnvelopeAuthenticationData.Create(
                "SR1",
                keyId,
                ["ct"]));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid name")]
    [InlineData("invalid|name")]
    [InlineData("invalid=name")]
    [InlineData("ctá")]
    public void Create_InvalidComponentName_ThrowsArgumentException(
        string componentName)
    {
        Assert.Throws<ArgumentException>(
            () => EnvelopeAuthenticationData.Create(
                "SR1",
                "KEY_1",
                [componentName]));
    }

    [Fact]
    public void Create_InvalidUtf16_ThrowsArgumentException()
    {
        var invalidString = "ct\uD800";

        Assert.Throws<ArgumentException>(
            () => EnvelopeAuthenticationData.Create(
                "SR1",
                "KEY_1",
                [invalidString]));
    }

    private static void WriteExpectedString(
        Stream stream,
        string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);

        WriteExpectedUInt32(stream, (uint)bytes.Length);

        stream.Write(bytes);
    }

    private static void WriteExpectedUInt32(
        Stream stream,
        uint value)
    {
        Span<byte> buffer = stackalloc byte[4];

        BinaryPrimitives.WriteUInt32BigEndian(buffer, value);

        stream.Write(buffer);
    }

    private static string[] ReadComponentNames(byte[] data)
    {
        var offset = 0;

        ReadString(data, ref offset);
        ReadString(data, ref offset);

        var count = BinaryPrimitives.ReadUInt32BigEndian(
            data.AsSpan(offset, 4));

        offset += 4;

        var names = new string[count];

        for (var i = 0; i < count; i++)
            names[i] = ReadString(data, ref offset);

        Assert.Equal(data.Length, offset);

        return names;
    }

    private static string ReadString(byte[] data, ref int offset)
    {
        var length = BinaryPrimitives.ReadUInt32BigEndian(
            data.AsSpan(offset, 4));

        offset += 4;

        var value = Encoding.UTF8.GetString(
            data,
            offset,
            checked((int)length));

        offset += checked((int)length);

        return value;
    }

    private sealed class SingleEnumerationEnumerable(
        IEnumerable<string> values) : IEnumerable<string>
    {
        public int EnumerationCount { get; private set; }

        public IEnumerator<string> GetEnumerator()
        {
            EnumerationCount++;

            if (EnumerationCount > 1)
                throw new InvalidOperationException(
                    "The collection was enumerated more than once.");

            return values.GetEnumerator();
        }

        System.Collections.IEnumerator
            System.Collections.IEnumerable.GetEnumerator()
            => GetEnumerator();
    }
}
