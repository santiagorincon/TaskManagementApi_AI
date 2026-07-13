using Microsoft.AspNetCore.Mvc;
using TaskManagementApi.Controllers;
using TaskManagementApi.Models;
using TaskManagementApi.Tests.TestHelpers;
using Xunit;

namespace TaskManagementApi.Tests.Controllers;

public class UsersControllerTests
{
    [Fact]
    public async Task GetUsers_ReturnsSeededUsers()
    {
        using var context = TestSupport.CreateInMemoryContext();
        var controller = new UsersController(context);
        TestSupport.SetAuthenticatedUser(controller, 1);

        var result = await controller.GetUsers();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var users = Assert.IsAssignableFrom<IEnumerable<User>>(ok.Value);
        Assert.True(users.Count() >= 2); // Alice + Bob seeded
    }

    [Fact]
    public async Task GetUser_ReturnsUser_WhenExists()
    {
        using var context = TestSupport.CreateInMemoryContext();
        var controller = new UsersController(context);
        TestSupport.SetAuthenticatedUser(controller, 1);

        var result = await controller.GetUser(1);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var user = Assert.IsType<User>(ok.Value);
        Assert.Equal(1, user.Id);
    }

    [Fact]
    public async Task GetUser_ReturnsNotFound_WhenMissing()
    {
        using var context = TestSupport.CreateInMemoryContext();
        var controller = new UsersController(context);
        TestSupport.SetAuthenticatedUser(controller, 1);

        var result = await controller.GetUser(9999);

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }
}
