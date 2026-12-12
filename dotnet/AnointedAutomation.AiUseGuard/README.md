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

// result.RedactedText: "[REDACTED:pastoral_note]"
// the log: one detection entry per masked value, then one summary entry
```

## The model and the interfaces

These types are the surface every later feature plugs into: `Detection` (category, detector id, start, length,
confidence and strictness), `RedactionResult` (`MaskedText`, `Detections`, `TokenMap`, `IsBlocked` and
`BlockedCategory`, with `Masked(...)`, `Blocked(...)` and `ToJson()`), `RedactionPolicy` (`Detectors`,
`MinConfidence`, `DefaultStrategy`, `CategoryStrategies` and `StrategyFor(category)`), the `IDetector`,
`IMaskingStrategy` and `IRedactionAuditSink` interfaces, and `InMemoryAuditSink`. The root `RedactionPolicy`
validates its rules when it is built: no detector, two detectors of the same id, a minimum confidence outside 0 to 1,
an `Unknown` masking kind, or a strategy for a category no detector reports all throw `ArgumentException`.

The engine's policy is `AnointedAutomation.AiUseGuard.Redaction.RedactionPolicy` (it takes the
`RedactionMaskStyle` values). A file that imports both the package and its `Redaction` namespace must write
`Redaction.RedactionPolicy` for the engine policy.

## Mask styles

`RedactionEngine` masks a prompt with the style its policy picks, and one category can have a style of its own:

```csharp
using AnointedAutomation.AiUseGuard.Redaction;

RedactionEngine engine = new RedactionEngine();
Dictionary<RedactionCategory, RedactionMaskStyle> styles = new Dictionary<RedactionCategory, RedactionMaskStyle>();
styles.Add(RedactionCategory.SocialSecurityNumber, RedactionMaskStyle.FixedMask);
Redaction.RedactionPolicy policy = new Redaction.RedactionPolicy(
    BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel, 0.75, styles);

RedactionResult result = engine.Redact(prompt, policy);
```

- `CategoryLabel` (the default) writes `[REDACTED:email]`, `[REDACTED:phone]`, `[REDACTED:ssn]`, `[REDACTED:name]`,
  `[REDACTED:address]`, `[REDACTED:pastoral_note]`, `[REDACTED:counseling_note]`, and `[REDACTED:sensitive]` for a
  category the application defines.
- `Placeholder` writes `[EMAIL_1]`, `[EMAIL_2]` and keeps `result.Placeholders` as the placeholder-to-value map. One
  value gets one placeholder in its category, so a repeated value reuses it, and `engine.Restore(text,
  result.Placeholders)` or `result.Restore(text)` puts the values back: restoring `result.RedactedText` gives the
  original prompt byte for byte. The map holds raw values: keep it out of logs and out of the prompt.
- `FixedMask` writes one full block (`█`) per character, so the masked text keeps the length and the shape of the prompt.
  Nothing can be restored from this style.

The policy also carries a minimum confidence: a detection below it is neither masked nor reported. A detection whose
pack has the `Block` action refuses the prompt instead: the result is blocked, its text is empty and its
`blockedCategory` names the category that refused it. `PromptRedactor` is the small guard over the same engine: it takes
`RedactionOptions` and throws `PromptBlockedException` on a refusal.

An overlap keeps the longer span; an equal length keeps the higher confidence; an equal confidence keeps the stricter
category (counseling note, pastoral note, Social Security number, name, address, phone, email, then an
application-defined category); and a full tie keeps the ordinal-smaller detector id, so detector order never changes the
output.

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

Add the detector to the list you give to `RedactionOptions` or to a `RedactionPolicy`; the guard resolves overlaps with
the rule above and reports the detector in the audit log under its `Id`.

## Detectors

| Detector | What it finds | Default |
|---|---|---|
| `EmailDetector` | `name@example.org` (0.95), and `user@163.com` because a domain label may start with a digit; `name [at] host dot com` (0.70) when `EmailDetectorOptions.DetectObfuscated` is on; a file name such as `photo@2x.png` is left alone | on, plain addresses only |
| `PhoneDetector` | `(555) 234-5678`, `555-234-5678`, `555.234.5678`, `+1 555 234 5678` (0.80), `+442071838750` E.164 (0.90) | on |
| `SsnDetector` | `123-45-6789` (0.90), `123 45 6789` (0.85), and `123456789` (0.60) when `SsnDetectorOptions.AllowUndashed` is on; the groups the SSA never issues are rejected, and an `SSN` or `social security` cue within 32 characters adds 0.09 | on, `allowUndashed: false`, `useContextKeywords: true` |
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

`PolicyTemplateGenerator` writes a policy from the data classes themselves, so the document lists exactly what the guard
is configured to protect:

```csharp
using AnointedAutomation.AiUseGuard.Policy;

PolicyOptions policy = new PolicyOptions(
    organizationName: "Grace Church",
    effectiveDate: new DateOnly(2026, 12, 10),
    ownerRole: "Lead pastor",
    approvedTools: new[] { "Claude (staff account)" },
    dataClasses: new[]
    {
        new DataClass("Public sermon notes", "Notes that are already on the public site.", DataClassRule.Allowed),
        new DataClass("Pastoral notes", "Counseling notes and prayer requests.", DataClassRule.Forbidden)
    },
    reviewIntervalMonths: 12,
    contactRole: "Privacy lead",
    guardedCategories: new[] { "email", "phone number", "pastoral note" });

string markdown = PolicyTemplateGenerator.Generate(policy, PolicyText.English);
File.WriteAllText("AI-USE-POLICY.md", markdown);
```

The policy has nine sections: purpose, scope, approved tools, the data that never goes into a prompt, human review,
disclosure, incident response, training, and review and ownership. An allowed class goes under `Scope` and a forbidden
one under `Data we never enter`, with the guarded categories under them. When no class is allowed, `Scope` says
`No data class is approved for prompts.` instead of an empty list. Pass your own `PolicyText` to change any sentence or translate the policy; a token the table leaves unfilled fails
the call with `InvalidOperationException`, so the output never carries `{{name}}` or a TODO. The last line always says
the document is a starting template and not legal advice.

## Determinism

Same prompt and options give the same result: no `DateTime.Now`, no random value and no identifier generated inside the
guard, which holds no clock and no key. The auditor reads the clock once per call and writes fixed keys in a fixed order,
so the same result, key, correlation id and clock give byte-identical JSON Lines. `result.ToJson()` writes
`maskedText`, `isBlocked`, `blockedCategory` and `detections` (category, detector id, start, length, confidence and
strictness) with fixed keys and order, so two runs give the same bytes; it holds no raw value and no token map.

## License

MIT. Copyright © Anointed Automation Corporation. Provided "as is" without warranty (see LICENSE).
