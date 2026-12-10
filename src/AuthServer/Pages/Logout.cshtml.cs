using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

namespace AuthServer.Pages;

public sealed class LogoutModel : PageModel
{
    public IActionResult OnGet()
    {
        var request = HttpContext.GetOpenIddictServerRequest();
        if (request is null)
        {
            return BadRequest("درخواست معتبر OpenID Connect نیست.");
        }

        // اگر کاربر لاگین نیست، مستقیم خروج را پردازش کن
        if (User.Identity?.IsAuthenticated != true)
        {
            return SignOut(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // 1) کوکی لاگین خود AuthServer را پاک کن
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        // 2) به OpenIddict بگو پاسخ end_session بسازد
        //    (کاربر را به post_logout_redirect_uri کلاینت برمی‌گرداند)
        return SignOut(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}
