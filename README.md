# PR Validation Agent using Microsoft AI Foundry + GitHub

This starter solution validates GitHub pull requests using an AI agent-style validator.

Flow:

```text
GitHub Pull Request -> Webhook -> ASP.NET Core API -> Microsoft AI Foundry/Azure OpenAI -> PR Comment + Commit Status
```

## Configure

Update `src/PrValidationAgent.Api/appsettings.json` or use environment variables:

```bash
GitHub__Token=ghp_or_github_app_token
GitHub__WebhookSecret=your_webhook_secret
Foundry__Endpoint=https://your-resource.openai.azure.com
Foundry__ApiKey=your_key
Foundry__DeploymentName=gpt-4.1
Foundry__ApiVersion=2025-01-01-preview
```

## Run locally

```bash
dotnet restore
dotnet run --project src/PrValidationAgent.Api
```

Expose local API with ngrok:

```bash
ngrok http https://localhost:5001
```

GitHub webhook URL:

```text
https://YOUR-NGROK-URL/api/github/pull-request
```

Webhook event:

```text
Pull requests
```

Permissions needed:

- Contents: Read
- Pull requests: Read
- Issues: Write
- Commit statuses: Write

## Production deployment

Deploy as:

- Azure App Service, or
- Azure Container App, or
- Azure Function isolated worker after adapting the controller to an HTTP trigger.

## Important

The included `FoundryAgentService` uses a Foundry/Azure OpenAI-compatible chat completions endpoint. If you create a dedicated Microsoft Foundry Agent, keep the same `IFoundryAgentService` interface and replace only the adapter implementation with Agent thread/run calls.
