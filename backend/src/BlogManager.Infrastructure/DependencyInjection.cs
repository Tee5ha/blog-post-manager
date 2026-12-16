using BlogManager.Application.Assist;
using BlogManager.Application.Auth;
using BlogManager.Application.Common;
using BlogManager.Application.Posts;
using BlogManager.Application.Reading;
using BlogManager.Infrastructure.Assist;
using BlogManager.Infrastructure.Auth;
using BlogManager.Infrastructure.Persistence;
using BlogManager.Infrastructure.Persistence.Repositories;
using BlogManager.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BlogManager.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Blog")
            ?? throw new InvalidOperationException("Connection string 'Blog' is not configured.");

        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IPostRepository, PostRepository>();
        services.AddScoped<ITagRepository, TagRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IReadingRepository, ReadingRepository>();
        services.AddScoped<DataSeeder>();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddContentAssistant(configuration);

        return services;
    }

    private static void AddContentAssistant(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(AiOptions.SectionName);
        services.Configure<AiOptions>(section);
        services.AddSingleton<HeuristicContentAssistant>();

        var ai = section.Get<AiOptions>() ?? new AiOptions();
        if (!ai.UsesAnthropic)
        {
            services.AddSingleton<IContentAssistant>(sp => sp.GetRequiredService<HeuristicContentAssistant>());
            return;
        }

        services.AddHttpClient<IContentAssistant, LlmContentAssistant>(client => client.BaseAddress = ai.BaseAddress)
            .AddStandardResilienceHandler(resilience =>
            {
                resilience.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(ai.TimeoutSeconds);
                resilience.AttemptTimeout.Timeout = TimeSpan.FromSeconds(ai.TimeoutSeconds);
                resilience.Retry.MaxRetryAttempts = 1;
                resilience.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(ai.TimeoutSeconds * 3);
            });
    }
}
