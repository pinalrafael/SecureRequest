
using System.Text;

namespace SecureRequest.Envelopes;

/// <summary>
/// Serializes and deserializes SecureRequest envelopes.
/// </summary>
/// <remarks>
/// The initial envelope representation uses the following structure:
///
/// <c>SR1|KEY_ID|name=BASE64URL|name=BASE64URL</c>
///
/// Component values use Base64URL encoding without padding.
/// The complete UTF-8 envelope is then encoded using standard Base64.
///
/// Component order has no semantic meaning. Serialization uses ordinal
/// component-name ordering to produce a deterministic representation.
///
/// Key identifiers and component names are restricted to ASCII letters,
/// digits, dots, underscores and hyphens.
/// </remarks>
public static class EnvelopeSerializer
{
    private const string CurrentFormatVersion = "SR1";

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>
    /// Serializes an envelope into its Base64 transport representation.
    /// </summary>
    /// <param name="envelope">The envelope to serialize.</param>
    /// <returns>The Base64-encoded envelope.</returns>
    public static string Serialize(SecureRequestEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        if (envelope.FormatVersion != CurrentFormatVersion)
            throw new FormatException("Unsupported envelope format.");

        ValidateIdentifier(envelope.KeyId, allowEmpty: true);

        if (envelope.Components is null ||
            envelope.Components.Count == 0)
        {
            throw new FormatException("The envelope has no components.");
        }

        var parts = new List<string>
        {
            CurrentFormatVersion,
            envelope.KeyId ?? string.Empty
        };

        foreach (var component in envelope.Components
                     .OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            ValidateIdentifier(component.Key, allowEmpty: false);

            if (component.Value is null ||
                component.Value.Length == 0)
            {
                throw new FormatException("Invalid envelope component.");
            }

            parts.Add(
                $"{component.Key}={EncodeBase64Url(component.Value)}");
        }

        var envelopeText = string.Join("|", parts);
        var envelopeBytes = StrictUtf8.GetBytes(envelopeText);

        return Convert.ToBase64String(envelopeBytes);
    }

    /// <summary>
    /// Deserializes a Base64 transport representation into an envelope.
    /// </summary>
    /// <param name="encodedEnvelope">The Base64-encoded envelope.</param>
    /// <returns>The parsed envelope.</returns>
    public static SecureRequestEnvelope Deserialize(string encodedEnvelope)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(encodedEnvelope);

        var envelopeBytes = DecodeTransportBase64(encodedEnvelope);

        string envelopeText;

        try
        {
            envelopeText = StrictUtf8.GetString(envelopeBytes);
        }
        catch (DecoderFallbackException)
        {
            throw new FormatException("Invalid envelope text encoding.");
        }

        var parts = envelopeText.Split('|');

        if (parts.Length < 3)
            throw new FormatException("Invalid envelope structure.");

        if (parts[0] != CurrentFormatVersion)
            throw new FormatException("Unsupported envelope format.");

        var keyId = parts[1];

        ValidateIdentifier(keyId, allowEmpty: true);

        var components = new Dictionary<string, byte[]>(
            StringComparer.Ordinal);

        for (var i = 2; i < parts.Length; i++)
        {
            var component = parts[i];
            var separatorIndex = component.IndexOf('=');

            if (separatorIndex <= 0 ||
                separatorIndex != component.LastIndexOf('='))
            {
                throw new FormatException("Invalid envelope component.");
            }

            var name = component[..separatorIndex];
            var value = component[(separatorIndex + 1)..];

            ValidateIdentifier(name, allowEmpty: false);

            if (components.ContainsKey(name))
                throw new FormatException("Duplicate envelope component.");

            components.Add(name, DecodeBase64Url(value));
        }

        return new SecureRequestEnvelope
        {
            FormatVersion = CurrentFormatVersion,
            KeyId = string.IsNullOrEmpty(keyId) ? null : keyId,
            Components = components
        };
    }

    private static byte[] DecodeTransportBase64(string value)
    {
        try
        {
            var decoded = Convert.FromBase64String(value);

            if (!string.Equals(
                    Convert.ToBase64String(decoded),
                    value,
                    StringComparison.Ordinal))
            {
                throw new FormatException();
            }

            return decoded;
        }
        catch (FormatException)
        {
            throw new FormatException("Invalid envelope encoding.");
        }
    }

    private static string EncodeBase64Url(byte[] value)
    {
        return Convert.ToBase64String(value)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static byte[] DecodeBase64Url(string value)
    {
        if (string.IsNullOrEmpty(value) ||
            value.Any(c =>
                !(char.IsAsciiLetterOrDigit(c) ||
                  c == '-' ||
                  c == '_')))
        {
            throw new FormatException("Invalid Base64URL component.");
        }

        var base64 = value
            .Replace('-', '+')
            .Replace('_', '/');

        base64 += new string('=', (4 - base64.Length % 4) % 4);

        try
        {
            var decoded = Convert.FromBase64String(base64);

            if (!string.Equals(
                    EncodeBase64Url(decoded),
                    value,
                    StringComparison.Ordinal))
            {
                throw new FormatException();
            }

            return decoded;
        }
        catch (FormatException)
        {
            throw new FormatException("Invalid Base64URL component.");
        }
    }

    private static void ValidateIdentifier(
        string? value,
        bool allowEmpty)
    {
        if (string.IsNullOrEmpty(value))
        {
            if (allowEmpty)
                return;

            throw new FormatException("Invalid envelope identifier.");
        }

        if (value.Any(c =>
                !(char.IsAsciiLetterOrDigit(c) ||
                  c == '.' ||
                  c == '_' ||
                  c == '-')))
        {
            throw new FormatException("Invalid envelope identifier.");
        }
    }
}
