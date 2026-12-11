
using System.Buffers.Binary;
using System.Text;

namespace SecureRequest.Cryptography;

/// <summary>
/// Generates canonical additional authenticated data (AAD) for SecureRequest envelopes.
/// </summary>
/// <remarks>
/// The generated data binds the cryptographic operation to the envelope format,
/// the externally selected key identifier and the declared component names.
///
/// All implementations must use the same canonical binary representation
/// to ensure interoperability between programming languages.
///
/// Strings are encoded as UTF-8 and prefixed with their length as an unsigned
/// 32-bit big-endian integer. Component names are sorted using ordinal comparison.
/// </remarks>
public static class EnvelopeAuthenticationData
{
    /// <summary>
    /// Creates the canonical authenticated data for an envelope.
    /// </summary>
    /// <param name="formatVersion">The envelope format identifier.</param>
    /// <param name="keyId">The externally selected key identifier, if present.</param>
    /// <param name="componentNames">The declared cryptographic component names.</param>
    /// <returns>The canonical binary representation of the authenticated data.</returns>
    public static byte[] Create(
        string formatVersion,
        string? keyId,
        IEnumerable<string> componentNames)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(formatVersion);
        ArgumentNullException.ThrowIfNull(componentNames);

        var names = componentNames
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        if (names.Length == 0)
            throw new ArgumentException(
                "At least one component name is required.",
                nameof(componentNames));

        if (names.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException(
                "Component names cannot be empty.",
                nameof(componentNames));

        if (names.Distinct(StringComparer.Ordinal).Count() != names.Length)
            throw new ArgumentException(
                "Component names must be unique.",
                nameof(componentNames));

        using var stream = new MemoryStream();

        WriteString(stream, formatVersion);
        WriteString(stream, keyId ?? string.Empty);

        Span<byte> countBuffer = stackalloc byte[4];

        BinaryPrimitives.WriteUInt32BigEndian(
            countBuffer,
            checked((uint)names.Length));

        stream.Write(countBuffer);

        foreach (var name in names)
            WriteString(stream, name);

        return stream.ToArray();
    }

    private static void WriteString(Stream stream, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);

        Span<byte> lengthBuffer = stackalloc byte[4];

        BinaryPrimitives.WriteUInt32BigEndian(
            lengthBuffer,
            checked((uint)bytes.Length));

        stream.Write(lengthBuffer);
        stream.Write(bytes);
    }
}
