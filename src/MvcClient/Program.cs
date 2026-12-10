using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var authority = builder.Configuration["OpenIdConnect:Authority"] ?? "https://localhost:7001/";

// ---------------------------------------------------------------------------
// احراز هویت:
//   - Cookie  : نگه‌داری session کاربر در خود کلاینت (بعد از لاگین)
//   - OpenIdConnect : انجام جریان OIDC با AuthServer
// ---------------------------------------------------------------------------
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.Cookie.Name = "mvc-client.sid";
    options.Cookie.SameSite = SameSiteMode.Lax;
})
.AddOpenIdConnect(options =>
{
    // آدرس AuthServer؛ اینجا discovery document خوانده می‌شود
    options.Authority = authority;
    options.ClientId = "mvc-client";
    options.ClientSecret = "mvc-secret";

    // جریان Authorization Code + PKCE
    options.ResponseType = OpenIdConnectResponseType.Code;
    options.UsePkce = true;

    options.CallbackPath = "/signin-oidc";
    options.SignedOutCallbackPath = "/signout-callback-oidc";

    // توکن‌ها را ذخیره کن تا بتوانیم در صفحه نمایش دهیم و API را صدا بزنیم
    options.SaveTokens = true;

    // Claim های userinfo را هم به هویت کاربر اضافه کن
    options.GetClaimsFromUserInfoEndpoint = true;

    // نام Claim ها را همان‌طور که هستند نگه دار (sub, name, email, ...)
    options.MapInboundClaims = false;

    options.Scope.Clear();
    options.Scope.Add("openid");
    options.Scope.Add("profile");
    options.Scope.Add("email");
    options.Scope.Add("offline_access");   // برای دریافت refresh_token
    options.Scope.Add("api");              // برای دریافت access_token با aud=api

    options.TokenValidationParameters.NameClaimType = "name";
    options.TokenValidationParameters.RoleClaimType = "role";
});

// HttpClient برای صدا زدن API با Access Token
builder.Services.AddHttpClient("api", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "https://localhost:7003/");
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
