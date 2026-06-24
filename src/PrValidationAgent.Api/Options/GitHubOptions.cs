namespace PrValidationAgent.Api.Options;

public sealed class GitHubOptions
{
    public string Token { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string ApiBaseUrl { get; set; } = "https://api.github.com";
}
