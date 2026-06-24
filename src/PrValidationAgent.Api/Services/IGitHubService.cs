using PrValidationAgent.Api.Models;

namespace PrValidationAgent.Api.Services;

public interface IGitHubService
{
    Task<IReadOnlyList<GitHubChangedFile>> GetChangedFilesAsync(string owner, string repo, int prNumber, CancellationToken cancellationToken);
    Task PostPullRequestCommentAsync(string owner, string repo, int prNumber, string body, CancellationToken cancellationToken);
    Task SetCommitStatusAsync(string owner, string repo, string sha, string state, string description, CancellationToken cancellationToken);
}
