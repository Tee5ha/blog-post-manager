using BlogManager.Application.Assist;
using BlogManager.Application.Auth;
using BlogManager.Application.Posts;
using BlogManager.Application.Profiles;
using BlogManager.Application.Reading;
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
        services.AddScoped<IReadingService, ReadingService>();
        services.AddScoped<IProfileService, ProfileService>();
        return services;
    }
}
