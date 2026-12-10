using System.Security.Claims;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AuthServer;

public static class ClaimsExtensions
{
    /// <summary>
    /// مشخص می‌کند هر Claim در کدام توکن قرار بگیرد:
    ///   Destinations.AccessToken   -> access token
    ///   Destinations.IdentityToken -> id token
    ///
    /// Claim هایی که در Access Token هستند، در endpoint ی userinfo هم
    /// قابل استفاده‌اند (ما آن را در Program.cs از روی Principal می‌سازیم).
    /// </summary>
    public static void SetDestinations(this ClaimsPrincipal principal)
    {
        foreach (var claim in principal.Claims)
        {
            claim.SetDestinations(claim.Type switch
            {
                Claims.Name or Claims.PreferredUsername or Claims.Email =>
                    [Destinations.AccessToken, Destinations.IdentityToken],

                // sub باید در id_token و access_token باشد (لازمه‌ی پروتکل OIDC)
                Claims.Subject =>
                    [Destinations.AccessToken, Destinations.IdentityToken],

                // نقش‌ها فقط داخل Access Token (بررسی مجوز سمت API)
                Claims.Role =>
                    [Destinations.AccessToken],

                _ => [Destinations.AccessToken],
            });
        }
    }
}
