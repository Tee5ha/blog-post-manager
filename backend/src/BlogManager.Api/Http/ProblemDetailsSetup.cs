using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace BlogManager.Api.Http;

internal static partial class ProblemDetailsSetup
{
    public static IServiceCollection AddApiProblemDetails(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var http = context.HttpContext;
            context.ProblemDetails.Instance ??= http.Request.Path;
            context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? http.TraceIdentifier;
            context.ProblemDetails.Extensions["correlationId"] = CorrelationIdMiddleware.Get(http);
        });

        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.Configure<ApiBehaviorOptions>(options => options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value is { Errors.Count: > 0 })
                .GroupBy(entry => ToFieldKey(entry.Key))
                .ToDictionary(
                    group => group.Key,
                    group => group.SelectMany(entry => entry.Value!.Errors)
                        .Select(error => FriendlyModelError(group.Key, error.ErrorMessage))
                        .Distinct(StringComparer.Ordinal)
                        .ToArray());

            if (errors.Count > 1)
            {
                errors.Remove("body");
            }

            var problem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more fields are invalid.",
            };
            return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        });

        return services;
    }

    public static string ToFieldKey(string name)
    {
        var withoutIndexes = Indexer().Replace(name.TrimStart('$', '.'), string.Empty);
        if (withoutIndexes.Length == 0 || withoutIndexes.Equals("request", StringComparison.OrdinalIgnoreCase))
        {
            return "body";
        }

        return string.Join('.', withoutIndexes.Split('.').Select(part => part.Length == 0 ? part : char.ToLowerInvariant(part[0]) + part[1..]));
    }

    private static string FriendlyModelError(string field, string message) => field switch
    {
        "body" => "The request body is missing or is not valid JSON.",
        _ when message.Contains("could not be converted", StringComparison.Ordinal) || message.Contains("is not valid", StringComparison.Ordinal)
            => "This value is not valid.",
        _ => message,
    };

    [GeneratedRegex(@"\[\d+\]")]
    private static partial Regex Indexer();
}
