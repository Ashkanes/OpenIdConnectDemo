namespace MvcClient.Models;

public sealed record ClaimInfo(string Type, string Value);

public sealed class ProfileViewModel
{
    public bool IsAuthenticated { get; init; }

    public string? AccessToken { get; init; }
    public string? IdToken { get; init; }
    public string? RefreshToken { get; init; }
    public string? ExpiresAt { get; init; }

    /// <summary>Claim های هویت فعلی کلاینت (کوکی + userinfo)</summary>
    public IReadOnlyList<ClaimInfo> Claims { get; init; } = [];

    /// <summary>محتوای decode شده‌ی id_token</summary>
    public IReadOnlyList<ClaimInfo> IdTokenClaims { get; init; } = [];

    /// <summary>محتوای decode شده‌ی access_token</summary>
    public IReadOnlyList<ClaimInfo> AccessTokenClaims { get; init; } = [];
}
