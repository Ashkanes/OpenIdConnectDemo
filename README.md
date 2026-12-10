# پروژه عملی OpenID Connect با .NET 9

یک نمونه‌ی کامل و قابل اجرا برای یادگیری **OpenID Connect / OAuth 2.0** با
**ASP.NET Core 9** و **OpenIddict 7**.

```
┌────────────────────┐   1) redirect به authorize    ┌────────────────────┐
│     MvcClient      │ ────────────────────────────► │     AuthServer     │
│      (Relying      │                               │  (OpenID Provider) │
│       Party)       │ ◄──────────────────────────── │                    │
│  localhost:7002    │   2) بازگشت با code + state   │  localhost:7001    │
└─────────┬──────────┘                               └─────────┬──────────┘
          │                                                    │
          │ 3) تبادل code با توکن (PKCE)                       │ کاربر اینجا
          │◄───────────────────────────────────────────────────┘ لاگین می‌کند
          │
          │ 4) فراخوانی API با Bearer access_token
          ▼
┌────────────────────┐
│        Api         │   localhost:7003
│  (Resource Server) │
└────────────────────┘
```

## پروژه‌ها

| پروژه | نقش | آدرس | مسئولیت |
|---|---|---|---|
| `src/AuthServer` | OpenID Provider | https://localhost:7001 | ورود کاربر، صدور id_token / access_token / refresh_token، userinfo |
| `src/MvcClient` | Relying Party | https://localhost:7002 | کوکی + OIDC، نمایش Claim ها و توکن‌ها، فراخوانی API |
| `src/Api` | Resource Server | https://localhost:7003 | اعتبارسنجی JWT با JwtBearer و JWKS |

## اجرا

پیش‌نیاز: .NET 9 SDK و گواهی توسعه‌ی trusted:

```powershell
dotnet dev-certs https --trust
```

سپس یا اسکریپت آماده را اجرا کن:

```powershell
.\run.ps1
```

یا سه ترمینال جدا:

```powershell
dotnet run --project src/AuthServer --launch-profile https
dotnet run --project src/MvcClient  --launch-profile https
dotnet run --project src/Api        --launch-profile https
```

بعد مرورگر را روی **https://localhost:7002** باز کن.

### کاربران تست

| نام کاربری | رمز عبور | نقش |
|---|---|---|
| `alice` | `Passw0rd!` | `admin` |
| `bob` | `Passw0rd!` | `user` |

### کلاینت‌های ثبت‌شده

| ClientId | نوع | Secret |
|---|---|---|
| `mvc-client` | Authorization Code + PKCE + Refresh | `mvc-secret` |
| `service-client` | Client Credentials (machine-to-machine) | `service-secret` |

## در عمل چه اتفاقی می‌افتد؟

1. روی «ورود» کلیک می‌کنی → کلاینت یک **Challenge** می‌فرستد و مرورگر به
   `https://localhost:7001/connect/authorize?...` می‌رود.
2. AuthServer فرم ورود را نشان می‌دهد. بعد از لاگین، کاربر با کوکی در
   AuthServer می‌ماند و یک **Authorization Code** یک‌بارمصرف صادر می‌شود.
3. مرورگر با `?code=...&state=...` به `https://localhost:7002/signin-oidc`
   برمی‌گردد (پیش‌فرض .NET: `response_mode=form_post`).
4. کلاینت در پشت صحنه `code` + `code_verifier` را به `/connect/token` می‌فرستد
   و سه توکن می‌گیرد:
   - `id_token` → هویت کاربر (برای خود کلاینت)
   - `access_token` → مجوز فراخوانی API
   - `refresh_token` → تمدید بدون لاگین مجدد
5. کلاینت با Bearer Token به `https://localhost:7003/identity` درخواست می‌زند.
   API امضای JWT را با کلید عمومی (JWKS) بررسی و `aud=api` را کنترل می‌کند.

## Endpoint ها

| Endpoint | کار |
|---|---|
| `/.well-known/openid-configuration` | Discovery — همه‌ی آدرس‌ها و قابلیت‌ها |
| `/.well-known/jwks` | کلیدهای عمومی امضا |
| `/connect/authorize` | ورود و صدور Code |
| `/connect/token` | تبدیل Code / Refresh Token به توکن |
| `/connect/userinfo` | اطلاعات کاربر با Bearer Token |
| `/connect/logout` | End Session (خروج) |

نمونه‌ی پاسخ discovery:

```powershell
curl.exe -s https://localhost:7001/.well-known/openid-configuration
```

## تست Client Credentials (بدون کاربر)

```powershell
$body = @{
  grant_type    = 'client_credentials'
  client_id     = 'service-client'
  client_secret = 'service-secret'
  scope         = 'api'
}
$token = Invoke-RestMethod -Method Post -Uri https://localhost:7001/connect/token -Body $body

# فراخوانی API با توکن ماشین
Invoke-RestMethod -Uri https://localhost:7003/identity -Headers @{ Authorization = "Bearer $($token.access_token)" }
```

## نکته‌های مهمی که در این پروژه یاد می‌گیری

### 1) پارامترهای OIDC در POST از body خوانده می‌شوند
OpenIddict (و اکثر سرورها) در درخواست `POST` پارامترهای OIDC را از **body**
می‌خوانند، نه query string. اگر فرم لاگین را به همان URL با متد POST بفرستی،
باید پارامترهای `client_id`، `redirect_uri`، `scope` و ... را به‌صورت
`<input type="hidden">` داخل فرم تکرار کنی. (در `Authorize.cshtml` و
`Logout.cshtml` همین کار انجام شده.)

### 2) Access Token به‌صورت پیش‌فرض JWE (رمزنگاری‌شده) است
OpenIddict به‌طور پیش‌فرض Access Token را **رمزنگاری** می‌کند
(`alg: RSA-OAEP`, `enc: A256CBC-HS512`). یک API جدا با JwtBearer نمی‌تواند
آن را بخواند و **401** می‌دهد. راه‌حل:

```csharp
options.DisableAccessTokenEncryption();
```

با این کار توکن یک JWS امضاشده (۳ بخشی) می‌شود که API می‌تواند با JWKS
اعتبارسنجی کند. (اگر امنیت بیشتری می‌خواهی، به‌جای JwtBearer از OpenIddict
Validation با Introspection استفاده کن.)

### 3) مسیر صفحه‌ی ورود باید دقیقاً `/connect/authorize` باشد
در حالت `EnableAuthorizationEndpointPassthrough()`، OpenIddict درخواست را
رد نمی‌کند و به پایپ‌لاین ASP.NET Core می‌سپارد. پس **باید** یک endpoint واقعی
روی همان مسیر وجود داشته باشد، وگرنه **404** می‌گیری:

```razor
@page "/connect/authorize"
```

### 4) تفکیک Claim ها با Destination
مشخص می‌کنی هر Claim در کدام توکن برود:

```csharp
claim.SetDestinations(new[]
{
    Destinations.AccessToken,   // access_token
    Destinations.IdentityToken, // id_token
});
```

- `sub` → هر دو توکن (الزام OIDC)
- `name` / `email` → هر دو
- `role` → فقط access_token (برای کنترل دسترسی API)

### 5) `aud` (Audience) و Resource
فراخوانی `principal.SetResources("api")` باعث می‌شود در access_token
`aud: "api"` قرار بگیرد. API هم با `options.Audience = "api"` همان را
اعتبارسنجی می‌کند. بدون این تطابق → 401.

## ساختار مهم فایل‌ها

```
src/AuthServer/
  Program.cs                 ← تنظیم OpenIddict، token/userinfo endpoint
  Data/SeedData.cs           ← ثبت Client ها و Scope ها
  ClaimsExtensions.cs        ← تعیین Destination هر Claim
  Pages/Authorize.cshtml(.cs)← صفحه ورود + صدور Code
  Pages/Logout.cshtml(.cs)   ← End Session
  Users/DemoUserStore.cs     ← کاربران تستی

src/MvcClient/
  Program.cs                 ← Cookie + OpenIdConnect (+ PKCE)
  Controllers/HomeController.cs ← نمایش Claim ها و فراخوانی API
  Models/JwtHelper.cs        ← Decode توکن فقط برای نمایش

src/Api/
  Program.cs                 ← JwtBearer + Authority + Audience
```

## برای محیط Production

- `AddDevelopmentSigningCertificate()` را با گواهی واقعی جایگزین کن
  (`AddSigningCertificate` / `AddEncryptionCertificate`).
- دیتابیس InMemory را با SQL Server/SQLite + Migration عوض کن
  (`UseOpenIddict()` + `dotnet ef migrations add`).
- Client Secret را هش‌شده و قابل چرخش نگه دار و PKCE را اجباری نگه دار.
- در HTTPS و پشت Reverse Proxy معتبر اجرا کن و `ForwardedHeaders` را تنظیم کن.
- Consent (صفحه‌ی رضایت) و محدودیت Scope را برای کلاینت‌های ثالث فعال کن.
- برای API های حساس، Introspection یا Token Exchange را در نظر بگیر.
