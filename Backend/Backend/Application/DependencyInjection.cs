using Backend.Application.Helpers;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthHelper>();
        services.AddScoped<CategoryHelper>();
        services.AddScoped<ChannelHelper>();
        services.AddScoped<CommentHelper>();
        services.AddScoped<UserHelper>();
        services.AddScoped<VideoHelper>();
        services.AddScoped<VideoReactionHelper>();

        return services;
    }
}
