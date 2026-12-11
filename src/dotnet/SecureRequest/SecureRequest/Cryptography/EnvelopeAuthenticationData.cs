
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
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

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

        ValidateIdentifier(formatVersion, nameof(formatVersion), false);
        ValidateIdentifier(keyId, nameof(keyId), true);

        var names = componentNames.ToArray();

        if (names.Length == 0)
        {
            throw new ArgumentException(
                "At least one component name is required.",
                nameof(componentNames));
        }

        foreach (var name in names)
        {
            ValidateIdentifier(name, nameof(componentNames), false);
        }

        Array.Sort(names, StringComparer.Ordinal);

        for (var i = 1; i < names.Length; i++)
        {
            if (string.Equals(
                    names[i - 1],
                    names[i],
                    StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "Component names must be unique.",
                    nameof(componentNames));
            }
        }

        using var stream = new MemoryStream();

        WriteString(stream, formatVersion);
        WriteString(stream, keyId ?? string.Empty);

        Span<byte> countBuffer = stackalloc byte[sizeof(uint)];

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
        byte[] bytes;

        try
        {
            bytes = StrictUtf8.GetBytes(value);
        }
        catch (EncoderFallbackException exception)
        {
            throw new ArgumentException(
                "The value contains invalid UTF-16 characters.",
                nameof(value),
                exception);
        }

        Span<byte> lengthBuffer = stackalloc byte[sizeof(uint)];

        BinaryPrimitives.WriteUInt32BigEndian(
            lengthBuffer,
            checked((uint)bytes.Length));

        stream.Write(lengthBuffer);
        stream.Write(bytes);
    }

    private static void ValidateIdentifier(
        string? value,
        string parameterName,
        bool allowEmpty)
    {
        if (string.IsNullOrEmpty(value))
        {
            if (allowEmpty)
                return;

            throw new ArgumentException(
                "Identifier cannot be empty.",
                parameterName);
        }

        if (value.Any(c =>
                !(char.IsAsciiLetterOrDigit(c) ||
                  c == '.' ||
                  c == '_' ||
                  c == '-')))
        {
            throw new ArgumentException(
                "Identifier contains invalid characters.",
                parameterName);
        }
    }
}
