using Backend.Application.Helpers;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthHelper>();
        services.AddScoped<CategoryHelper>();

        return services;
    }
}
