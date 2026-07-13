using System.ComponentModel.DataAnnotations;
using TaskManagementApi.Models;

namespace TaskManagementApi.DTOs;

/// <summary>Payload for creating a new task.</summary>
public class CreateTaskDto
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    public TaskStatusEnum Status { get; set; } = TaskStatusEnum.Pending;

    public DateTime? DueDate { get; set; }

    /// <summary>
    /// Optional. The user this task should belong to. If omitted, the task is
    /// assigned to the currently authenticated user. If provided, it must
    /// reference an existing user — this lets a logged-in caller create a
    /// task on behalf of another user.
    /// </summary>
    public int? UserId { get; set; }
}

/// <summary>Payload for updating an existing task. All fields optional (partial update via PATCH-like semantics on PUT).</summary>
public class UpdateTaskDto
{
    [MaxLength(200)]
    public string? Title { get; set; }

    [MaxLength(2000)]
    public string? Description { get; set; }

    public TaskStatusEnum? Status { get; set; }

    public DateTime? DueDate { get; set; }

    /// <summary>
    /// Optional. Reassign the task to a different (existing) user.
    /// </summary>
    public int? UserId { get; set; }
}

/// <summary>Shape returned to clients.</summary>
public class TaskResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskStatusEnum Status { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int UserId { get; set; }

    public static TaskResponseDto FromEntity(TaskItem task) => new()
    {
        Id = task.Id,
        Title = task.Title,
        Description = task.Description,
        Status = task.Status,
        DueDate = task.DueDate,
        CreatedAt = task.CreatedAt,
        UpdatedAt = task.UpdatedAt,
        UserId = task.UserId
    };
}
