# Changelog: AnointedAutomation.AiUseGuard

## 2.0.0

Pass PolicyIdentity to PolicyOptions and PolicyIntroduction to PolicyText. Use named properties and recompile callers.

## 1.0.0

First release: prompt-side redaction of personal and sensitive values, with a hashed audit log and a Markdown AI-use
policy template. Detection is heuristic, the mask is not encryption, and the package states its limits in the README
and in a tested matrix.

- `RedactionEngine` masks a prompt with a `RedactionPolicy`: it runs every detector, drops a detection below the minimum
  confidence, refuses the prompt when a blocking detector matched, keeps the longer span of an overlap (then the higher
  confidence, the stricter category and the ordinal-smaller detector id) and replaces each kept value with the style its
  category uses. `MaskingKind` is `Label`, `Placeholder` or `Mask`; `Restore` puts placeholders back.
- Detectors: `EmailDetector` (plain and obfuscated forms, file names left alone), `PhoneDetector` (US forms and E.164,
  ISBN and dates left alone), `SsnDetector` (dashed, spaced and optional bare digits, groups the SSA never issues
  rejected, a cue raises the confidence), `NameDetector` (gazetteer, title and role cues, optional capitalised
  sequences), `AddressDetector` (US street addresses with unit, city, state and ZIP, and PO boxes) and
  `CategoryDetector`, which masks the whole sentence or paragraph a JSON pack marks.
- `BuiltInDetectors.All()` lists the default detectors, and `DetectorIds` holds the stable ids an audit entry reports.
- `CategoryPackLoader` loads a sensitive category from JSON with exactly five fields and no fallback, and ships the
  `pastoral-counseling` and `medical` example packs. A pack's action is `mask-sentence`, `mask-paragraph` or `block`.
- `RedactionAuditor` writes one `AuditEntry` per masked value and one summary per call, with an HMAC-SHA256 hash of each
  value under a caller-supplied key and no raw value, prompt or token map. `JsonLinesAuditSink` writes one JSON object
  per line, `InMemoryAuditSink` keeps the entries, and `IRedactionAuditSink` is the extension point.
- `RedactingLanguageModel` decorates any `ILanguageModel`: it masks the prompt, writes the audit entries, calls the
  inner model with the masked text only, restores the reply's placeholders when asked, throws
  `PromptBlockedException` for a `block` pack, and reports its name as the inner name plus `+aiuseguard`.
  `AddAiUseGuard` wraps the last `ILanguageModel` registration and keeps its lifetime.
- `PolicyTemplateGenerator` writes a nine-section Markdown AI-use policy from `PolicyOptions` and a `PolicyText`, with
  `PolicyText.English` as the shipped wording, and never emits an unfilled token.
- Determinism: the guard holds no clock, key or random source, and the same prompt and policy give the same result and
  the same JSON bytes.
- Tests: one class per production class, a cross-detector matrix over shared fixtures with four documented
  `Known miss:` rows, and README examples that compile and run in the test project.
