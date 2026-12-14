# AnointedAutomation.Concepts.Gemini

Jesus is King ✝️

An optional adapter for [AnointedAutomation.Concepts](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/dotnet/AnointedAutomation.Concepts):
it implements the core `ILanguageModel` port with Gemini through the official
[Google Gen AI .NET SDK](https://www.nuget.org/packages/Google.GenAI) (2.4.0). The core package has no AI SDK and never
references this one; install this package only when the language engine should talk to Gemini. It is a sibling of
`AnointedAutomation.Concepts.Anthropic` and mirrors its options, validation, retry and error behavior file for file.

## Install

```bash
dotnet add package AnointedAutomation.Concepts.Gemini
```

## Configure

Every setting is required. There are no defaults and no fallback model: a missing value throws
`GeminiConfigurationException` at startup. Keep the API key in user secrets, environment variables or a secret
store, never in source control. The key is never logged.

```json
{
  "Gemini": {
    "ApiKey": "<from your secret store>",
    "Model": "<a model id from your Gemini account>",
    "MaxTokens": 16000,
    "TimeoutSeconds": 120,
    "MaxAttempts": 3,
    "RetryBaseDelayMilliseconds": 1000
  }
}
```

```csharp
using AnointedAutomation.Concepts.Gemini;

builder.Services.AddGeminiLanguageModel(builder.Configuration.GetSection("Gemini"));
// ILanguageModel now resolves to GeminiLanguageModel over the named HttpClient
// GeminiServiceCollectionExtensions.HttpClientName (add proxies or handlers there).
```

## Build a HybridReasoner

The deterministic `CanonReasoner` answers first. Only when it returns Unknown does the `LanguageReasoner` ask Gemini,
once per owner, query and model; the answer is kept in the owner's private `InterpretationLedger` (which also caches
by prompt and model, so this adapter does not cache).

```csharp
using AnointedAutomation.Concepts.Reasoning;
using AnointedAutomation.Concepts.Reasoning.Hybrid;
using AnointedAutomation.Concepts.Reasoning.Language;

ILanguageModel languageModel = services.GetRequiredService<ILanguageModel>();
LanguageReasoner language = new LanguageReasoner(languageModel, new InterpretationParser(), TimeProvider.System);
InterpretationLedger ledger = new InterpretationLedger(new InMemoryInterpretationStore(), ownerOnlyPolicy, TimeProvider.System);
HybridReasoner reasoner = new HybridReasoner(new CanonReasoner(TimeProvider.System), language, ledger, new OwnerScope("chat-123"));

Answer answer = await reasoner.Ask(query, cancellationToken);
```

Language answers are always Unverified and private to the owner's chat. **Only the owner can promote an AI
interpretation into a permanent fact**: `InterpretationLedger.Promote` asks the injected `IPromotionPolicy`, and your
policy must allow only the owner's `Reviewer` (there is no default policy).

## How a call works

- One GenerateContent request per question. The core prompt asks for every field at once, and the reply is constrained
  with structured outputs (`generationConfig.responseJsonSchema`, a JSON schema built from
  `PromptComposer.ReplySchema`). The core `InterpretationParser` still validates every reply and throws
  `InterpretationRejected` for anything malformed.
- 429, 408, 5xx, network errors and timeouts are retried with exponential backoff (starting at
  `RetryBaseDelayMilliseconds`, capped at 30 seconds) for at most `MaxAttempts` calls in total, then raised as
  `GeminiTransientException`. A `Retry-After` header on any retried response wins over the local backoff (still
  capped). The SDK's own retries are off so there is one bounded policy.
- 401 and 403 raise `GeminiConfigurationException` immediately and are logged at Critical.
- Other API errors (for example 400) are logged at Error and rethrown as the SDK exception.
- Cancellation is rethrown quietly and never retried.

## Logging

This adapter logs only through [AnointedAutomation.Logging](https://www.nuget.org/packages/AnointedAutomation.Logging) (`LogMessage`). Retries log at Warning, a failed call at Error, a rejected key or invalid configuration at Critical, each with the model and attempt and never the API key. Route them by subscribing to `LogMessage.LogAdded`.

## License

MIT. Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
