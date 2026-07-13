using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TaskManagementApi.Data;

namespace TaskManagementApi.Tests.TestHelpers;

public static class TestSupport
{
    /// <summary>
    /// Creates a fresh, isolated InMemory AppDbContext (unique database per call)
    /// with model seeding (via HasData) applied, so tests don't collide with each other.
    /// </summary>
    public static AppDbContext CreateInMemoryContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    /// <summary>
    /// Builds an IConfiguration populated with the Jwt settings tests need.
    /// </summary>
    public static IConfiguration BuildTestConfiguration(
        string key = "this-is-a-test-signing-key-that-is-long-enough-1234567890",
        string issuer = "TestIssuer",
        string audience = "TestAudience",
        string expiryMinutes = "60")
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = key,
            ["Jwt:Issuer"] = issuer,
            ["Jwt:Audience"] = audience,
            ["Jwt:ExpiryMinutes"] = expiryMinutes
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }

    /// <summary>
    /// Builds a ClaimsPrincipal that mimics what ASP.NET Core would populate
    /// from a validated JWT for the given user id/name/email.
    /// </summary>
    public static ClaimsPrincipal BuildUserPrincipal(int userId, string name = "Test User", string email = "test@example.com")
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Email, email)
        }, authenticationType: "TestAuth");

        return new ClaimsPrincipal(identity);
    }

    /// <summary>
    /// Attaches an authenticated ControllerContext (HttpContext.User) for the given user id
    /// to a controller, so [Authorize]-scoped code (User.FindFirstValue, etc.) works in tests.
    /// </summary>
    public static void SetAuthenticatedUser(ControllerBase controller, int userId, string name = "Test User", string email = "test@example.com")
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = BuildUserPrincipal(userId, name, email)
            }
        };
    }
}
