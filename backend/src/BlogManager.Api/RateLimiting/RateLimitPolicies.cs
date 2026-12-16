using System.Globalization;
using System.Threading.RateLimiting;
using BlogManager.Infrastructure.Auth;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace BlogManager.Api.RateLimiting;

internal sealed class RateLimitSettings
{
    public const string SectionName = "RateLimiting";

    public int WindowSeconds { get; set; } = 60;

    public int AuthPermitLimit { get; set; } = 10;

    public int WritePermitLimit { get; set; } = 60;

    public int AssistPermitLimit { get; set; } = 10;
}

internal static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string Writes = "writes";
    public const string Assist = "assist";

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RateLimitSettings>(configuration.GetSection(RateLimitSettings.SectionName));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                var problemDetails = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problemDetails.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too many requests",
                        Detail = "You are doing that too often. Please wait a moment and try again.",
                    },
                });
            };

            options.AddPolicy(Auth, http => FixedWindow(http, s => s.AuthPermitLimit));
            options.AddPolicy(Writes, http => FixedWindow(http, s => s.WritePermitLimit));
            options.AddPolicy(Assist, http => FixedWindow(http, s => s.AssistPermitLimit));
        });

        return services;
    }

    private static RateLimitPartition<string> FixedWindow(HttpContext http, Func<RateLimitSettings, int> permitLimit)
    {
        var settings = http.RequestServices.GetRequiredService<IOptions<RateLimitSettings>>().Value;
        var userId = http.User.FindFirst(AuthClaims.Subject)?.Value;
        var partitionKey = userId is not null ? $"user:{userId}" : $"ip:{http.Connection.RemoteIpAddress}";

        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit(settings),
            Window = TimeSpan.FromSeconds(settings.WindowSeconds),
            QueueLimit = 0,
        });
    }
}
