using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PrValidationAgent.Api.Models;
using PrValidationAgent.Api.Options;

namespace PrValidationAgent.Api.Services;

public sealed class FoundryAgentService : IFoundryAgentService
{
    private readonly HttpClient _httpClient;
    private readonly FoundryOptions _options;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public FoundryAgentService(HttpClient httpClient, IOptions<FoundryOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<PullRequestValidationResult> ValidatePullRequestAsync(PullRequestWebhook webhook, IReadOnlyList<GitHubChangedFile> files, CancellationToken cancellationToken)
    {
        var prompt = BuildPrompt(webhook, files);

        // Uses Azure OpenAI / Foundry-compatible chat completions endpoint.
        // For a dedicated Foundry Agent, keep this class as the adapter and replace this method with your Agent thread/run call.
        var url = $"{_options.Endpoint.TrimEnd('/')}/openai/deployments/{_options.DeploymentName}/chat/completions?api-version={_options.ApiVersion}";

        var request = new
        {
            messages = new[]
            {
                new { role = "system", content = SystemInstruction },
                new { role = "user", content = prompt }
            },
            temperature = 0.1,
            response_format = new { type = "json_object" }
        };

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
        httpRequest.Headers.Add("api-key", _options.ApiKey);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return new PullRequestValidationResult
            {
                Status = "BLOCKED",
                Summary = $"Foundry validation call failed: {(int)response.StatusCode} {response.ReasonPhrase}",
                Issues =
                [
                    new ValidationIssue
                    {
                        Severity = "critical",
                        File = "FoundryAgentService",
                        Line = 0,
                        Message = responseJson,
                        Recommendation = "Check Foundry endpoint, deployment name, API version, and API key."
                    }
                ]
            };
        }

        using var doc = JsonDocument.Parse(responseJson);
        var content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        if (string.IsNullOrWhiteSpace(content))
        {
            return new PullRequestValidationResult
            {
                Status = "BLOCKED",
                Summary = "Foundry returned an empty validation response."
            };
        }

        try
        {
            return JsonSerializer.Deserialize<PullRequestValidationResult>(content, JsonOptions)
                   ?? new PullRequestValidationResult { Status = "BLOCKED", Summary = "Could not parse Foundry response." };
        }
        catch (JsonException ex)
        {
            return new PullRequestValidationResult
            {
                Status = "BLOCKED",
                Summary = "Foundry did not return valid JSON.",
                Issues =
                [
                    new ValidationIssue
                    {
                        Severity = "critical",
                        File = "FoundryResponse",
                        Message = ex.Message,
                        Recommendation = "Tighten the agent instruction to return only JSON."
                    }
                ]
            };
        }
    }

    private static string BuildPrompt(PullRequestWebhook webhook, IReadOnlyList<GitHubChangedFile> files)
    {
        var lightweightFiles = files.Select(f => new
        {
            f.Filename,
            f.Status,
            f.Additions,
            f.Deletions,
            f.Changes,
            Patch = TrimPatch(f.Patch)
        });

        return JsonSerializer.Serialize(new
        {
            repository = webhook.Repository.FullName,
            pullRequestNumber = webhook.PullRequest.Number,
            title = webhook.PullRequest.Title,
            body = webhook.PullRequest.Body,
            headSha = webhook.PullRequest.Head.Sha,
            baseRef = webhook.PullRequest.Base.Ref,
            changedFiles = lightweightFiles
        });
    }

    private static string? TrimPatch(string? patch)
    {
        if (string.IsNullOrWhiteSpace(patch)) return patch;
        return patch.Length <= 12000 ? patch : patch[..12000] + "\n...PATCH TRIMMED...";
    }

    private const string SystemInstruction = """
You are a senior .NET software architect and AI PR validation agent.

Validate pull requests for:
- build correctness
- architecture consistency
- Clean Architecture, Vertical Slice, and N-Tier boundaries
- CQRS, services, repository rules
- dependency injection completeness
- security risks
- generated-code quality

Important rules for Raheel's generator projects:
- If CQRS is disabled, no commands, queries, handlers, mediator references, or behavior pipeline should be generated.
- If Result Pattern is disabled, no Result<T>, Result, ToActionResult, or ResultHttpExtensions should be referenced.
- Vertical Slice must not require separate Application/Domain/Infrastructure projects.
- DapperOnly must not generate EF DbContext, IApplicationDbContext, EF configurations, migrations, or DbSet references.
- EF-only queries must not call Dapper.
- EF write + Dapper read means commands use EF and queries use Dapper.
- N-Tier should keep API, Business, and DataAccess responsibilities separated.
- No unresolved placeholders such as __GET_PAGED_CALL__ may remain.
- No secrets, tokens, passwords, or hardcoded production connection strings.

Return only valid JSON in this shape:
{
  "status": "APPROVED | NEEDS_CHANGES | BLOCKED",
  "summary": "...",
  "issues": [
    {
      "severity": "critical | warning | suggestion",
      "file": "...",
      "line": 0,
      "message": "...",
      "recommendation": "..."
    }
  ]
}

Use BLOCKED only for critical build/security/architecture failures.
Use NEEDS_CHANGES for fixable problems.
Use APPROVED only when no meaningful issues are found.
""";
}
