namespace PrValidationAgent.Api.Services;

public interface IWebhookSignatureValidator
{
    bool IsValid(string payload, string? signatureHeader, string secret);
}
