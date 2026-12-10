using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using MvcClient.Models;

namespace MvcClient.Controllers;

public sealed class HomeController(IHttpClientFactory httpClientFactory) : Controller
{
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return View(new ProfileViewModel());
        }

        var accessToken = await HttpContext.GetTokenAsync(OpenIdConnectParameterNames.AccessToken);
        var idToken = await HttpContext.GetTokenAsync(OpenIdConnectParameterNames.IdToken);
        var refreshToken = await HttpContext.GetTokenAsync(OpenIdConnectParameterNames.RefreshToken);
        var expiresAt = await HttpContext.GetTokenAsync("expires_at");

        return View(new ProfileViewModel
        {
            IsAuthenticated = true,
            AccessToken = accessToken,
            IdToken = idToken,
            RefreshToken = refreshToken,
            ExpiresAt = expiresAt,
            Claims = User.Claims.Select(c => new ClaimInfo(c.Type, c.Value)).ToList(),
            IdTokenClaims = JwtHelper.Decode(idToken),
            AccessTokenClaims = JwtHelper.Decode(accessToken),
        });
    }

    // فراخوانی API با Access Token (سمت سرور، پس نیازی به CORS نیست)
    public async Task<IActionResult> CallApi(string endpoint = "identity")
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Challenge();
        }

        // فقط مسیرهای مجاز
        var allowed = new[] { "identity", "products" };
        if (!allowed.Contains(endpoint))
        {
            endpoint = "identity";
        }

        var accessToken = await HttpContext.GetTokenAsync(OpenIdConnectParameterNames.AccessToken);

        ViewData["Endpoint"] = endpoint;

        if (string.IsNullOrEmpty(accessToken))
        {
            ViewData["Status"] = "بدون توکن";
            ViewData["Json"] = "access_token یافت نشد.";
            return View();
        }

        var client = httpClientFactory.CreateClient("api");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        try
        {
            var response = await client.GetAsync(endpoint);
            ViewData["Status"] = $"{(int)response.StatusCode} {response.StatusCode}";
            ViewData["Json"] = await response.Content.ReadAsStringAsync();
        }
        catch (HttpRequestException ex)
        {
            ViewData["Status"] = "خطا";
            ViewData["Json"] = ex.Message;
        }

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        // هم کوکی محلی و هم session سمت AuthServer را ببند
        return SignOut(
            new AuthenticationProperties { RedirectUri = "/" },
            Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,
            Microsoft.AspNetCore.Authentication.OpenIdConnect.OpenIdConnectDefaults.AuthenticationScheme);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
