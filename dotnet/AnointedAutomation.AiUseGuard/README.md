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
- `Placeholder` writes `[[PII-1]]`, `[[PII-2]]` and keeps `result.Placeholders` as the token-to-value map. One value gets
  one token, so a repeated value reuses its token, and `result.Restore(text)` puts the values back: restoring
  `result.RedactedText` gives the original prompt byte for byte. The map holds raw values: keep it out of logs and out of
  the prompt.

## Decorating a language model

```csharp
using AnointedAutomation.Concepts.Reasoning.Language;

ILanguageModel model = new AnthropicLanguageModel(httpClient, anthropicOptions);
ILanguageModel guarded = new RedactingLanguageModel(model, redactor);

string reply = await guarded.Complete(prompt, cancellationToken);
```

The decorator implements the same port and keeps the inner model's `Name`, so it drops over the Anthropic, OpenAI or
Gemini adapter with no change to the adapter and no change to the caller. The reply comes back unchanged by default; pass
`restorePlaceholders: true` with the placeholder style to put the original values back into the reply:

```csharp
ILanguageModel restoring = new RedactingLanguageModel(model, redactor, restorePlaceholders: true);
```

A sensitive category pack whose action is `Block` refuses the prompt: `Complete` throws `PromptBlockedException`, the
inner model is never called and no audit entry is written. The exception names the detector and the category only.

## Adding your own detector

```csharp
public sealed class StaffDirectoryDetector : IPiiDetector
{
    public string Id => "staff-directory";
    public RedactionCategory category => RedactionCategory.PersonName;
    public SensitiveContentAction action => SensitiveContentAction.Mask;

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
| `SocialSecurityNumberDetector` | `123-45-6789`, `123 45 6789`, and a bare `123456789` after an `SSN` cue; the groups the SSA never issues are rejected | on |
| `PersonNameDetector` | a name after `Mr`/`Mrs`/`Ms`/`Dr`/`Pastor`/`Rev`, and every name in an optional gazetteer | on, with no gazetteer |
| `StreetAddressDetector` | `12 Chapel Lane`, `221B Baker Street` | on |
| `NameDetector` | a gazetteer name (`pii.name.gazetteer`, 0.95), a name after a title or a role cue (`pii.name`, 0.80), or a bare capitalised sequence of two or three tokens (`pii.name`, 0.50) | opt-in |
| `AddressDetector` | `123 Main St Apt 4, Springfield, IL 62704`, `PO Box 12` | opt-in |
| `SensitiveCategoryDetector` | the whole sentence that holds a pack keyword | on, for `SensitiveCategoryPack.PastoralNotes` and `.CounselingNotes` |

A bare name needs the gazetteer (`new PersonNameDetector(new[] { "Mary Johnson" })`), because two capitalized words are
also a street or a book title. A sensitive keyword masks its whole sentence, because the sensitive part is the note, not
the two words that name it.

`NameDetector` and `AddressDetector` are the fuller detectors: they report their own ids, they know a name from a
capitalised sequence and a guessed name from a listed one, and they carry a confidence on every match. Give the name
detector the people that matter to your organization, and it finds those names in any case and in any sentence:

```csharp
NameDetector names = new NameDetector(
    new[] { "Mary Okafor", "John Mills" },
    detectCueNames: true,
    detectCapitalisedSequences: true);

AddressDetector addresses = new AddressDetector();
```

A match's `confidence` runs from 0 to 1, so a caller can drop the weaker guesses. Detection stays heuristic and
English-centric: it prefers a false positive to a missed name or address, because a masked ordinary word is a small
cost and a name sent to a model is not.

## Sensitive category packs

A pack carries its phrases, a threshold and an action:

```csharp
SensitiveCategoryPack pack = new SensitiveCategoryPack(
    "confession-notes",
    RedactionCategory.CounselingNote,
    new[] { "confession", "counseling session" },
    minHits: 2,
    action: SensitiveContentAction.Block);

detectors.Add(new SensitiveCategoryDetector(pack));
```

A phrase must be a whole word, so `confession` does not hit inside `confessional`. A sentence with fewer `minHits` phrases
is left alone. `Mask` (the default) masks the sentence; `Block` refuses the prompt. A malformed pack throws
`ArgumentException` with a message that names the pack and the field.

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
inside the guard. The clock is injected, and the audit entry order follows the masked spans. `result.ToJson()` writes the
redacted text, the spans, the audit entries and the placeholder tokens with fixed keys and order, so two runs give the
same bytes; it holds no raw value.

## License

MIT. Copyright © Anointed Automation Corporation. Provided "as is" without warranty (see LICENSE).
