using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PrValidationAgent.Api.Models;
using PrValidationAgent.Api.Options;

namespace PrValidationAgent.Api.Services;

public sealed class GitHubService : IGitHubService
{
    private readonly HttpClient _httpClient;
    private readonly GitHubOptions _options;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public GitHubService(HttpClient httpClient, IOptions<GitHubOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _httpClient.BaseAddress = new Uri(_options.ApiBaseUrl);
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("PrValidationAgent/1.0");
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.Token);
        _httpClient.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
    }

    public async Task<IReadOnlyList<GitHubChangedFile>> GetChangedFilesAsync(string owner, string repo, int prNumber, CancellationToken cancellationToken)
    {
        var url = $"/repos/{owner}/{repo}/pulls/{prNumber}/files?per_page=100";
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<List<GitHubChangedFile>>(json, JsonOptions) ?? [];
    }

    public async Task PostPullRequestCommentAsync(string owner, string repo, int prNumber, string body, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(new { body });
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync($"/repos/{owner}/{repo}/issues/{prNumber}/comments", content, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task SetCommitStatusAsync(string owner, string repo, string sha, string state, string description, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(new
        {
            state,
            target_url = "",
            description,
            context = "AI PR Validation"
        });

        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync($"/repos/{owner}/{repo}/statuses/{sha}", content, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
