using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PrValidationAgent.Api.Models;
using PrValidationAgent.Api.Options;
using PrValidationAgent.Api.Services;

namespace PrValidationAgent.Api.Controllers;

[ApiController]
[Route("api/github")]
public sealed class GitHubWebhookController : ControllerBase
{
    private readonly IGitHubService _githubService;
    private readonly IFoundryAgentService _foundryAgentService;
    private readonly IWebhookSignatureValidator _signatureValidator;
    private readonly GitHubOptions _githubOptions;

    public GitHubWebhookController(
        IGitHubService githubService,
        IFoundryAgentService foundryAgentService,
        IWebhookSignatureValidator signatureValidator,
        IOptions<GitHubOptions> githubOptions)
    {
        _githubService = githubService;
        _foundryAgentService = foundryAgentService;
        _signatureValidator = signatureValidator;
        _githubOptions = githubOptions.Value;
    }

    [HttpPost("pull-request")]
    public async Task<IActionResult> ValidatePullRequest(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var rawBody = await reader.ReadToEndAsync(cancellationToken);

        var signature = Request.Headers["X-Hub-Signature-256"].FirstOrDefault();
        if (!_signatureValidator.IsValid(rawBody, signature, _githubOptions.WebhookSecret))
            return Unauthorized("Invalid GitHub webhook signature.");

        var eventName = Request.Headers["X-GitHub-Event"].FirstOrDefault();
        if (!string.Equals(eventName, "pull_request", StringComparison.OrdinalIgnoreCase))
            return Ok(new { skipped = true, reason = "Only pull_request events are handled." });

        var webhook = JsonSerializer.Deserialize<PullRequestWebhook>(rawBody, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (webhook is null)
            return BadRequest("Invalid webhook payload.");

        if (webhook.Action is not ("opened" or "synchronize" or "reopened" or "ready_for_review"))
            return Ok(new { skipped = true, action = webhook.Action });

        var owner = webhook.Repository.Owner.Login;
        var repo = webhook.Repository.Name;
        var prNumber = webhook.PullRequest.Number;

        var files = await _githubService.GetChangedFilesAsync(owner, repo, prNumber, cancellationToken);
        var validation = await _foundryAgentService.ValidatePullRequestAsync(webhook, files, cancellationToken);

        await _githubService.PostPullRequestCommentAsync(owner, repo, prNumber, validation.ToMarkdown(), cancellationToken);

        var state = validation.Status.Equals("APPROVED", StringComparison.OrdinalIgnoreCase)
            ? "success"
            : "failure";

        await _githubService.SetCommitStatusAsync(
            owner,
            repo,
            webhook.PullRequest.Head.Sha,
            state,
            validation.Summary.Length <= 140 ? validation.Summary : validation.Summary[..140],
            cancellationToken);

        return Ok(validation);
    }
}
