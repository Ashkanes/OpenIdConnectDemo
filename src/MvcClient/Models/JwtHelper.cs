using System.Text.Json;

namespace MvcClient.Models;

/// <summary>
/// Decode کردن payload یک JWT فقط برای نمایش.
/// ⚠️ این کار امضای توکن را اعتبارسنجی نمی‌کند و صرفاً آموزشی است.
/// اعتبارسنجی واقعی توسط کتابخانه‌ی OpenID Connect انجام شده است.
/// </summary>
public static class JwtHelper
{
    public static IReadOnlyList<ClaimInfo> Decode(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return [];
        }

        var parts = token.Split('.');
        if (parts.Length < 2)
        {
            return [];
        }

        // Base64Url -> Base64
        var payload = parts[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

        try
        {
            using var document = JsonDocument.Parse(Convert.FromBase64String(payload));

            return document.RootElement.EnumerateObject()
                .Select(property => new ClaimInfo(
                    property.Name,
                    property.Value.ValueKind == JsonValueKind.String
                        ? property.Value.GetString() ?? ""
                        : property.Value.ToString()))
                .ToList();
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            return [];
        }
    }
}
