using System.Text.Json.Serialization;

namespace TaskManagementApi.Models;

/// <summary>
/// Basic User model. Assumed to already exist in the system;
/// included here as a minimal stub so tasks can reference an owner.
/// </summary>
public class User
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Salted/hashed password (PBKDF2). Never serialized back to clients.
    /// </summary>
    [JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;

    // Navigation property
    [JsonIgnore]
    public ICollection<TaskItem>? Tasks { get; set; }
}
