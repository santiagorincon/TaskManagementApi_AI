using Microsoft.EntityFrameworkCore;
using TaskManagementApi.Models;
using TaskManagementApi.Services;

namespace TaskManagementApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.User)
            .WithMany(u => u.Tasks)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Seed a couple of users (both with password "Password123!") so the API
        // can be exercised immediately via POST /api/auth/login.
        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = 1,
                Name = "Alice Johnson",
                Email = "alice@example.com",
                PasswordHash = PasswordHasher.Hash("Password123!")
            },
            new User
            {
                Id = 2,
                Name = "Bob Smith",
                Email = "bob@example.com",
                PasswordHash = PasswordHasher.Hash("Password123!")
            }
        );
    }
}
