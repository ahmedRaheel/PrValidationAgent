using System.Security.Cryptography;
using System.Text;

namespace PrValidationAgent.Api.Services;

public sealed class WebhookSignatureValidator : IWebhookSignatureValidator
{
    public bool IsValid(string payload, string? signatureHeader, string secret)
    {
        if (string.IsNullOrWhiteSpace(secret)) return true;
        if (string.IsNullOrWhiteSpace(signatureHeader)) return false;

        var key = Encoding.UTF8.GetBytes(secret);
        var payloadBytes = Encoding.UTF8.GetBytes(payload);
        using var hmac = new HMACSHA256(key);
        var hash = hmac.ComputeHash(payloadBytes);
        var expected = "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(signatureHeader));
    }
}
