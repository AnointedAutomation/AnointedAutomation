# AnointedAutomation.Notifications

Jesus is King ✝️

Channel-independent notification messages for .NET: build a message once, validate it, format it per channel with a caller-supplied formatter, and resolve one delivery channel per recipient from preferences, exclusions and an ordered fallback list. Pure, synchronous, in-memory and dependency-free: no I/O, no clock reads, no third party NuGet.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Notifications.svg)](https://www.nuget.org/packages/AnointedAutomation.Notifications) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Notifications.svg)](https://www.nuget.org/packages/AnointedAutomation.Notifications)

## Installation

```bash
dotnet add package AnointedAutomation.Notifications
```

- Target framework: `net10.0`
- Dependencies: none

Namespace: `AnointedAutomation.Notifications`.

## Quick start

```csharp
using AnointedAutomation.Notifications;

NotificationMessage message = new NotificationMessage(
    "msg-1",
    "recipient-1",
    "welcome",
    new Dictionary<string, string> { { "name", "Ada" } },
    new Dictionary<string, string>());

INotificationFormatter email = new PlaceholderFormatter("email", "Hi {{name}}, welcome!");
INotificationFormatter sms = new PlaceholderFormatter("sms", "Hi {{name}}!");

FormatResult emailResult = email.Format(message);
FormatResult smsResult = sms.Format(message);
// emailResult.Text is "Hi Ada, welcome!" and smsResult.Text is "Hi Ada!"

RecipientPreferences preferences = new RecipientPreferences(
    "recipient-1",
    new List<string> { "sms" },
    new HashSet<string> { "push" });

RouteResolution route = RouteResolver.Resolve(
    preferences,
    new List<string> { "email", "sms", "push" });
// route.Channel is "sms" and route.Outcome is RouteOutcome.Preferred
```

## API overview

| Type | Purpose |
|---|---|
| `NotificationMessage` | Id, recipient, template id, values and metadata; blank strings pass through so validation can report them. |
| `NotificationValidator` | Returns a `required` finding for each blank required field; never throws for bad data. |
| `INotificationFormatter` | Formats a message for a channel; keyed by `Channel`. |
| `PlaceholderFormatter` | The bundled formatter; replaces `{{name}}` with `values[name]` exactly, no escaping or culture formatting. |
| `FormatResult` | `Succeeded`, `Text` and the missing placeholder names; no partial text when a value is missing. |
| `RecipientPreferences` | Recipient id, preferred channels in order and excluded channels. |
| `RouteResolver` | Resolves one channel: preferred first, then fallback, skipping exclusions and unavailable channels, duplicates removed keeping first. |
| `RouteResolution` | The resolved `Channel`, its `RouteOutcome` and the `Considered` channels. |
| `RouteOutcome` | `Unknown` (not determined, never returned by the resolver), `Preferred`, `Fallback` or `NoEligibleChannel`. |

## Failure behavior

- Null arguments at a public boundary throw `ArgumentNullException`; an unclosed `{{` in a template throws `ArgumentException` from the formatter constructor.
- Bad caller data is returned as findings, never thrown: blank message id, recipient id or template id each produce a `required` finding.
- A placeholder without a value makes `PlaceholderFormatter.Format` fail with `Succeeded == false`, `Text == null` and every missing name listed; no partial text is returned.
- When no channel is eligible, `RouteResolver.Resolve` returns `Channel == null` and `Outcome == RouteOutcome.NoEligibleChannel`.

## Release notes

### 1.0.0

Initial release. `NotificationMessage`, `NotificationValidator`, `INotificationFormatter`, `PlaceholderFormatter`, `FormatResult`, `RecipientPreferences`, `RouteResolver`, `RouteResolution` and `RouteOutcome`.

## License

MIT. Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
