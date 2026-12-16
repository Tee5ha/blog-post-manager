namespace BlogManager.Infrastructure.Assist;

public sealed class AiOptions
{
    public const string SectionName = "AI";
    public const string AnthropicProvider = "anthropic";

    public string Provider { get; set; } = "heuristic";

    public string? ApiKey { get; set; }

    public string Model { get; set; } = "claude-opus-5-5";

    public Uri BaseAddress { get; set; } = new("https://api.anthropic.com/");

    public int TimeoutSeconds { get; set; } = 10;

    public bool UsesAnthropic =>
        string.Equals(Provider, AnthropicProvider, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(ApiKey);
}
