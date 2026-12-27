using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RequestHub.Application.Auth;
using RequestHub.Domain.Entities;
using RequestHub.Infrastructure.Auth;

namespace RequestHub.UnitTests.Auth;

public class TokenServiceTests
{
    private const string Key = "unit-test-signing-key-that-is-long-enough-123456";

    private static JwtSettings Settings(string key = Key) => new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SecretKey = key,
        AccessTokenMinutes = 15,
        RefreshTokenDays = 7
    };

    private static TokenService CreateService(JwtSettings settings) =>
        new(Options.Create(settings));

    private static User TestUser() => new() { Id = 1002, Email = "admin@requesthub.local" };

    [Fact]
    public void CreateAccessToken_ContainsExpectedClaims()
    {
        var service = CreateService(Settings());

        var token = service.CreateAccessToken(TestUser(), new List<string> { "Admin" });

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);
        Assert.Equal("test-issuer", jwt.Issuer);
        Assert.Contains("test-audience", jwt.Audiences);
        Assert.Equal("1002", jwt.GetClaim("sub").Value);
        Assert.Equal("admin@requesthub.local", jwt.GetClaim("email").Value);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin");
    }

    [Fact]
    public void CreateAccessToken_ExpiresInAboutFifteenMinutes()
    {
        var service = CreateService(Settings());

        var token = service.CreateAccessToken(TestUser(), new List<string> { "Admin" });

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);
        Assert.InRange(jwt.ValidTo, DateTime.UtcNow.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));
    }

    [Fact]
    public async Task CreateAccessToken_IsSignedWithTheConfiguredKey()
    {
        var service = CreateService(Settings());
        var token = service.CreateAccessToken(TestUser(), new List<string> { "Admin" });

        var right = await ValidateAsync(token, Key);
        var wrong = await ValidateAsync(token, "a-completely-different-key-that-is-also-long-123");

        Assert.True(right.IsValid);
        Assert.False(wrong.IsValid);
    }

    [Fact]
    public void Constructor_WithShortKey_Throws()
    {
        var settings = Settings(key: "too-short");

        Assert.Throws<ArgumentException>(() => CreateService(settings));
    }

    private static Task<TokenValidationResult> ValidateAsync(string token, string key) =>
        new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = "test-issuer",
            ValidAudience = "test-audience",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
        });
}