using BlogManager.Application.Assist;
using BlogManager.Application.Auth;
using BlogManager.Application.Posts;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace BlogManager.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<SavePostRequestValidator>(ServiceLifetime.Singleton, includeInternalTypes: true);
        services.AddScoped<IPostService, PostService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAssistService, AssistService>();
        return services;
    }
}
