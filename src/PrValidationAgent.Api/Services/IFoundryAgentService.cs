using PrValidationAgent.Api.Models;

namespace PrValidationAgent.Api.Services;

public interface IFoundryAgentService
{
    Task<PullRequestValidationResult> ValidatePullRequestAsync(PullRequestWebhook webhook, IReadOnlyList<GitHubChangedFile> files, CancellationToken cancellationToken);
}
