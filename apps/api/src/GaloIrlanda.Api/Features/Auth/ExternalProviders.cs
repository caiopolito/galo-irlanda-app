using System.Text.Json;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Integrations.Apple;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace GaloIrlanda.Api.Features.Auth;

public sealed class GoogleSignInOptions
{
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }

    public bool IsConfigured => !string.IsNullOrEmpty(ClientId) && !string.IsNullOrEmpty(ClientSecret);
}

public sealed class AppleSignInOptions
{
    /// <summary>Services ID do site (o <c>client_id</c>).</summary>
    public string? ServiceId { get; set; }
    public string? TeamId { get; set; }
    public string? KeyId { get; set; }
    /// <summary>A chave <c>.p8</c> (PEM, ou o arquivo em base64). Segredo.</summary>
    public string? PrivateKey { get; set; }

    public bool IsConfigured => !string.IsNullOrEmpty(ServiceId) && !string.IsNullOrEmpty(TeamId)
        && !string.IsNullOrEmpty(KeyId) && !string.IsNullOrEmpty(PrivateKey);
}

/// <summary>Quais botões de entrada estão ligados.</summary>
public sealed record SignInProviders(bool Google, bool Apple)
{
    public bool Has(string provider) =>
        (provider == ExternalProviders.Google && Google) || (provider == ExternalProviders.Apple && Apple);
}

/// <summary>
/// Entrar com Google e Apple (ADR 0039): OpenID Connect com o handler do ASP.NET, que cuida de state, nonce e
/// validação do token. Sem configuração, o provedor nem é registrado. As rotas ficam fora de <c>/api</c>,
/// porque quem volta é o navegador vindo do provedor, sem o header anti-CSRF.
/// </summary>
public static class ExternalProviders
{
    public const string Google = "google";
    public const string Apple = "apple";

    private const string ReturnToKey = "galo.returnTo";
    private const string LocaleKey = "galo.locale";
    private const string NameKey = "galo.name";
    private const string RefreshTokenKey = "galo.refreshToken";

    public static string CallbackPath(string provider) => $"/auth/{provider}/callback";

    public static AuthenticationProperties Properties(string? returnTo, string locale)
    {
        var properties = new AuthenticationProperties { IsPersistent = true };
        if (ReturnPath.IsLocal(returnTo)) properties.Items[ReturnToKey] = returnTo;
        properties.Items[LocaleKey] = locale;
        return properties;
    }

    public static IServiceCollection AddExternalSignIn(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var google = configuration.GetSection("Auth:Google").Get<GoogleSignInOptions>() ?? new();
        var apple = configuration.GetSection("Auth:Apple").Get<AppleSignInOptions>() ?? new();
        services.AddSingleton(new SignInProviders(google.IsConfigured, apple.IsConfigured));
        services.AddScoped<ExternalSignIn>();
        // O app (ADR 0040) não usa segredo nem as rotas abaixo: só confere o id_token.
        services.AddSingleton<IProviderKeys, PublishedProviderKeys>();
        services.AddScoped<NativeIdTokens>();
        services.AddHttpClient<IAppleTokens, AppleTokens>(client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddScoped<AppleAccess>();

        var authentication = new AuthenticationBuilder(services);
        if (google.IsConfigured)
        {
            authentication.AddOpenIdConnect(Google, options =>
            {
                Common(options, Google, configuration);
                options.Authority = "https://accounts.google.com";
                options.ClientId = google.ClientId;
                options.ClientSecret = google.ClientSecret;
                options.Scope.Add("profile");
                options.UsePkce = true;
                // Volta por GET: o cookie de correlação pode ser Lax e funciona em http://localhost.
                options.ResponseMode = OpenIdConnectResponseMode.Query;
                Cookies(options, SameSiteMode.Lax,
                    environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always);
            });
        }

        if (apple.IsConfigured)
        {
            authentication.AddOpenIdConnect(Apple, options =>
            {
                Common(options, Apple, configuration);
                options.Authority = AppleClientSecret.Audience;
                options.ClientId = apple.ServiceId;
                options.Scope.Add("name");
                options.UsePkce = false;
                // Pedir nome ou e-mail obriga a volta por POST de outro site: o cookie precisa ser None.
                options.ResponseMode = OpenIdConnectResponseMode.FormPost;
                Cookies(options, SameSiteMode.None, CookieSecurePolicy.Always);
                options.Events.OnAuthorizationCodeReceived = context =>
                {
                    context.TokenEndpointRequest!.ClientSecret = AppleClientSecret.Create(
                        apple.TeamId!, apple.ServiceId!, apple.KeyId!, apple.PrivateKey!, DateTimeOffset.UtcNow);
                    // A Apple manda o nome só na primeira vez, fora do token.
                    if (AppleName(context.ProtocolMessage.GetParameter("user")) is { } name)
                        context.Properties!.Items[NameKey] = name;
                    return Task.CompletedTask;
                };
                // Guardado depois, quando já se sabe de quem é a conta (para revogar na exclusão, ADR 0041).
                options.Events.OnTokenResponseReceived = context =>
                {
                    context.HttpContext.Items[RefreshTokenKey] = context.TokenEndpointResponse.RefreshToken;
                    return Task.CompletedTask;
                };
            });
        }

        return services;
    }

    private static void Common(OpenIdConnectOptions options, string provider, IConfiguration configuration)
    {
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.CallbackPath = CallbackPath(provider);
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.MapInboundClaims = false;
        options.SaveTokens = false;
        options.GetClaimsFromUserInfoEndpoint = false;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("email");

        options.Events.OnRedirectToIdentityProvider = context =>
        {
            // Atrás do proxy do Fly o pedido chega em http: o endereço de volta vem da configuração.
            context.ProtocolMessage.RedirectUri = $"{configuration["Auth:PublicApiUrl"]}{CallbackPath(provider)}";
            return Task.CompletedTask;
        };
        options.Events.OnTicketReceived = context => SignInAsync(context, provider, configuration);
        options.Events.OnRemoteFailure = context =>
        {
            // Inclui quem desistiu na tela do provedor.
            context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>()
                .LogWarning(context.Failure, "Entrada por {Provider} não concluída", provider);
            context.Response.Redirect(SignInPage(configuration, context.Properties, error: "external"));
            context.HandleResponse();
            return Task.CompletedTask;
        };
    }

    private static void Cookies(OpenIdConnectOptions options, SameSiteMode sameSite, CookieSecurePolicy secure)
    {
        options.CorrelationCookie.SameSite = options.NonceCookie.SameSite = sameSite;
        options.CorrelationCookie.SecurePolicy = options.NonceCookie.SecurePolicy = secure;
    }

    private static async Task SignInAsync(TicketReceivedContext context, string provider, IConfiguration configuration)
    {
        var claims = context.Principal!;
        var identity = ExternalIdentity.From(
            provider, claims.FindFirst("sub")!.Value, claim => claims.FindFirst(claim)?.Value,
            context.Properties?.Items.TryGetValue(NameKey, out var appleName) == true ? appleName : null);

        var result = await context.HttpContext.RequestServices.GetRequiredService<ExternalSignIn>()
            .RunAsync(identity, Item(context.Properties, LocaleKey) ?? Languages.Portuguese, context.HttpContext.RequestAborted);

        if (result.User is not { } user)
        {
            context.Response.Redirect(SignInPage(configuration, context.Properties, result.Error!.Value.ToString().ToLowerInvariant()));
        }
        else
        {
            if (context.HttpContext.Items[RefreshTokenKey] is string refreshToken)
            {
                await context.HttpContext.RequestServices.GetRequiredService<AppleAccess>().KeepAsync(
                    user.Id, configuration["Auth:Apple:ServiceId"]!, refreshToken, context.HttpContext.RequestAborted);
            }
            await context.HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                UserPrincipal.Create(user.Id, user.DisplayName, user.Roles.Select(r => r.Role)),
                new AuthenticationProperties { IsPersistent = true });
            // Conta nova sem destino certo cai no perfil, onde falta o telefone.
            var returnTo = Item(context.Properties, ReturnToKey) ?? (result.Created ? "/account" : null);
            context.Response.Redirect(SignInPage(configuration, context.Properties, returnTo: returnTo));
        }
        context.HandleResponse();
    }

    /// <summary>A página de entrada do site, que leva quem já tem sessão para o destino.</summary>
    private static string SignInPage(
        IConfiguration configuration, AuthenticationProperties? properties, string? error = null, string? returnTo = null)
    {
        returnTo ??= error is null ? null : Item(properties, ReturnToKey);
        var query = new List<string>();
        if (error is not null) query.Add($"error={error}");
        if (returnTo is not null) query.Add($"returnTo={Uri.EscapeDataString(returnTo)}");
        var page = Languages.Path(Item(properties, LocaleKey) ?? Languages.Portuguese, "/sign-in");
        return $"{configuration["Site:PublicUrl"]}{page}{(query.Count == 0 ? "" : "?" + string.Join('&', query))}";
    }

    private static string? Item(AuthenticationProperties? properties, string key) =>
        properties?.Items.TryGetValue(key, out var value) == true ? value : null;

    private static string? AppleName(string? json)
    {
        if (string.IsNullOrEmpty(json) || json.Length > 2000) return null;
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("name", out var name)) return null;
            var parts = new[] { "firstName", "lastName" }
                .Select(p => name.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null)
                .Where(v => !string.IsNullOrWhiteSpace(v));
            var full = string.Join(' ', parts);
            return full.Length == 0 ? null : full;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
