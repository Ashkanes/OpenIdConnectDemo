using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;

namespace MvcClient.Controllers;

public sealed class AccountController : Controller
{
    // شروع جریان ورود: کاربر را به AuthServer می‌فرستیم
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        var properties = new AuthenticationProperties
        {
            RedirectUri = Url.IsLocalUrl(returnUrl) ? returnUrl : "/"
        };

        return Challenge(properties, OpenIdConnectDefaults.AuthenticationScheme);
    }
}
