using System.Security.Cryptography;
using BlogManager.Infrastructure.Auth;
using Microsoft.Extensions.Options;

namespace BlogManager.Api.Auth;

internal sealed partial class JwtOptionsSetup(IHostEnvironment environment, ILogger<JwtOptionsSetup> logger)
    : IPostConfigureOptions<JwtOptions>, IValidateOptions<JwtOptions>
{
    private readonly Lazy<string> _developmentKey = new(() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)));

    public void PostConfigure(string? name, JwtOptions options)
    {
        if (string.IsNullOrEmpty(options.SigningKey) && environment.IsDevelopment())
        {
            if (!_developmentKey.IsValueCreated)
            {
                LogGeneratedKey();
            }

            options.SigningKey = _developmentKey.Value;
        }
    }

    public ValidateOptionsResult Validate(string? name, JwtOptions options) =>
        JwtOptions.IsStrongEnough(options.SigningKey)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
                $"Jwt:SigningKey must be at least {JwtOptions.MinimumKeyBytes} bytes. Set it with the Jwt__SigningKey environment variable or user-secrets.");

    [LoggerMessage(Level = LogLevel.Warning, Message = "No Jwt:SigningKey configured; generated a random development key. Sessions will not survive a restart.")]
    private partial void LogGeneratedKey();
}
