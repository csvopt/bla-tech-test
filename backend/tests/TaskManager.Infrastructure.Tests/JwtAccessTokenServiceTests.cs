using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using TaskManager.Domain;
using Xunit;

namespace TaskManager.Infrastructure.Tests;

/// <summary>Tests JWT creation and cryptographic validation.</summary>
public sealed class JwtAccessTokenServiceTests
{
    /// <summary>Verifies that generated tokens validate and contain the user identifier.</summary>
    [Fact]
    public void Create_GeneratesValidTokenWithUserIdClaim()
    {
        var options = new JwtOptions
        {
            Issuer = "TaskManager.Tests",
            Audience = "TaskManager.Tests",
            Key = "test-signing-key-that-is-long-enough-for-hmac-sha256",
            ExpirationMinutes = 30
        };
        var service = new JwtAccessTokenService(
            Options.Create(options),
            TimeProvider.System);
        var user = new User("Test User", "user@example.com");
        user.SetPasswordHash("hash");

        var accessToken = service.Create(user);
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(
            accessToken.Token,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = options.Issuer,
                ValidateAudience = true,
                ValidAudience = options.Audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key)),
                ClockSkew = TimeSpan.Zero
            },
            out _);

        Assert.Equal(user.Id.ToString(), principal.FindFirstValue(ClaimTypes.NameIdentifier));
    }
}
