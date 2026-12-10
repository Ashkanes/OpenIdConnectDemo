using System.Security.Claims;
using AuthServer.Users;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AuthServer.Pages;

public sealed class AuthorizeModel(DemoUserStore users) : PageModel
{
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";

    public string? ClientId { get; private set; }
    public string[] Scopes { get; private set; } = [];
    public string? Error { get; private set; }

    private OpenIddictRequest? OidcRequest { get; set; }

    // ------------------------------------------------------------------
    // مرحله 1: مرورگر به /connect/authorize هدایت می‌شود
    // ------------------------------------------------------------------
    public async Task<IActionResult> OnGetAsync()
    {
        OidcRequest = HttpContext.GetOpenIddictServerRequest();
        if (OidcRequest is null)
        {
            return BadRequest("درخواست معتبر OpenID Connect نیست.");
        }

        ClientId = OidcRequest.ClientId;
        Scopes = OidcRequest.GetScopes().ToArray();

        // آیا کاربر قبلاً در AuthServer لاگین است؟ (کوکی)
        var auth = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (auth.Succeeded && auth.Principal is not null)
        {
            // بله → بدون نمایش فرم، بلافاصله Code صادر می‌کنیم
            return IssueAuthorizationCode(auth.Principal);
        }

        // نه → فرم ورود را نشان بده
        return Page();
    }

    // ------------------------------------------------------------------
    // مرحله 2: کاربر فرم ورود را ارسال می‌کند
    // ------------------------------------------------------------------
    public async Task<IActionResult> OnPostAsync()
    {
        OidcRequest = HttpContext.GetOpenIddictServerRequest();
        if (OidcRequest is null)
        {
            return BadRequest("درخواست معتبر OpenID Connect نیست.");
        }

        ClientId = OidcRequest.ClientId;
        Scopes = OidcRequest.GetScopes().ToArray();

        var user = users.Validate(Username, Password);
        if (user is null)
        {
            Error = "نام کاربری یا رمز عبور اشتباه است.";
            return Page();
        }

        // ساخت هویت و ثبت‌نام در AuthServer با کوکی
        var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
        identity.AddClaim(new Claim(Claims.Subject, user.Id));
        identity.AddClaim(new Claim(Claims.Name, user.Name));
        identity.AddClaim(new Claim(Claims.PreferredUsername, user.Username));
        identity.AddClaim(new Claim(Claims.Email, user.Email));
        identity.AddClaim(new Claim(Claims.Role, user.Role));

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });

        // برگشت به همان URL ی authorize (با همه‌ی query params) تا Code صادر شود
        return Redirect(Request.PathBase + Request.Path + Request.QueryString);
    }

    // ------------------------------------------------------------------
    // مرحله 3: صدور Authorization Code
    // OpenIddict با این SignIn، کد یک‌بارمصرف می‌سازد و مرورگر را با
    // ?code=...&state=... به RedirectUri کلاینت برمی‌گرداند.
    // ------------------------------------------------------------------
    private IActionResult IssueAuthorizationCode(ClaimsPrincipal cookiePrincipal)
    {
        var identity = new ClaimsIdentity(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

        identity.AddClaim(new Claim(Claims.Subject, cookiePrincipal.GetClaim(Claims.Subject)!));
        foreach (var type in new[] { Claims.Name, Claims.PreferredUsername, Claims.Email, Claims.Role })
        {
            var value = cookiePrincipal.GetClaim(type);
            if (value is not null)
            {
                identity.AddClaim(new Claim(type, value));
            }
        }

        var principal = new ClaimsPrincipal(identity);

        // فقط Scope هایی که کلاینت درخواست کرده (و مجاز است) داده می‌شود
        principal.SetScopes(OidcRequest!.GetScopes());

        // Resource مقصد توکن (aud = api)
        principal.SetResources("api");

        // تعیین اینکه هر Claim در کدام توکن برود
        principal.SetDestinations();

        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}
