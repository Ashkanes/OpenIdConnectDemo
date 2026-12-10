using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AuthServer.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();

        var applications = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        var scopes = scope.ServiceProvider.GetRequiredService<IOpenIddictScopeManager>();

        // ----- Scope سفارشی برای API -----
        // «api» یک scope سفارشی است؛ هر scope می‌تواند به یک یا چند Resource
        // (audience) متصل باشد. اینجا Resource با نام «api» تعریف می‌کنیم تا
        // claim «aud» در Access Token قرار بگیرد.
        if (await scopes.FindByNameAsync("api") is null)
        {
            await scopes.CreateAsync(new OpenIddictScopeDescriptor
            {
                Name = "api",
                DisplayName = "Demo API",
                Resources = { "api" }
            });
        }

        // ----- کلاینت MVC (Authorization Code + PKCE + Refresh Token) -----
        if (await applications.FindByClientIdAsync("mvc-client") is null)
        {
            await applications.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = "mvc-client",
                ClientSecret = "mvc-secret",   // در حالت واقعی یک Secret قوی و چرخشی
                DisplayName = "MVC Client (Authorization Code + PKCE)",
                ConsentType = ConsentTypes.Implicit,
                RedirectUris = { new Uri("https://localhost:7002/signin-oidc") },
                PostLogoutRedirectUris = { new Uri("https://localhost:7002/signout-callback-oidc") },
                Permissions =
                {
                    Permissions.Endpoints.Authorization,
                    Permissions.Endpoints.Token,
                    Permissions.Endpoints.EndSession,
                    Permissions.ResponseTypes.Code,
                    Permissions.GrantTypes.AuthorizationCode,
                    Permissions.GrantTypes.RefreshToken,
                    Permissions.Scopes.Email,
                    Permissions.Scopes.Profile,
                    Permissions.Prefixes.Scope + "api",
                    Permissions.Prefixes.Scope + "offline_access",
                },
                Requirements =
                {
                    // این کلاینت حتماً باید از PKCE استفاده کند
                    Requirements.Features.ProofKeyForCodeExchange
                }
            });
        }

        // ----- کلاینت ماشین به ماشین (Client Credentials) -----
        if (await applications.FindByClientIdAsync("service-client") is null)
        {
            await applications.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = "service-client",
                ClientSecret = "service-secret",
                DisplayName = "Service Client (Client Credentials)",
                Permissions =
                {
                    Permissions.Endpoints.Token,
                    Permissions.GrantTypes.ClientCredentials,
                    Permissions.Prefixes.Scope + "api",
                }
            });
        }
    }
}
