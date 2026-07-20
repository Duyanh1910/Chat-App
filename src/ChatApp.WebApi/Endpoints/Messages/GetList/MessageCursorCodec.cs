using System.Globalization;
using System.Text;
using ChatApp.Application.Messages.Queries.GetMessages;
using Microsoft.AspNetCore.WebUtilities;

namespace ChatApp.WebApi.Endpoints.Messages.GetList;

public static class MessageCursorCodec
{
    public static string Encode(MessagePageCursor cursor)
    {
        var value = string.Create(
            CultureInfo.InvariantCulture,
            $"{cursor.CreatedAt.UtcTicks}|{cursor.Id:N}");
        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(value));
    }

    public static bool TryDecode(string? encoded, out MessagePageCursor? cursor)
    {
        cursor = null;
        if (string.IsNullOrWhiteSpace(encoded))
        {
            return true;
        }

        try
        {
            var value = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encoded));
            var parts = value.Split('|', StringSplitOptions.TrimEntries);
            if (parts.Length != 2 ||
                !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ||
                !Guid.TryParseExact(parts[1], "N", out var id))
            {
                return false;
            }

            cursor = new MessagePageCursor(new DateTimeOffset(ticks, TimeSpan.Zero), id);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
