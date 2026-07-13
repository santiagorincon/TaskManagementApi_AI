using Microsoft.AspNetCore.Mvc;
using TaskManagementApi.Controllers;
using TaskManagementApi.Data;
using TaskManagementApi.DTOs;
using TaskManagementApi.Services;
using TaskManagementApi.Tests.TestHelpers;
using Xunit;

namespace TaskManagementApi.Tests.Controllers;

public class AuthControllerTests
{
    private static AuthController CreateController(AppDbContext context) =>
        new(context, new TokenService(TestSupport.BuildTestConfiguration()));

    [Fact]
    public async Task Register_CreatesUser_AndReturnsTokenWithCreated()
    {
        using var context = TestSupport.CreateInMemoryContext();
        var controller = CreateController(context);

        var dto = new RegisterDto { Name = "New User", Email = "newuser@example.com", Password = "Password123!" };

        var result = await controller.Register(dto);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<AuthResponseDto>(created.Value);

        Assert.False(string.IsNullOrWhiteSpace(response.Token));
        Assert.Equal("New User", response.Name);
        Assert.Equal("newuser@example.com", response.Email);
        Assert.True(response.UserId > 0);

        var savedUser = await context.Users.FindAsync(response.UserId);
        Assert.NotNull(savedUser);
        Assert.NotEqual("Password123!", savedUser!.PasswordHash); // never stored in plaintext
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenEmailAlreadyExists()
    {
        using var context = TestSupport.CreateInMemoryContext();
        var controller = CreateController(context);

        await controller.Register(new RegisterDto { Name = "First", Email = "dup@example.com", Password = "Password123!" });
        var second = await controller.Register(new RegisterDto { Name = "Second", Email = "dup@example.com", Password = "AnotherPass1" });

        Assert.IsType<BadRequestObjectResult>(second.Result);
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenModelStateInvalid()
    {
        using var context = TestSupport.CreateInMemoryContext();
        var controller = CreateController(context);
        controller.ModelState.AddModelError("Password", "Password is required.");

        var result = await controller.Register(new RegisterDto { Name = "X", Email = "x@example.com", Password = "" });

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task Login_ReturnsToken_ForValidCredentials()
    {
        using var context = TestSupport.CreateInMemoryContext();
        var controller = CreateController(context);
        await controller.Register(new RegisterDto { Name = "Login User", Email = "login@example.com", Password = "Password123!" });

        var result = await controller.Login(new LoginDto { Email = "login@example.com", Password = "Password123!" });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<AuthResponseDto>(ok.Value);
        Assert.False(string.IsNullOrWhiteSpace(response.Token));
        Assert.Equal("login@example.com", response.Email);
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized_ForWrongPassword()
    {
        using var context = TestSupport.CreateInMemoryContext();
        var controller = CreateController(context);
        await controller.Register(new RegisterDto { Name = "Login User", Email = "login2@example.com", Password = "Password123!" });

        var result = await controller.Login(new LoginDto { Email = "login2@example.com", Password = "WrongPassword" });

        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized_ForNonexistentEmail()
    {
        using var context = TestSupport.CreateInMemoryContext();
        var controller = CreateController(context);

        var result = await controller.Login(new LoginDto { Email = "ghost@example.com", Password = "Whatever123" });

        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }
}
