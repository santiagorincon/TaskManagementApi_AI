using Microsoft.AspNetCore.Mvc;
using TaskManagementApi.Controllers;
using TaskManagementApi.Data;
using TaskManagementApi.DTOs;
using TaskManagementApi.Models;
using TaskManagementApi.Tests.TestHelpers;
using Xunit;

namespace TaskManagementApi.Tests.Controllers;

public class TasksControllerTests
{
    private const int Alice = 1;
    private const int Bob = 2;

    private static (AppDbContext context, TasksController controller) CreateSut(int currentUserId)
    {
        var context = TestSupport.CreateInMemoryContext();

        // AppDbContext already seeds Alice (Id=1) and Bob (Id=2) via HasData/EnsureCreated.
        var controller = new TasksController(context);
        TestSupport.SetAuthenticatedUser(controller, currentUserId);

        return (context, controller);
    }

    // ---------- CreateTask ----------

    [Fact]
    public async Task CreateTask_DefaultsToCurrentUser_WhenUserIdNotProvided()
    {
        var (context, controller) = CreateSut(Alice);

        var result = await controller.CreateTask(new CreateTaskDto { Title = "My task" });

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var dto = Assert.IsType<TaskResponseDto>(created.Value);
        Assert.Equal(Alice, dto.UserId);

        context.Dispose();
    }

    [Fact]
    public async Task CreateTask_AssignsToSpecifiedUser_WhenUserIdProvided()
    {
        var (context, controller) = CreateSut(Alice);

        // Alice creates a task and explicitly assigns it to Bob.
        var result = await controller.CreateTask(new CreateTaskDto { Title = "Assigned to Bob", UserId = Bob });

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var dto = Assert.IsType<TaskResponseDto>(created.Value);
        Assert.Equal(Bob, dto.UserId);

        context.Dispose();
    }

    [Fact]
    public async Task CreateTask_ReturnsBadRequest_WhenAssignedUserDoesNotExist()
    {
        var (context, controller) = CreateSut(Alice);

        var result = await controller.CreateTask(new CreateTaskDto { Title = "Bad assignment", UserId = 9999 });

        Assert.IsType<BadRequestObjectResult>(result.Result);

        context.Dispose();
    }

    [Fact]
    public async Task CreateTask_ReturnsBadRequest_WhenModelStateInvalid()
    {
        var (context, controller) = CreateSut(Alice);
        controller.ModelState.AddModelError("Title", "Title is required.");

        var result = await controller.CreateTask(new CreateTaskDto { Title = "" });

        Assert.IsType<BadRequestObjectResult>(result.Result);

        context.Dispose();
    }

    // ---------- GetMyTasks (/api/tasks and /api/tasks/my) ----------

    [Fact]
    public async Task GetMyTasks_ReturnsOnlyCurrentUsersTasks()
    {
        var (context, controller) = CreateSut(Alice);
        await controller.CreateTask(new CreateTaskDto { Title = "Alice task 1" });
        await controller.CreateTask(new CreateTaskDto { Title = "Task for Bob", UserId = Bob });

        var result = await controller.GetMyTasks(status: null);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var tasks = Assert.IsAssignableFrom<IEnumerable<TaskResponseDto>>(ok.Value);
        Assert.Single(tasks);
        Assert.All(tasks, t => Assert.Equal(Alice, t.UserId));

        context.Dispose();
    }

    [Fact]
    public async Task GetMyTasks_FiltersByStatus_WhenProvided()
    {
        var (context, controller) = CreateSut(Alice);
        await controller.CreateTask(new CreateTaskDto { Title = "Pending one", Status = TaskStatusEnum.Pending });
        await controller.CreateTask(new CreateTaskDto { Title = "Done one", Status = TaskStatusEnum.Completed });

        var result = await controller.GetMyTasks(status: TaskStatusEnum.Completed);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var tasks = Assert.IsAssignableFrom<IEnumerable<TaskResponseDto>>(ok.Value);
        Assert.Single(tasks);
        Assert.Equal(TaskStatusEnum.Completed, tasks.Single().Status);

        context.Dispose();
    }

    // ---------- GetAllTasks (/api/tasks/all) ----------

    [Fact]
    public async Task GetAllTasks_ReturnsTasksAcrossAllUsers()
    {
        var (context, controller) = CreateSut(Alice);
        await controller.CreateTask(new CreateTaskDto { Title = "Alice task" });
        await controller.CreateTask(new CreateTaskDto { Title = "Bob task", UserId = Bob });

        var result = await controller.GetAllTasks(userId: null, status: null);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var tasks = Assert.IsAssignableFrom<IEnumerable<TaskResponseDto>>(ok.Value).ToList();
        Assert.Equal(2, tasks.Count);
        Assert.Contains(tasks, t => t.UserId == Alice);
        Assert.Contains(tasks, t => t.UserId == Bob);

        context.Dispose();
    }

    [Fact]
    public async Task GetAllTasks_FiltersByUserId_WhenProvided()
    {
        var (context, controller) = CreateSut(Alice);
        await controller.CreateTask(new CreateTaskDto { Title = "Alice task" });
        await controller.CreateTask(new CreateTaskDto { Title = "Bob task", UserId = Bob });

        var result = await controller.GetAllTasks(userId: Bob, status: null);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var tasks = Assert.IsAssignableFrom<IEnumerable<TaskResponseDto>>(ok.Value);
        Assert.Single(tasks);
        Assert.Equal(Bob, tasks.Single().UserId);

        context.Dispose();
    }

    [Fact]
    public async Task GetAllTasks_IsAccessible_ToAnyAuthenticatedUser_NotJustOwner()
    {
        // Bob (not the task owner) calls /all and should still see Alice's task.
        var (context, controller) = CreateSut(Alice);
        await controller.CreateTask(new CreateTaskDto { Title = "Alice task" });

        TestSupport.SetAuthenticatedUser(controller, Bob);
        var result = await controller.GetAllTasks(userId: null, status: null);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var tasks = Assert.IsAssignableFrom<IEnumerable<TaskResponseDto>>(ok.Value);
        Assert.Single(tasks);

        context.Dispose();
    }

    // ---------- GetTask (ownership) ----------

    [Fact]
    public async Task GetTask_ReturnsTask_WhenOwnedByCurrentUser()
    {
        var (context, controller) = CreateSut(Alice);
        var created = await controller.CreateTask(new CreateTaskDto { Title = "Owned task" });
        var taskId = ((TaskResponseDto)((CreatedAtActionResult)created.Result!).Value!).Id;

        var result = await controller.GetTask(taskId);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var dto = Assert.IsType<TaskResponseDto>(ok.Value);
        Assert.Equal(taskId, dto.Id);

        context.Dispose();
    }

    [Fact]
    public async Task GetTask_ReturnsForbidden_WhenNotOwnedByCurrentUser()
    {
        var (context, controller) = CreateSut(Alice);
        var created = await controller.CreateTask(new CreateTaskDto { Title = "Bob's task", UserId = Bob });
        var taskId = ((TaskResponseDto)((CreatedAtActionResult)created.Result!).Value!).Id;

        // Alice is still the logged-in user, but the task belongs to Bob.
        var result = await controller.GetTask(taskId);

        Assert.IsType<ForbidResult>(result.Result);

        context.Dispose();
    }

    [Fact]
    public async Task GetTask_ReturnsNotFound_WhenTaskDoesNotExist()
    {
        var (context, controller) = CreateSut(Alice);

        var result = await controller.GetTask(9999);

        Assert.IsType<NotFoundObjectResult>(result.Result);

        context.Dispose();
    }

    // ---------- UpdateTask ----------

    [Fact]
    public async Task UpdateTask_UpdatesFields_WhenOwnedByCurrentUser()
    {
        var (context, controller) = CreateSut(Alice);
        var created = await controller.CreateTask(new CreateTaskDto { Title = "Original" });
        var taskId = ((TaskResponseDto)((CreatedAtActionResult)created.Result!).Value!).Id;

        var result = await controller.UpdateTask(taskId, new UpdateTaskDto { Title = "Updated", Status = TaskStatusEnum.Completed });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var dto = Assert.IsType<TaskResponseDto>(ok.Value);
        Assert.Equal("Updated", dto.Title);
        Assert.Equal(TaskStatusEnum.Completed, dto.Status);
        Assert.NotNull(dto.UpdatedAt);

        context.Dispose();
    }

    [Fact]
    public async Task UpdateTask_ReassignsOwner_WhenUserIdProvided()
    {
        var (context, controller) = CreateSut(Alice);
        var created = await controller.CreateTask(new CreateTaskDto { Title = "Reassign me" });
        var taskId = ((TaskResponseDto)((CreatedAtActionResult)created.Result!).Value!).Id;

        var result = await controller.UpdateTask(taskId, new UpdateTaskDto { UserId = Bob });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var dto = Assert.IsType<TaskResponseDto>(ok.Value);
        Assert.Equal(Bob, dto.UserId);

        context.Dispose();
    }

    [Fact]
    public async Task UpdateTask_ReturnsBadRequest_WhenReassignedUserDoesNotExist()
    {
        var (context, controller) = CreateSut(Alice);
        var created = await controller.CreateTask(new CreateTaskDto { Title = "Task" });
        var taskId = ((TaskResponseDto)((CreatedAtActionResult)created.Result!).Value!).Id;

        var result = await controller.UpdateTask(taskId, new UpdateTaskDto { UserId = 9999 });

        Assert.IsType<BadRequestObjectResult>(result.Result);

        context.Dispose();
    }

    [Fact]
    public async Task UpdateTask_ReturnsForbidden_WhenNotOwnedByCurrentUser()
    {
        var (context, controller) = CreateSut(Alice);
        var created = await controller.CreateTask(new CreateTaskDto { Title = "Bob's task", UserId = Bob });
        var taskId = ((TaskResponseDto)((CreatedAtActionResult)created.Result!).Value!).Id;

        var result = await controller.UpdateTask(taskId, new UpdateTaskDto { Title = "Hijacked" });

        Assert.IsType<ForbidResult>(result.Result);

        context.Dispose();
    }

    [Fact]
    public async Task UpdateTask_ReturnsNotFound_WhenTaskDoesNotExist()
    {
        var (context, controller) = CreateSut(Alice);

        var result = await controller.UpdateTask(9999, new UpdateTaskDto { Title = "Ghost" });

        Assert.IsType<NotFoundObjectResult>(result.Result);

        context.Dispose();
    }

    // ---------- DeleteTask ----------

    [Fact]
    public async Task DeleteTask_RemovesTask_WhenOwnedByCurrentUser()
    {
        var (context, controller) = CreateSut(Alice);
        var created = await controller.CreateTask(new CreateTaskDto { Title = "To delete" });
        var taskId = ((TaskResponseDto)((CreatedAtActionResult)created.Result!).Value!).Id;

        var result = await controller.DeleteTask(taskId);

        Assert.IsType<NoContentResult>(result);
        Assert.Null(await context.Tasks.FindAsync(taskId));

        context.Dispose();
    }

    [Fact]
    public async Task DeleteTask_ReturnsForbidden_WhenNotOwnedByCurrentUser()
    {
        var (context, controller) = CreateSut(Alice);
        var created = await controller.CreateTask(new CreateTaskDto { Title = "Bob's task", UserId = Bob });
        var taskId = ((TaskResponseDto)((CreatedAtActionResult)created.Result!).Value!).Id;

        var result = await controller.DeleteTask(taskId);

        Assert.IsType<ForbidResult>(result);
        Assert.NotNull(await context.Tasks.FindAsync(taskId)); // untouched

        context.Dispose();
    }

    [Fact]
    public async Task DeleteTask_ReturnsNotFound_WhenTaskDoesNotExist()
    {
        var (context, controller) = CreateSut(Alice);

        var result = await controller.DeleteTask(9999);

        Assert.IsType<NotFoundObjectResult>(result);

        context.Dispose();
    }
}
