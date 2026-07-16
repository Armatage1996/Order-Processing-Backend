using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace OrderProcessing.BuildingBlocks.Security;

public static class SecurityServiceCollectionExtensions
{
    public static IServiceCollection AddOrderProcessingSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetRequiredSection(JwtOptions.SectionName);
        var jwtOptions = section.Get<JwtOptions>()
            ?? throw new InvalidOperationException("JWT configuration is missing.");

        Validate(jwtOptions);

        services.AddOptions<JwtOptions>()
            .Bind(section)
            .Validate(options => IsValid(options), "JWT configuration is invalid.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options => ConfigureBearer(options, jwtOptions));
        services.AddSingleton<IServiceTokenProvider, ServiceTokenProvider>();

        // Secure new endpoints by default. Public endpoints opt out with AllowAnonymous.
        var fallbackPolicy = new AuthorizationPolicyBuilder(
                JwtBearerDefaults.AuthenticationScheme)
            .RequireAuthenticatedUser()
            .Build();

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(fallbackPolicy)
            .AddPolicy(
                AuthorizationPolicies.InventoryRead,
                policy => ConfigureScopePolicy(policy, AuthorizationPolicies.InventoryRead))
            .AddPolicy(
                AuthorizationPolicies.InventoryWrite,
                policy => ConfigureScopePolicy(policy, AuthorizationPolicies.InventoryWrite))
            .AddPolicy(
                AuthorizationPolicies.OrdersWrite,
                policy => ConfigureScopePolicy(policy, AuthorizationPolicies.OrdersWrite))
            .AddPolicy(
                AuthorizationPolicies.PaymentsProcess,
                policy => ConfigureScopePolicy(policy, AuthorizationPolicies.PaymentsProcess));

        return services;
    }

    private static void ConfigureBearer(
        JwtBearerOptions options,
        JwtOptions jwtOptions)
    {
        options.RequireHttpsMetadata = jwtOptions.RequireHttpsMetadata;
        options.MapInboundClaims = false;
        options.SaveToken = false;

        if (!string.IsNullOrWhiteSpace(jwtOptions.Authority))
        {
            // Production can use an external identity provider.
            options.Authority = jwtOptions.Authority;
            options.Audience = jwtOptions.Audience;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                NameClaimType = "sub",
                RoleClaimType = "role"
            };

            return;
        }

        // Local development uses the configured signing key.
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    }

    private static void ConfigureScopePolicy(
        AuthorizationPolicyBuilder policy,
        string requiredScope)
    {
        policy.RequireAuthenticatedUser();

        policy.RequireAssertion(context =>
            context.User.FindAll("scope")
                .SelectMany(claim => claim.Value.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries))
                .Contains(requiredScope, StringComparer.Ordinal));
    }

    private static void Validate(JwtOptions options)
    {
        if (!IsValid(options))
        {
            throw new InvalidOperationException(
                "Configure Jwt:Audience and either Jwt:Authority or both Jwt:Issuer and a signing key of at least 32 bytes.");
        }
    }

    private static bool IsValid(JwtOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(options.Authority))
        {
            return Uri.TryCreate(options.Authority, UriKind.Absolute, out _);
        }

        return !string.IsNullOrWhiteSpace(options.Issuer)
            && Encoding.UTF8.GetByteCount(options.SigningKey) >= 32;
    }
}
