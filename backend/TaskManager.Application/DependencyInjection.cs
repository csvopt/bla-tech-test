using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using TaskManager.Domain;

namespace TaskManager.Application;

/// <summary>Registers Application-layer services.</summary>
public static class DependencyInjection
{
    /// <summary>Adds task use cases and their supporting services.</summary>
    /// <param name="services">The dependency injection service collection.</param>
    /// <returns>The same service collection for additional registrations.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<TaskService>();
        services.AddScoped<AuthenticationService>();
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        return services;
    }
}
