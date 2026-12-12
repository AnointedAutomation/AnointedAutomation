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
    new RedactionOptions(BuiltInDetectors.All(), MaskingKind.Label));

// At least 32 bytes, from a key store. There is no default key.
byte[] auditKey = Convert.FromBase64String(Environment.GetEnvironmentVariable("AI_GUARD_AUDIT_KEY")!);
using FileStream log = File.Open("ai-guard-audit.jsonl", FileMode.Append, FileAccess.Write, FileShare.Read);
RedactionAuditor auditor = new RedactionAuditor(new JsonLinesAuditSink(log), auditKey, TimeProvider.System);

string prompt = "Pastor Anna Hale (anna@example.org) asked for prayer.";
RedactionResult result = redactor.Redact(prompt);
await auditor.RecordAsync(result, prompt, correlationId: "request-42", CancellationToken.None);

// result.MaskedText: "Pastor [REDACTED:name] ([REDACTED:email]) asked for prayer."
// the log: one detection entry per masked value, then one summary entry
```

## The model and the interfaces

The package has one model. `Detection` is what a detector reports: category, detector id, start, length, the value and
confidence. `IDetector` is the contract a detector implements, `IMaskingStrategy` is the contract a mask writes and
`IRedactionAuditSink` is where an audit entry goes. `RedactionResult` reports `MaskedText`,
`Detections`, `TokenMap`, `IsBlocked`, `blockedCategory` and `ToJson()`, and `InMemoryAuditSink` keeps entries in memory.

`RedactionPolicy` is what one run uses: the detectors, the minimum confidence, the masking kind of every category and
the kinds that differ from the default. It validates its rules when it is built: no detector, two detectors of the same
id, a minimum confidence outside 0 to 1, an `Unknown` masking kind, or a kind for a category no detector reports all
throw `ArgumentException`.

## Mask styles

`RedactionEngine` masks a prompt with the kind its policy picks, and one category can have a kind of its own:

```csharp
using AnointedAutomation.AiUseGuard.Redaction;

RedactionEngine engine = new RedactionEngine();
Dictionary<RedactionCategory, MaskingKind> kinds = new Dictionary<RedactionCategory, MaskingKind>();
kinds.Add(RedactionCategory.SocialSecurityNumber, MaskingKind.Mask);
RedactionPolicy policy = new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label, 0.75, kinds);

RedactionResult result = engine.Redact(prompt, policy);
```

- `Label` (the default) writes `[REDACTED:email]`, `[REDACTED:phone]`, `[REDACTED:ssn]`, `[REDACTED:name]`,
  `[REDACTED:address]`, `[REDACTED:pastoral_note]`, `[REDACTED:counseling_note]`, and `[REDACTED:sensitive]` for a
  category the application defines.
- `Placeholder` writes `[EMAIL_1]`, `[EMAIL_2]` and keeps `result.TokenMap` as the placeholder-to-value map. One
  value gets one placeholder in its category, so a repeated value reuses it, and `engine.Restore(text,
  result.TokenMap)` or `result.Restore(text)` puts the values back: restoring `result.MaskedText` gives the
  original prompt byte for byte. The map holds raw values: keep it out of logs and out of the prompt.
- `Mask` writes one full block (`█`) per character, so the masked text keeps the length and the shape of the prompt.
  Nothing can be restored from this kind.

The policy also carries a minimum confidence: a detection below it is neither masked nor reported. A detection whose
pack has the `Block` action refuses the prompt instead: the result is blocked, `MaskedText` is null and its
`blockedCategory` names the category that refused it. `PromptRedactor` is the small guard over the same engine: it takes
`RedactionOptions` and throws `PromptBlockedException` on a refusal.

An overlap keeps the longer span; an equal length keeps the higher confidence; an equal confidence keeps the stricter
category (counseling note, pastoral note, Social Security number, name, address, phone, email, then an
application-defined category); and a full tie keeps the ordinal-smaller detector id, so detector order never changes the
output.

## Decorating a language model

`RedactingLanguageModel` implements the same port, so it drops over the Anthropic, OpenAI or Gemini adapter with no
change to the adapter and no change to the caller. `RedactingLanguageModelOptions` carries the engine, the policy, the
auditor, the correlation id provider and whether the reply gets its placeholders back:

```csharp
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Guarding;
using AnointedAutomation.AiUseGuard.Redaction;
using AnointedAutomation.Concepts.Reasoning.Language;

ILanguageModel model = new AnthropicLanguageModel(httpClient, anthropicOptions);
RedactingLanguageModelOptions options = new RedactingLanguageModelOptions(
    new RedactionEngine(),
    new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Placeholder),
    new RedactionAuditor(sink, hmacKey, timeProvider),
    () => correlationId,
    restorePlaceholders: true);
ILanguageModel guarded = new RedactingLanguageModel(model, options);

string reply = await guarded.Complete(prompt, cancellationToken);
```

- `Name` is the inner model's name plus `+aiuseguard`, so provenance records that the guard wrapped it.
- `Complete` masks the prompt, writes the audit entries of the call (masked or refused), and then calls the inner model
  with the masked text only. With `restorePlaceholders` on and the placeholder style, `[EMAIL_1]` in the reply becomes
  the original value again; the reply is redacted by nothing else.
- A pack whose action is `Block` refuses the prompt: `Complete` writes the audit entries, throws
  `PromptBlockedException` with the category string only, and never calls the inner model. The summary entry then says
  `"blocked": true`.
- The token goes to the auditor and the inner model unchanged. The correlation id provider must return a non-blank id,
  because the guard never invents one.

With a container, call `AddAiUseGuard` after the adapter registers `ILanguageModel`; it wraps the last registration and
keeps its lifetime:

```csharp
services.AddTransient<ILanguageModel>(provider => new AnthropicLanguageModel(httpClient, anthropicOptions));
services.AddAiUseGuard(provider => BuildGuardOptions(provider));
```

## Adding your own detector

```csharp
public sealed class StaffDirectoryDetector : IDetector
{
    public string Id => "staff-directory";
    public RedactionCategory category => RedactionCategory.PersonName;
    public SensitiveContentAction action => SensitiveContentAction.Mask;

    public IReadOnlyList<Detection> Detect(string text)
    {
        // Return a Detection per hit: detector id, category, start, length and the exact value.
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
| `CategoryDetector` | the whole sentence or paragraph that a JSON pack's phrases and patterns mark | on, for the `pastoral-counseling` example pack |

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

A detection's `confidence` runs from 0 to 1, so a caller can drop the weaker guesses. Detection stays heuristic and
English-centric: it prefers a false positive to a missed name or address, because a masked ordinary word is a small
cost and a name sent to a model is not.

## Sensitive category packs

A sensitive category is data, not code: an organization writes a pack in JSON and the guard masks the whole sentence or
paragraph that carries it.

```json
{
  "category": "pastoral-care",
  "action": "mask-sentence",
  "phrases": ["confession", "counseling session", "prayer request"],
  "patterns": [],
  "minHits": 2
}
```

```csharp
CategoryPack pack = CategoryPackLoader.FromJson(json);
detectors.Add(new CategoryDetector(pack));

// Two example packs are embedded in the package. They are examples, not complete vocabularies.
IDetector medical = new CategoryDetector(CategoryPackLoader.LoadExample(CategoryPackLoader.Medical));
```

- The JSON has exactly five fields and an unknown property fails, so a misspelled field never falls back to a default.
  `category` matches `^[a-z][a-z0-9-]{0,47}$` and becomes the detector id `category.<category>`: `pastoral-care` reports
  `RedactionCategory.PastoralNote`, `counseling` reports `RedactionCategory.CounselingNote` and any other name reports
  `RedactionCategory.Custom`.
- `action` is `mask-sentence`, `mask-paragraph` or `block`. `block` refuses the prompt: the engine returns a blocked
  result that names the category and holds no masked text, so no raw text leaves the guard.
- `phrases` needs at least one entry, and a phrase counts only as a whole word, in any case, so `confession` does not hit
  inside `confessional`. `patterns` may be empty and each entry is a non-backtracking .NET regular expression. `minHits`
  is at least 1, and a unit with fewer hits is left alone.
- A sentence ends after `.`, `!` or `?` that white space follows, and a paragraph ends at a blank line. The span is the
  unit without its surrounding white space.
- A malformed pack throws `ArgumentException` that names the pack and the field, for example
  `Category pack 'counseling': field 'phrases' needs at least one phrase.`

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
`maskedText`, `isBlocked`, `blockedCategory` and `detections` (category, detector id, start, length and confidence)
with fixed keys and order, so two runs give the same bytes; it holds no raw value and no token map.

## License

MIT. Copyright © Anointed Automation Corporation. Provided "as is" without warranty (see LICENSE).
