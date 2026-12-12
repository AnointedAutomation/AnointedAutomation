# AnointedAutomation.AiUseGuard
Jesus is King ✝️

Prompt-side redaction of personal and sensitive values for .NET, plus a Markdown organization AI-use policy template.
The guard masks names, emails, phone numbers, US Social Security numbers, street addresses and configurable sensitive
categories (such as pastoral or counseling notes) before a prompt reaches an LLM, and records every redaction in an
audit log that holds an HMAC of each value, never the value. It has no runtime dependency beyond the BCL and
`System.Text.Json`, and one project reference to `AnointedAutomation.Concepts`, whose `ILanguageModel` port it decorates.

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
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Detectors;

PromptRedactor redactor = new PromptRedactor(
    new RedactionOptions(BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel));

// At least 32 bytes, from a key store. There is no default key.
byte[] auditKey = Convert.FromBase64String(Environment.GetEnvironmentVariable("AI_GUARD_AUDIT_KEY")!);
using FileStream log = File.Open("ai-guard-audit.jsonl", FileMode.Append, FileAccess.Write, FileShare.Read);
RedactionAuditor auditor = new RedactionAuditor(new JsonLinesAuditSink(log), auditKey, TimeProvider.System);

string prompt = "Pastor Anna Hale (anna@example.org) asked for prayer.";
RedactionResult result = redactor.Redact(prompt);
await auditor.RecordAsync(result, prompt, correlationId: "request-42", CancellationToken.None);

// result.RedactedText: "[PASTORAL_NOTE]"
// the log: one detection entry per masked value, then one summary entry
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
inner model is never called and the redactor writes nothing. The exception names the detector and the category only. A
caller that must record the refusal gives `RedactionAuditor` a result whose `blocked` flag is true, and the summary
entry then says `"blocked": true`.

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
| `NameDetector` | a gazetteer name (`pii.name.gazetteer`, 0.95) and a name after a title or a role cue (`pii.name`, 0.80); a bare capitalised sequence of two or three tokens (`pii.name`, 0.50) only when you turn that pass on | on, with cue names only |
| `AddressDetector` | `123 Main St Apt 4, Springfield, IL 62704` (0.85), `PO Box 12` (0.90) | on |
| `SensitiveCategoryDetector` | the whole sentence that holds a pack keyword | on, for `SensitiveCategoryPack.PastoralNotes` and `.CounselingNotes` |

A bare name needs the gazetteer (`new NameDetector(new[] { "Mary Johnson" }, detectCueNames: true, detectCapitalisedSequences: false)`),
because two capitalized words are also a street or a book title. A sensitive keyword masks its whole sentence, because the
sensitive part is the note, not the two words that name it.

`NameDetector` and `AddressDetector` are the built-in name and address detectors. They report their own ids, they tell a
listed name from a guessed one, and they carry a confidence on every match. `BuiltInDetectors.All()` runs the name
detector with no gazetteer, the cue pass on and the capitalised-sequence pass off. Give the name detector the people
that matter to your organization, and it finds those names in any case and in any sentence:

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

`RedactionAuditor` turns one result and the prompt it came from into audit entries: one `AuditEntry` per masked value,
then one summary with the count per category. Every entry holds `timestamp` (one clock reading per call), `correlationId`
and `kind`. A detection entry adds `category`, `detectorId`, `start`, `length` and `valueHash`; a summary adds
`categoryCounts`, with its keys in ordinal order, and `blocked` only when the call was blocked, so a normal call carries
no `blocked` key. `valueHash` is HMAC-SHA256 of the value under a key you supply: at
least 32 bytes, no default, and the auditor keeps its own copy. No entry holds the value, the prompt or the token map,
so the log proves what was masked without becoming a second copy of it.

Send entries to `InMemoryAuditSink`, to `JsonLinesAuditSink` over a writable stream you own (one UTF-8 JSON object per
line, flushed after each entry, closed only by you), or to your own `IRedactionAuditSink`. A failed write is logged at
error level and thrown, because an audit that fails in silence proves nothing.

The redactor holds no clock, key or sink: it is pure, so the same prompt and options give the same result, and
`RedactionAuditor` is the only place that hashes or dates an entry. Keep the key secret; the same value and key always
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

Same prompt and options give the same result: no `DateTime.Now`, no random value and no identifier generated inside the
guard, which holds no clock and no key. The auditor reads the clock once per call and writes fixed keys in a fixed order,
so the same result, key, correlation id and clock give byte-identical JSON Lines. `result.ToJson()` writes the redacted
text, the blocked flag, the spans and the placeholder tokens with fixed keys and order, so two runs give the same bytes;
it holds no raw value.

## License

MIT. Copyright © Anointed Automation Corporation. Provided "as is" without warranty (see LICENSE).
