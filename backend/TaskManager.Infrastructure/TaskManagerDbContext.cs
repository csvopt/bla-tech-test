using Microsoft.EntityFrameworkCore;
using TaskManager.Domain;

namespace TaskManager.Infrastructure;

/// <summary>Provides EF Core access to Task Manager persistence.</summary>
/// <param name="options">The configured database context options.</param>
public sealed class TaskManagerDbContext(DbContextOptions<TaskManagerDbContext> options) : DbContext(options)
{
    /// <summary>Gets the persisted tasks.</summary>
    public DbSet<TaskItem> Tasks
    {
        get
        {
            return Set<TaskItem>();
        }
    }

    /// <summary>Gets the persisted users.</summary>
    public DbSet<User> Users
    {
        get
        {
            return Set<User>();
        }
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();
        user.ToTable("Users");
        user.HasKey(x => x.Id);
        user.Property(x => x.Name)
            .HasMaxLength(100)
            .IsRequired();
        user.Property(x => x.Email)
            .HasMaxLength(320)
            .IsRequired();
        user.Property(x => x.PasswordHash)
            .HasMaxLength(1000)
            .IsRequired();
        user.HasIndex(x => x.Email)
            .IsUnique();

        var task = modelBuilder.Entity<TaskItem>();
        task.ToTable("Tasks");
        task.HasKey(x => x.Id);
        task.Property(x => x.Title)
            .HasMaxLength(200)
            .IsRequired();
        task.Property(x => x.Description).HasMaxLength(2000);
        task.Property(x => x.UserId).IsRequired();
        task.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        task.HasIndex(x => x.UserId);
        task.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
