using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TaskManagementApi.Models;
using TaskManagementApi.Services;
using TaskManagementApi.Tests.TestHelpers;
using Xunit;

namespace TaskManagementApi.Tests.Services;

public class TokenServiceTests
{
    private static User SampleUser() => new()
    {
        Id = 42,
        Name = "Ada Lovelace",
        Email = "ada@example.com",
        PasswordHash = "irrelevant-for-token-generation"
    };

    [Fact]
    public void GenerateToken_ReturnsNonEmptyTokenString()
    {
        var service = new TokenService(TestSupport.BuildTestConfiguration());

        var (token, _) = service.GenerateToken(SampleUser());

        Assert.False(string.IsNullOrWhiteSpace(token));
    }

    [Fact]
    public void GenerateToken_IncludesExpectedClaims()
    {
        var service = new TokenService(TestSupport.BuildTestConfiguration());
        var user = SampleUser();

        var (token, _) = service.GenerateToken(user);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        Assert.Equal(user.Id.ToString(), jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal(user.Name, jwt.Claims.First(c => c.Type == ClaimTypes.Name).Value);
        Assert.Equal(user.Email, jwt.Claims.First(c => c.Type == ClaimTypes.Email).Value);
    }

    [Fact]
    public void GenerateToken_SetsIssuerAndAudienceFromConfiguration()
    {
        var config = TestSupport.BuildTestConfiguration(issuer: "MyIssuer", audience: "MyAudience");
        var service = new TokenService(config);

        var (token, _) = service.GenerateToken(SampleUser());

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        Assert.Equal("MyIssuer", jwt.Issuer);
        Assert.Contains("MyAudience", jwt.Audiences);
    }

    [Fact]
    public void GenerateToken_SetsExpiryBasedOnConfiguredMinutes()
    {
        var config = TestSupport.BuildTestConfiguration(expiryMinutes: "15");
        var service = new TokenService(config);

        var before = DateTime.UtcNow;
        var (_, expiresAtUtc) = service.GenerateToken(SampleUser());
        var after = DateTime.UtcNow;

        Assert.InRange(expiresAtUtc, before.AddMinutes(15).AddSeconds(-5), after.AddMinutes(15).AddSeconds(5));
    }

    [Fact]
    public void GenerateToken_DefaultsExpiryTo60Minutes_WhenNotConfigured()
    {
        var config = TestSupport.BuildTestConfiguration(expiryMinutes: "not-a-number");
        var service = new TokenService(config);

        var before = DateTime.UtcNow;
        var (_, expiresAtUtc) = service.GenerateToken(SampleUser());

        Assert.InRange(expiresAtUtc, before.AddMinutes(60).AddSeconds(-5), before.AddMinutes(60).AddSeconds(5));
    }

    [Fact]
    public void GenerateToken_ThrowsWhenKeyIsMissing()
    {
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience"
            })
            .Build();

        var service = new TokenService(config);

        Assert.Throws<InvalidOperationException>(() => service.GenerateToken(SampleUser()));
    }
}
