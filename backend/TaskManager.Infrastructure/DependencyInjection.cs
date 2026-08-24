using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.Application;

namespace TaskManager.Infrastructure;

/// <summary>Registers Infrastructure-layer services.</summary>
public static class DependencyInjection
{
    /// <summary>Adds EF Core and the task repository.</summary>
    /// <param name="services">The dependency injection service collection.</param>
    /// <param name="connectionString">The PostgreSQL database connection string.</param>
    /// <returns>The same service collection for additional registrations.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<TaskManagerDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAccessTokenService, JwtAccessTokenService>();
        services.AddScoped<DemoDataSeeder>();
        return services;
    }
}
