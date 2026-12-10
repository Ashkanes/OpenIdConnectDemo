using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;

var builder = WebApplication.CreateBuilder(args);

// آدرس سرور هویت؛ metadata و کلیدهای امضا (JWKS) از همین‌جا خوانده می‌شود.
var authority = builder.Configuration["AuthServer:Authority"] ?? "https://localhost:7001/";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authority;   // /.well-known/openid-configuration
        options.Audience = "api";        // باید با claim «aud» توکن مطابقت داشته باشد
        options.RequireHttpsMetadata = true;

        // نام claim های استاندارد را دستکاری نکن (sub/name/role همان‌طور بمانند)
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = "name";
        options.TokenValidationParameters.RoleClaimType = "role";
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// --- مسیر عمومی (نیازی به توکن ندارد) ---
app.MapGet("/", () => Results.Json(new
{
    service = "Demo API",
    status = "ok",
    hint = "برای دیدن هویت، /identity را با Bearer Token صدا بزنید"
}));

// --- مسیر محافظت‌شده ---
app.MapGet("/products", () => Results.Json(new[]
{
    new { id = 1, name = "لپ‌تاپ", price = 45_000_000 },
    new { id = 2, name = "هدفون", price = 3_200_000 },
    new { id = 3, name = "کیبورد مکانیکی", price = 2_800_000 },
})).RequireAuthorization();

// --- هویت استخراج‌شده از توکن ---
app.MapGet("/identity", (ClaimsPrincipal user) => Results.Json(new
{
    isAuthenticated = user.Identity?.IsAuthenticated ?? false,
    name = user.Identity?.Name,
    authenticationType = user.Identity?.AuthenticationType,
    claims = user.Claims.Select(c => new { type = c.Type, value = c.Value }),
})).RequireAuthorization();

app.Run();
