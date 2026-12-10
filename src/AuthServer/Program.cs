using System.Security.Claims;
using AuthServer;
using AuthServer.Data;
using AuthServer.Users;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using OpenIddict.Validation.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

var builder = WebApplication.CreateBuilder(args);

// آدرس خود سرور هویت. این مقدار باید دقیقاً با آدرسی که کاربر (مرورگر) به آن
// درخواست می‌دهد یکی باشد، در غیر این صورت OpenIddict درخواست را رد می‌کند.
var issuer = builder.Configuration["Issuer"] ?? "https://localhost:7001/";

// ---------------------------------------------------------------------------
// 1) ذخیره‌سازی (Application / Authorization / Token / Scope)
//    برای سادگی از دیتابیس InMemory استفاده می‌کنیم؛ در محیط واقعی SQL Server
//    یا SQLite + Migration را انتخاب کنید.
// ---------------------------------------------------------------------------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseInMemoryDatabase("OpenIddictDemo");
    options.UseOpenIddict();
});

// ---------------------------------------------------------------------------
// 2) پیکربندی OpenIddict به عنوان OpenID Provider
// ---------------------------------------------------------------------------
builder.Services.AddOpenIddict()
    // Core: مدیریت موجودیت‌ها (Client ها، Scope ها، توکن‌ها و ...)
    .AddCore(options =>
    {
        options.UseEntityFrameworkCore()
               .UseDbContext<ApplicationDbContext>();
    })
    // Server: خود پروتکل OAuth 2.0 / OpenID Connect
    .AddServer(options =>
    {
        options.SetIssuer(new Uri(issuer));

        // آدرس Endpoint ها (بدون اسلش ابتدایی)
        options.SetAuthorizationEndpointUris("connect/authorize")
               .SetTokenEndpointUris("connect/token")
               .SetUserInfoEndpointUris("connect/userinfo")
               .SetEndSessionEndpointUris("connect/logout");

        // Scope هایی که این سرور پشتیبانی می‌کند
        options.RegisterScopes(Scopes.OpenId, Scopes.Profile, Scopes.Email, "api");

        // جریان‌های مجاز
        options.AllowAuthorizationCodeFlow().RequireProofKeyForCodeExchange();
        options.AllowRefreshTokenFlow();
        options.AllowClientCredentialsFlow();

        // برای توسعه: کلیدهای امضا/رمزنگاری موقت (در تولید از گواهی واقعی استفاده کنید)
        options.AddDevelopmentEncryptionCertificate()
               .AddDevelopmentSigningCertificate();

        // مهم: OpenIddict به‌صورت پیش‌فرض Access Token را رمزنگاری می‌کند (JWE).
        // چون API ما با JwtBearer و JWKS اعتبارسنجی می‌کند، توکن باید JWT امضاشده
        // (JWS) باشد. با این گزینه رمزنگاری خاموش می‌شود.
        options.DisableAccessTokenEncryption();

        // اجازه می‌دهیم ASP.NET Core خودمان درخواست‌های این Endpoint ها را
        // مدیریت کند (چون می‌خواهیم صفحه ورود و منطق سفارشی داشته باشیم).
        options.UseAspNetCore()
               .EnableAuthorizationEndpointPassthrough()
               .EnableTokenEndpointPassthrough()
               .EnableUserInfoEndpointPassthrough()
               .EnableEndSessionEndpointPassthrough();
    })
    // Validation: برای اعتبارسنجی توکن‌ها در همین پروسه (Endpoint ی userinfo)
    .AddValidation(options =>
    {
        options.UseLocalServer();
        options.UseAspNetCore();
    });

// ---------------------------------------------------------------------------
// 3) احراز هویت کاربر با Cookie (فرم ورود خودمان)
// ---------------------------------------------------------------------------
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "authserver.sid";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddRazorPages();
builder.Services.AddSingleton<DemoUserStore>();

var app = builder.Build();

// ساخت Client ها و Scope های نمونه در دیتابیس
await SeedData.InitializeAsync(app.Services);

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// صفحه‌های ورود / خروج
app.MapRazorPages();

// ---------------------------------------------------------------------------
// Endpoint تعویض Code با توکن  (POST /connect/token)
// ---------------------------------------------------------------------------
app.MapPost("/connect/token", async (HttpContext http, DemoUserStore users) =>
{
    var request = http.GetOpenIddictServerRequest()
        ?? throw new InvalidOperationException("درخواست OpenID Connect قابل خواندن نیست.");

    // --- حالت 1: Authorization Code یا Refresh Token (کاربر انسانی) ---
    if (request.IsAuthorizationCodeGrantType() || request.IsRefreshTokenGrantType())
    {
        // OpenIddict خودش Code/RefreshToken را اعتبارسنجی می‌کند و Principal را برمی‌گرداند
        var result = await http.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        var userId = result.Principal?.GetClaim(Claims.Subject);
        var user = userId is null ? null : users.FindById(userId);
        if (user is null)
        {
            return Results.Forbid();
        }

        var identity = new ClaimsIdentity(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        identity.AddClaim(new Claim(Claims.Subject, user.Id));
        identity.AddClaim(new Claim(Claims.Name, user.Name));
        identity.AddClaim(new Claim(Claims.PreferredUsername, user.Username));
        identity.AddClaim(new Claim(Claims.Email, user.Email));
        identity.AddClaim(new Claim(Claims.Role, user.Role));

        var principal = new ClaimsPrincipal(identity);

        // Scope هایی که کاربر در مرحله authorize تأیید کرده را حفظ می‌کنیم
        principal.SetScopes(result.Principal!.GetScopes());

        // این Resource تعیین می‌کند claim «aud» در Access Token چه باشد
        principal.SetResources("api");

        principal.SetDestinations();

        return Results.SignIn(principal,
            authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    // --- حالت 2: Client Credentials (ارتباط ماشین به ماشین، بدون کاربر) ---
    if (request.IsClientCredentialsGrantType())
    {
        var identity = new ClaimsIdentity(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        identity.AddClaim(new Claim(Claims.Subject, request.ClientId!));
        identity.AddClaim(new Claim(Claims.Name, request.ClientId!));

        var principal = new ClaimsPrincipal(identity);
        principal.SetScopes(request.GetScopes());
        principal.SetResources("api");
        principal.SetDestinations();

        return Results.SignIn(principal,
            authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    return Results.BadRequest(new { error = "unsupported_grant_type" });
});

// ---------------------------------------------------------------------------
// Endpoint اطلاعات کاربر  (GET /connect/userinfo)
// ---------------------------------------------------------------------------
app.MapGet("/connect/userinfo", async (HttpContext http) =>
{
    // Access Token با Bearer ارسال شده و اینجا اعتبارسنجی می‌شود
    var result = await http.AuthenticateAsync(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    if (result.Principal is null)
    {
        return Results.Unauthorized();
    }

    var claims = new Dictionary<string, object>
    {
        [Claims.Subject] = result.Principal.GetClaim(Claims.Subject)!,
    };

    foreach (var type in new[] { Claims.Name, Claims.PreferredUsername, Claims.Email })
    {
        var value = result.Principal.GetClaim(type);
        if (value is not null)
        {
            claims[type] = value;
        }
    }

    return Results.Json(claims);
});

app.Run();
