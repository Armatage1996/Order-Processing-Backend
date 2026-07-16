using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace OrderProcessing.BuildingBlocks.Security;

public sealed class ServiceTokenProvider : IServiceTokenProvider
{
    private readonly JwtOptions _options;

    public ServiceTokenProvider(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public string CreateToken(params string[] scopes)
    {
        if (string.IsNullOrWhiteSpace(_options.SigningKey))
        {
            throw new InvalidOperationException("Service tokens require a configured signing key.");
        }

        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims:
            [
                new Claim("sub", "orders-service"),
                new Claim("scope", string.Join(' ', scopes))
            ],
            notBefore: now,
            expires: now.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
