using System.Text;

namespace Backend.Application.Helpers;

/// <summary>Кодирует/декодирует непрозрачные курсоры пагинации (base64url от частей через ':').</summary>
internal static class CursorCodec
{
    public static string Encode(params string[] parts)
    {
        var payload = string.Join(':', parts);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static bool TryDecode(string? cursor, int expectedParts, out string[] parts)
    {
        parts = Array.Empty<string>();

        if (string.IsNullOrWhiteSpace(cursor) || expectedParts < 1)
        {
            return false;
        }

        try
        {
            var normalized = cursor.Trim().Replace('-', '+').Replace('_', '/');
            var padding = normalized.Length % 4;
            if (padding > 0)
            {
                normalized = normalized.PadRight(normalized.Length + (4 - padding), '=');
            }

            var payload = Encoding.UTF8.GetString(Convert.FromBase64String(normalized));
            var decoded = payload.Split(':');
            if (decoded.Length != expectedParts || decoded.Any(string.IsNullOrEmpty))
            {
                return false;
            }

            parts = decoded;
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
