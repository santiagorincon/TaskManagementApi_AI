namespace TaskManagementApi.Models;

/// <summary>
/// Represents the current state of a task.
/// Named TaskStatusEnum to avoid collision with System.Threading.Tasks.TaskStatus.
/// </summary>
public enum TaskStatusEnum
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Cancelled = 3
}
