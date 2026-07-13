using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManagementApi.Data;
using TaskManagementApi.DTOs;
using TaskManagementApi.Models;

namespace TaskManagementApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize] // Every action in this controller requires a valid JWT.
public class TasksController : ControllerBase
{
    private readonly AppDbContext _context;

    public TasksController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Resolves the authenticated user's id from the JWT's NameIdentifier claim.
    /// </summary>
    private int CurrentUserId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Token is missing the user id claim."));

    /// <summary>
    /// Get tasks belonging to the currently authenticated user.
    /// Optionally filter by status.
    /// </summary>
    [HttpGet]
    [HttpGet("my")]
    [ProducesResponseType(typeof(IEnumerable<TaskResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TaskResponseDto>>> GetMyTasks([FromQuery] TaskStatusEnum? status)
    {
        var query = _context.Tasks.Where(t => t.UserId == CurrentUserId);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        var tasks = await query
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => TaskResponseDto.FromEntity(t))
            .ToListAsync();

        return Ok(tasks);
    }

    /// <summary>
    /// Get tasks for every user in the system. Requires authentication, but is
    /// not scoped to the caller — useful for admin/overview style views.
    /// Optionally filter by userId and/or status.
    /// </summary>
    [HttpGet("all")]
    [ProducesResponseType(typeof(IEnumerable<TaskResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TaskResponseDto>>> GetAllTasks(
        [FromQuery] int? userId,
        [FromQuery] TaskStatusEnum? status)
    {
        var query = _context.Tasks.AsQueryable();

        if (userId.HasValue)
            query = query.Where(t => t.UserId == userId.Value);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        var tasks = await query
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => TaskResponseDto.FromEntity(t))
            .ToListAsync();

        return Ok(tasks);
    }

    /// <summary>
    /// Get a single task by id. Only the owning user may view it.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TaskResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponseDto>> GetTask(int id)
    {
        var task = await _context.Tasks.FindAsync(id);

        if (task is null)
            return NotFound(new { message = $"Task with id {id} was not found." });

        if (task.UserId != CurrentUserId)
            return Forbid();

        return Ok(TaskResponseDto.FromEntity(task));
    }

    /// <summary>
    /// Create a new task. Defaults to the currently authenticated user, but can
    /// be created for another user by supplying <c>userId</c> in the body.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(TaskResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskResponseDto>> CreateTask([FromBody] CreateTaskDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var targetUserId = CurrentUserId;

        if (dto.UserId.HasValue)
        {
            var targetExists = await _context.Users.AnyAsync(u => u.Id == dto.UserId.Value);
            if (!targetExists)
                return BadRequest(new { message = $"User with id {dto.UserId} does not exist." });

            targetUserId = dto.UserId.Value;
        }

        var task = new TaskItem
        {
            Title = dto.Title,
            Description = dto.Description,
            Status = dto.Status,
            DueDate = dto.DueDate,
            UserId = targetUserId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        var response = TaskResponseDto.FromEntity(task);
        return CreatedAtAction(nameof(GetTask), new { id = task.Id }, response);
    }

    /// <summary>
    /// Update an existing task. Only the owning user may update it.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(TaskResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponseDto>> UpdateTask(int id, [FromBody] UpdateTaskDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var task = await _context.Tasks.FindAsync(id);
        if (task is null)
            return NotFound(new { message = $"Task with id {id} was not found." });

        if (task.UserId != CurrentUserId)
            return Forbid();

        if (dto.Title is not null)
            task.Title = dto.Title;

        if (dto.Description is not null)
            task.Description = dto.Description;

        if (dto.Status.HasValue)
            task.Status = dto.Status.Value;

        if (dto.DueDate.HasValue)
            task.DueDate = dto.DueDate.Value;

        if (dto.UserId.HasValue && dto.UserId.Value != task.UserId)
        {
            var targetExists = await _context.Users.AnyAsync(u => u.Id == dto.UserId.Value);
            if (!targetExists)
                return BadRequest(new { message = $"User with id {dto.UserId} does not exist." });

            task.UserId = dto.UserId.Value;
        }

        task.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(TaskResponseDto.FromEntity(task));
    }

    /// <summary>
    /// Delete a task. Only the owning user may delete it.
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var task = await _context.Tasks.FindAsync(id);
        if (task is null)
            return NotFound(new { message = $"Task with id {id} was not found." });

        if (task.UserId != CurrentUserId)
            return Forbid();

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
