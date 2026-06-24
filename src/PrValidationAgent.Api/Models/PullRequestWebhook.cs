using System.Text.Json.Serialization;

namespace PrValidationAgent.Api.Models;

public sealed class PullRequestWebhook
{
    [JsonPropertyName("action")] public string Action { get; set; } = string.Empty;
    [JsonPropertyName("repository")] public Repository Repository { get; set; } = new();
    [JsonPropertyName("pull_request")] public PullRequest PullRequest { get; set; } = new();
}

public sealed class Repository
{
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("full_name")] public string FullName { get; set; } = string.Empty;
    [JsonPropertyName("owner")] public Owner Owner { get; set; } = new();
}

public sealed class Owner
{
    [JsonPropertyName("login")] public string Login { get; set; } = string.Empty;
}

public sealed class PullRequest
{
    [JsonPropertyName("number")] public int Number { get; set; }
    [JsonPropertyName("title")] public string Title { get; set; } = string.Empty;
    [JsonPropertyName("body")] public string? Body { get; set; }
    [JsonPropertyName("head")] public GitRef Head { get; set; } = new();
    [JsonPropertyName("base")] public GitRef Base { get; set; } = new();
}

public sealed class GitRef
{
    [JsonPropertyName("sha")] public string Sha { get; set; } = string.Empty;
    [JsonPropertyName("ref")] public string Ref { get; set; } = string.Empty;
}
