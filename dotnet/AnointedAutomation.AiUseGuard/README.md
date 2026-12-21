# AnointedAutomation.AiUseGuard
Jesus is King ✝️

Prompt-side redaction of personal and sensitive values for .NET, plus a Markdown organization AI-use policy template.
The guard masks names, emails, phone numbers, US Social Security numbers, street addresses and configurable sensitive
categories before a prompt reaches a language model, and records every redaction in an audit log that holds an HMAC of
each value, never the value. It is a mask, not encryption, and detection is heuristic; read the masked prompt before you
send it, and keep a written policy beside the tool.

MIT licensed. Targets `net10.0`. Installs with `dotnet add package AnointedAutomation.AiUseGuard`. The only runtime
reference beyond the BCL and `System.Text.Json` is `AnointedAutomation.Concepts`, whose `ILanguageModel` port the
optional decorator implements.

> This package is not tax, legal or compliance advice. The policy template is a starting draft for your own lawyer and
> leadership to review.

## What it covers

| Detector | Finds | Default |
|---|---|---|
| `EmailDetector` | `name@example.org` at 0.95, and the written form `name [at] host dot com` at 0.70 when its options ask for it; a file name such as `photo@2x.png` is left alone | on, plain addresses only |
| `PhoneDetector` | `(555) 234-5678`, `555-234-5678`, `555.234.5678`, `+1 555 234 5678` at 0.80 and `+442071838750` at 0.90; an ISBN or a date is left alone | on |
| `SsnDetector` | `123-45-6789` at 0.90, `123 45 6789` at 0.85 and bare digits at 0.60 when allowed; the groups the SSA never issues are rejected | on |
| `NameDetector` | a gazetteer name at 0.95, a name after a title or role cue at 0.80, and a bare capitalised sequence at 0.50 when allowed | on, with cue names and no gazetteer |
| `AddressDetector` | `123 Main St Apt 4, Springfield, IL 62704` at 0.85 and `PO Box 12` at 0.90 | on |
| `CategoryDetector` | the whole sentence or paragraph a JSON pack marks, such as a pastoral note or a medical note | on, for the `pastoral-counseling` example pack |

Three mask styles replace a value: `Label` writes `[REDACTED:email]`, `Placeholder` writes `[EMAIL_1]` and keeps the
placeholder-to-value map in the result so a caller can restore it, and `Mask` writes one block per character so the
masked prompt keeps its shape. A policy sets the style of every category, an override for one category and a minimum
confidence.

## Imports

The examples below need these namespaces:

```text
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Guarding;
using AnointedAutomation.AiUseGuard.Policy;
using AnointedAutomation.AiUseGuard.Redaction;
using AnointedAutomation.Concepts.Reasoning.Language;
```

## Quick start

```csharp
List<IDetector> detectors = new List<IDetector>();
detectors.Add(new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)));
detectors.Add(new SsnDetector(new SsnDetectorOptions(allowUndashed: false, useContextKeywords: true)));

RedactionPolicy policy = new RedactionPolicy(detectors, MaskingKind.Label);

string prompt = "Write to anna@example.org about the donor 123-45-6789.";
RedactionResult result = RedactionEngine.Redact(prompt, policy);
Console.WriteLine(result.MaskedText);
// Write to [REDACTED:email] about the donor [REDACTED:ssn].
```

`result.Detections` lists what was masked, `result.ToJson()` writes it as JSON with no raw value, and
`result.IsBlocked` is true when a pack refused the prompt.

## Guarding a language model

`RedactingLanguageModel` implements the same `ILanguageModel` port, so it drops over any adapter with no change to the
adapter and no change to the caller. It masks the prompt, writes the audit entries, calls the inner model with the
masked text only, and restores the placeholders in the reply when its options ask for it. `DemoLanguageModel` below is a
stand-in; put your adapter, or a fake, in its place.

```csharp
byte[] auditKey = Convert.FromBase64String("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=");
using MemoryStream log = new MemoryStream();
RedactionAuditor auditor = new RedactionAuditor(new JsonLinesAuditSink(log), auditKey, TimeProvider.System);

RedactingLanguageModelOptions options = new RedactingLanguageModelOptions(
    new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Placeholder),
    auditor,
    () => "request-42",
    restorePlaceholders: true);

DemoLanguageModel inner = new DemoLanguageModel();
RedactingLanguageModel guarded = new RedactingLanguageModel(inner, options);
string reply = await guarded.Complete("Email anna@example.org about the visit.", CancellationToken.None);
```

The inner model receives `[EMAIL_1]`, and the caller receives the restored address. `guarded.Name` is the inner name plus
`+aiuseguard`. A pack whose action is `block` refuses the prompt instead: the audit entries are written,
`PromptBlockedException` is thrown with the category name only, and the inner model is never called. In a container,
call `services.AddAiUseGuard(provider => BuildGuardOptions(provider))` after the adapter registers `ILanguageModel`; it
wraps the last registration and keeps its lifetime.

## Sensitive category packs

A sensitive category is data, not code. A pack names its category, the phrases and non-backtracking patterns that mark
it, how many hits one sentence or paragraph needs, and what a match does:

```json
{
  "category": "pastoral-care",
  "action": "mask-sentence",
  "phrases": ["confession", "addiction"],
  "patterns": [],
  "minHits": 2
}
```

```csharp
string packJson = "{ \"category\": \"pastoral-care\", \"action\": \"mask-sentence\", \"phrases\": [\"confession\", \"addiction\"], \"patterns\": [], \"minHits\": 2 }";
CategoryPack pack = CategoryPackLoader.FromJson(packJson);
List<IDetector> packDetectors = new List<IDetector>();
packDetectors.Add(new CategoryDetector(pack));

RedactionPolicy packPolicy = new RedactionPolicy(packDetectors, MaskingKind.Label);
RedactionResult packResult = RedactionEngine.Redact("A confession about the addiction was shared.", packPolicy);
Console.WriteLine(packResult.MaskedText);
// [REDACTED:pastoral_note]
```

The `action` is `mask-sentence`, `mask-paragraph` or `block`. The category name becomes the detector id
`category.<name>`; `pastoral-care` maps to a pastoral note, `counseling` to a counseling note and every other name to the
custom category. `CategoryPackLoader.LoadExample(CategoryPackLoader.Medical)` loads the second example pack. A malformed
pack throws `ArgumentException` that names the pack and the field, so a misspelled field never falls back to a default.

## Audit log

`RedactionAuditor` turns one result and its prompt into audit entries: one entry per masked value, then one summary with
the count per category. Every entry holds `timestamp`, `correlationId` and `kind`. A detection entry adds `category`,
`detectorId`, `start`, `length` and `valueHash`; the summary adds `categoryCounts`, and `blocked` only when the call was
refused. `valueHash` is HMAC-SHA256 under the key you supply (at least 32 bytes, no default), so no entry holds the
value, the prompt or the token map.

```csharp
byte[] auditKey = Convert.FromBase64String("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=");
using MemoryStream log = new MemoryStream();
JsonLinesAuditSink sink = new JsonLinesAuditSink(log);

RedactionPolicy auditPolicy = new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label);
string prompt = "Email anna@example.org about the visit.";
RedactionResult auditResult = RedactionEngine.Redact(prompt, auditPolicy);

RedactionAuditor auditor = new RedactionAuditor(sink, auditKey, TimeProvider.System);
await auditor.RecordAsync(auditResult, prompt, "example-1", CancellationToken.None);
Console.WriteLine(Encoding.UTF8.GetString(log.ToArray()));
```

`JsonLinesAuditSink` writes one UTF-8 JSON object per line and flushes after each entry; the stream stays yours to close.
`InMemoryAuditSink` keeps the entries in memory, and `IRedactionAuditSink` is the interface for your own store. A failed
write is logged at error level and thrown, because an audit that fails in silence proves nothing. The key in the example
is a fixed test key; load yours from a key store.

## AI-use policy template

`PolicyTemplateGenerator` writes a policy from the data classes themselves, so the document lists exactly what the guard
is configured to protect. It has nine sections and ends with the line that it is a starting template and not legal
advice; a translation is a `PolicyText` of your own, and an unfilled token throws instead of shipping a `{{name}}`.

```csharp
PolicyOptions policyOptions = new PolicyOptions(
    identity: new PolicyIdentity
    {
        OrganizationName = "Example Community Fellowship",
        EffectiveDate = new DateOnly(2026, 12, 10),
        OwnerRole = "Lead pastor",
    },
    approvedTools: new string[] { "Claude (staff account)" },
    dataClasses: new DataClass[]
    {
        new DataClass("Public sermon notes", "Notes that are already on the public site.", DataClassRule.Allowed),
        new DataClass("Pastoral notes", "Counseling notes and prayer requests.", DataClassRule.Forbidden)
    },
    reviewIntervalMonths: 12,
    contactRole: "Privacy lead",
    guardedCategories: new string[] { "email", "ssn", "pastoral note" });

string markdown = PolicyTemplateGenerator.Generate(policyOptions, PolicyText.English);
Console.WriteLine(markdown);
```

## Determinism

The same prompt and policy give the same result byte for byte: the guard holds no clock, no key and no random source,
`RedactionResult.ToJson()` writes fixed keys in a fixed order with no raw value, and the auditor reads the clock once per
call. A caller that needs time or identifiers supplies them.

## Limits

- Detection is heuristic, and its rules are English-centric.
- Addresses and Social Security numbers are US forms only, and phone numbers are North American formats plus E.164.
- The guard is not a compliance certification. A written AI-use policy is still required, and the template is a starting
  draft, not legal advice. Read the masked prompt before you send it.

The test matrix records every miss it knows, and this list repeats each one word for word:

- Known miss: a name in lower case that is not in the gazetteer is not found, because only a title cue or the gazetteer reports a name.
- Known miss: a UK postcode is not a US address, so it is not masked.
- Known miss: a phone number written in words has no digits, so it is not masked.
- Known miss: a Social Security number split over a line break is not joined, so it is not masked.

A masked ordinary word is a small cost and a name sent to a model is not, so the detectors prefer a false positive to a
missed value; every detection carries a confidence, and the policy's minimum confidence drops the weaker guesses.

## Types

| Type | What it is |
|---|---|
| `RedactionEngine` | Runs the detectors, resolves overlaps and writes the masked text; `Restore` puts placeholders back |
| `RedactionPolicy`, `RedactionOptions` | The detectors, the mask style, the minimum confidence and the per-category overrides |
| `RedactionResult`, `Detection` | The masked text, the detections, the token map, the blocked flag and the JSON form |
| `IDetector`, `IMaskingStrategy`, `IRedactionAuditSink` | The three contracts an application implements |
| `EmailDetector`, `PhoneDetector`, `SsnDetector`, `NameDetector`, `AddressDetector`, `CategoryDetector`, `BuiltInDetectors`, `DetectorIds` | The detectors and their stable ids |
| `CategoryPack`, `CategoryPackLoader`, `CategoryAction` | A sensitive category as JSON data and the loader that checks it |
| `RedactionAuditor`, `AuditEntry`, `JsonLinesAuditSink`, `InMemoryAuditSink` | The audit log and its sinks |
| `RedactingLanguageModel`, `RedactingLanguageModelOptions`, `PromptBlockedException` | The optional decorator over `ILanguageModel` |
| `PolicyTemplateGenerator`, `PolicyOptions`, `PolicyIdentity`, `PolicyText`, `PolicyIntroduction`, `DataClass`, `DataClassRule` | The Markdown AI-use policy template |

## License

MIT. Copyright © Anointed Automation Corporation. Provided "as is" without warranty (see LICENSE). Source:
https://github.com/AnointedAutomation/AnointedAutomation/tree/master/dotnet/AnointedAutomation.AiUseGuard

### Migrating redaction calls in 2.0

Call `RedactionEngine.Redact` and `RedactionEngine.Restore` directly. Remove the engine argument from `RedactingLanguageModelOptions` and use static calls in place of its former `Engine` property. `CategoryPackLoader` is also static. Its log category retains the fully qualified type name.
