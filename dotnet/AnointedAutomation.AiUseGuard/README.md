# AnointedAutomation.AiUseGuard
Jesus is King ✝️

Prompt-side redaction of personal and sensitive values for .NET, plus a Markdown organization AI-use policy template.
The guard masks names, emails, phone numbers, US Social Security numbers, street addresses and configurable sensitive
categories (such as pastoral or counseling notes) before a prompt reaches an LLM, and writes a hashed audit entry for
every value it removes. It has no runtime dependency beyond the BCL and `System.Text.Json`, and one project reference to
`AnointedAutomation.Concepts`, whose `ILanguageModel` port it decorates.

> The guard is a mask, not encryption, and detection is heuristic. A human policy is still required; the template in
> this package supplies a starting draft, not legal advice. Read the masked prompt before you send it.

## Install

```bash
dotnet add package AnointedAutomation.AiUseGuard
```

Target: `net10.0`.

## Quick start

```csharp
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;

RedactionOptions options = new RedactionOptions(
    BuiltInDetectors.All(),
    RedactionMaskStyle.CategoryLabel,
    Environment.GetEnvironmentVariable("AI_GUARD_SALT")!,
    TimeProvider.System,
    new IRedactionAuditSink[] { new JsonLinesRedactionAuditSink("ai-guard-audit.jsonl") });

PromptRedactor redactor = new PromptRedactor(options);
RedactionResult result = redactor.Redact("Pastor Anna Hale (anna@example.org) asked for prayer.");

// result.RedactedText: "[PASTORAL_NOTE]"
// result.AuditEntries: one entry per masked value, with detector id, category, span and a salted hash
```

## Mask styles

- `CategoryLabel` (the default) writes the category: `[EMAIL]`, `[PHONE]`, `[SSN]`, `[NAME]`, `[ADDRESS]`,
  `[PASTORAL_NOTE]`, `[COUNSELING_NOTE]`, and `[SENSITIVE]` for a category the application defines.
- `Placeholder` writes `[[PII-1]]`, `[[PII-2]]` and keeps `result.Placeholders` as the token-to-value map, so a value can
  be restored after the reply. The map holds raw values: keep it out of logs and out of the prompt.

## Decorating a language model

```csharp
using AnointedAutomation.Concepts.Reasoning.Language;

ILanguageModel model = new AnthropicLanguageModel(httpClient, anthropicOptions);
ILanguageModel guarded = new RedactingLanguageModel(model, redactor);

string reply = await guarded.Complete(prompt, cancellationToken);
```

The decorator implements the same port and keeps the inner model's `Name`, so it drops over the Anthropic, OpenAI or
Gemini adapter with no change to the adapter and no change to the caller. It does not touch the reply.

## Adding your own detector

```csharp
public sealed class StaffDirectoryDetector : IPiiDetector
{
    public string Id => "staff-directory";
    public RedactionCategory category => RedactionCategory.PersonName;

    public IReadOnlyList<RedactionMatch> Detect(string text)
    {
        // Return a RedactionMatch per hit: detector id, category, start, length and the exact value.
    }
}
```

Add the detector to the list you give to `RedactionOptions`; the guard resolves overlaps (the longest match at a position
wins) and reports it in the audit log under its `Id`.

## Detectors

| Detector | What it finds | Default |
|---|---|---|
| `EmailDetector` | `name@example.org` | on |
| `PhoneNumberDetector` | `(555) 123-4567`, `555-123-4567`, `+1 555 123 4567` | on |
| `SocialSecurityNumberDetector` | `123-45-6789`, with the groups the SSA never issues rejected | on |
| `PersonNameDetector` | a name after `Mr`/`Mrs`/`Ms`/`Dr`/`Pastor`/`Rev`, and every name in an optional gazetteer | on, with no gazetteer |
| `StreetAddressDetector` | `12 Chapel Lane`, `221B Baker Street` | on |
| `SensitiveCategoryDetector` | the whole sentence that holds a pack keyword | on, for `SensitiveCategoryPack.PastoralNotes` and `.CounselingNotes` |

A bare name needs the gazetteer (`new PersonNameDetector(new[] { "Mary Johnson" })`), because two capitalized words are
also a street or a book title. A sensitive keyword masks its whole sentence, because the sensitive part is the note, not
the two words that name it.

## Audit log

Each entry holds `occurredAt` (from the injected `TimeProvider`), `detectorId`, `category`, `start`, `length` and
`valueHash`: SHA-256 of the salt, a newline and the value, as lower-case hex. The raw value never reaches the entry, a
sink, the log or an exception. Send entries to `JsonLinesRedactionAuditSink` (one JSON object per line), to your own
`IRedactionAuditSink`, or to several through `RedactionAuditLog`. Keep the salt secret; the same value and salt always
give the same hash, so a known value can be matched without being stored.

## AI-use policy template

```csharp
using AnointedAutomation.AiUseGuard.Policy;

AiUsePolicyOptions policy = new AiUsePolicyOptions(
    organizationName: "Grace Church",
    policyOwner: "The lead pastor",
    contactEmail: "safety@grace.example",
    effectiveDate: new DateOnly(2026, 12, 10),
    reviewMonths: 12,
    approvedTools: new[] { "Claude (staff account)" },
    prohibitedData: new[] { "Board meeting minutes" });

string markdown = AiUsePolicyTemplate.Generate(policy);
File.WriteAllText("AI-USE-POLICY.md", markdown);
```

The template has nine sections: why the policy exists, who it covers, what AI may be used for, what never goes into a
prompt, approved tools, what to check before pasting, what to do after a mistake, when it is reviewed and an
acknowledgement. Output is deterministic and dates only come from `effectiveDate`.

## Determinism

Same prompt, options and clock give the same bytes: no `DateTime.Now`, no random value and no identifier generated
inside the guard. The clock is injected, and the audit entry order follows the masked spans.

## License

MIT. Copyright © Anointed Automation Corporation. Provided "as is" without warranty (see LICENSE).
