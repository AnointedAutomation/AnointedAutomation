# Changelog: AnointedAutomation.GrantKit

## 2.0.0 (unreleased, breaking)

Recompile callers after updating their arguments. Pass (AnswerId, Version) as answer to MappedField. Pass (SourcePath, BankTag, Transform) as source to TemplateField.

## 1.0.0

First version. Offline grant writing kit: answers in a versioned bank, funder templates in JSON and YAML, typed
findings, a Candid-shaped organization profile, and Markdown, plain text and JSON reports. No network call, no runtime
package dependency.

- Package skeleton, the shared template model and the pluggable interfaces: `AnswerBank`, `IAnswerBankStore`,
  `IGrantClock`, `ReportTemplate`, `IReportRenderer`, `GrantKitFormatException` (#872).
- Answer bank: stable ids, topic tags, every version kept and numbered from 1 with no gaps, latest version or an
  earlier one, retire, tag lookup with `Any` and `All`, and a byte-stable JSON export (#873).
- Template loaders: `TemplateLoader.FromJson` and `TemplateLoader.FromYaml` load the same `ReportTemplate`, and every
  rule is checked before the model is built, with the 1-based line and column in the error (#875).
- Renderers: `MarkdownRenderer`, `TextRenderer` and `JsonRenderer`, each writing the template order, the summary, the
  answers used and every finding, with LF line endings and one trailing newline (#878).
- Program data paths and named transforms: `ProgramData.FromJson` with a dotted key walk and `[n]` for a sequence
  item, and `sum`, `count`, `average`, `percent`, `join`, `date-format`, `round` and `currency`, all invariant text
  (#918).
- Program-data mapper: `ReportMapper.Map(template, programData, bank, options)` fills a template from a `JsonElement`
  object, trims a bank answer to the field limit, keeps program data text untrimmed, and reports every problem as a
  typed finding (#876).
- Answer bank mapper: `ReportMapper.Map(template, data, profile)` fills a template in template order from the newest
  live answer with the field's tag or from the program data path, with the profile as one more source (#876).
- Word and character limit trimming: whole sentences first, then clauses, with the English abbreviation list, grapheme
  clusters for characters, and a `trim-impossible` finding when nothing can be cut (#1026).
- Candid-shaped organization profile: `OrgProfileJson.Load` reads the field names Candid documents for prepopulating
  applications, keeps an unknown name in `Extra`, reports a malformed EIN, and keeps demographic data in `Sensitive`,
  out of every report unless a field names one value by path. The kit never calls Candid (#1028).
- README with a worked example a test runs, a CHANGELOG, publish lists and llms entries (#880).
