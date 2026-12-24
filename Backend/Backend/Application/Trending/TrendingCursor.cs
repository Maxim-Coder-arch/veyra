using System.Globalization;
using System.Text;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.WebUtilities;

namespace Backend.Application.Trending;

internal sealed record TrendingCursor(Guid SnapshotId, int Position)
{
    internal static string Encode(Guid snapshotId, int position, TrendingPeriod period, TrendingType type) =>
        WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(
            FormattableString.Invariant($"1:{period.Hours}:{(int)type}:{snapshotId:N}:{position}")));

    internal static TrendingCursor? Decode(string cursor, TrendingPeriod period, TrendingType type)
    {
        if (cursor.Length is 0 or > 96)
        {
            return null;
        }

        string[] fields;
        try
        {
            fields = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(cursor)).Split(':');
        }
        catch (FormatException)
        {
            return null;
        }

        return fields.Length == 5 && fields[0] == "1" &&
               fields[1] == period.Hours.ToString(CultureInfo.InvariantCulture) &&
               fields[2] == ((int)type).ToString(CultureInfo.InvariantCulture) &&
               Guid.TryParseExact(fields[3], "N", out var snapshotId) && snapshotId != Guid.Empty &&
               int.TryParse(fields[4], NumberStyles.None, CultureInfo.InvariantCulture, out var position) && position > 0
            ? new(snapshotId, position)
            : null;
    }
}
