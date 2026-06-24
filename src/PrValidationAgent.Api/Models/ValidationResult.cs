namespace PrValidationAgent.Api.Models;

public sealed class PullRequestValidationResult
{
    public string Status { get; set; } = "NEEDS_CHANGES";
    public string Summary { get; set; } = string.Empty;
    public List<ValidationIssue> Issues { get; set; } = [];

    public string ToMarkdown()
    {
        var markdown = $"""
        ## AI PR Validation Result: {Status}

        {Summary}

        """;

        if (Issues.Count == 0)
            return markdown + "No issues found.";

        markdown += "### Issues\n\n";
        foreach (var issue in Issues)
        {
            markdown += $"- **{issue.Severity}** `{issue.File}` line {issue.Line}\n";
            markdown += $"  - {issue.Message}\n";
            markdown += $"  - Recommendation: {issue.Recommendation}\n";
        }
        return markdown;
    }
}

public sealed class ValidationIssue
{
    public string Severity { get; set; } = "warning";
    public string File { get; set; } = string.Empty;
    public int Line { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
}
