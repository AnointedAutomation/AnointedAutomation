# AnointedAutomation.Compliance

Jesus is King ✝️

Typed results for open-source compliance readiness audits (SOC 2, ISO 27001, HIPAA, GDPR) and app-store readiness audits (Apple App Store, Google Play): runs, control results, findings and evidence, serialized to JSON. The package can also emit a SARIF 2.1.0 log for upload to code scanning, and the app-store audit generates paste-ready Apple privacy label and Play Data safety drafts. Readiness only, not a certification.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Compliance.svg)](https://www.nuget.org/packages/AnointedAutomation.Compliance) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Compliance.svg)](https://www.nuget.org/packages/AnointedAutomation.Compliance)

## Installation

```bash
dotnet add package AnointedAutomation.Compliance
```

- Target framework: `net10.0`
- Dependencies: `Newtonsoft.Json` 13.0.4 (direct dependency)

## Quick start

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.Compliance;

ControlResult access = new ControlResult { ControlId = "CC6.1", Title = "Logical access", status = ControlStatus.Fail };
access.Findings.Add(new Finding { RuleId = "AC-01", Message = "No branch protection", FilePath = ".github/workflows", severity = FindingSeverity.High });
ComplianceRun run = new ComplianceRun { Id = "run-1", framework = ComplianceFramework.Soc2, RootPath = "/repo", ToolVersion = "1.0.0" };
run.startedAt = DateTimeOffset.UtcNow;
run.finishedAt = DateTimeOffset.UtcNow;
run.Controls.Add(access);
string json = ComplianceJson.Serialize(run);
```

## API overview

Namespace: `AnointedAutomation.Compliance`

| Member | Description |
|---|---|
| `ControlStatus` | `Unknown`, `Pass`, `Fail`, `Partial`, `NeedsHumanEvidence`, `NotApplicable` |
| `FindingSeverity` | `Unknown`, `Low`, `Medium`, `High`, `Critical` |
| `ComplianceFramework` | `Unknown`, `Soc2`, `Iso27001`, `Hipaa`, `Gdpr`, `AppStores` |
| `Finding` | `RuleId`, `Message`, `FilePath`, `line`, `severity`, `Remediation` |
| `EvidenceItem` | `Kind`, `Description`, `FilePath`, `line` |
| `Finding.Validate()` | Rejects a finding with no rule id, an undefined or unknown severity, or a negative line |
| `EvidenceItem.Validate()` | Rejects evidence with a negative line |
| `ControlResult` | `ControlId`, `Title`, `status`, `Findings`, `Evidence`, `HumanEvidenceChecklist`, `Validate()` |
| `ComplianceRun` | `Id`, `framework`, `startedAt`, `finishedAt`, `RootPath`, `ToolVersion`, `Controls`, `Scope` (`ScanScope`: `ExcludePatterns`, `ExcludedPaths`, `OversizedFiles`, `UnreadableFiles`, `maxScannedFiles`), `Disclaimer` (get-only, always `DisclaimerText`), `CountWithStatus()`, `Validate()` |
| `ComplianceJson` | `Serialize(ComplianceRun)`, `Deserialize(string)` |
| `SarifExport` | `ToSarif(ComplianceRun)`, writes the run as a [SARIF 2.1.0](https://docs.oasis-open.org/sarif/sarif/v2.1.0/sarif-v2.1.0.html) log |
| `AppStoreProfile` | `Unknown`, `Apple`, `Google` |
| `AppStoreControlDefinition` / `AppStoreControlCatalog` | The control catalog: id, title, store, requirement, remediation and whether the control always needs console evidence |
| `AppStoreAuditor` | `Audit(CollectorContext, toolVersion)` and `RequiredTargetApiLevel` (36) |
| `AppStoreReadiness` | `Apple` and `Google` runs, `ApplePrivacyLabel`, `GoogleDataSafety`, `HasFailures`, `Validate()` |
| `ApplePrivacyLabelDraft` / `GoogleDataSafetyDraft` | `DataCollected`, `DataShared` (Google), `Tracking`, `ThirdPartySdks` and `ToPasteText()` |
| `DataCategoryDraft` | `Category`, `Detail`, `Purposes`, `linkedToUser`, `usedForTracking`, `sharedWithThirdParties` |
| `GdprControlDefinition` / `GdprControlCatalog` | The GDPR control catalog: id, title, GDPR requirement, remediation and whether the control always needs human evidence |
| `GdprAuditor` | `Audit(CollectorContext, toolVersion)` and `BreachNotificationDeadlineHours` (72) |
| `FrameworkControlDefinition` / `Soc2ControlCatalog` / `Iso27001ControlCatalog` / `HipaaControlCatalog` | The SOC 2, ISO/IEC 27001 and HIPAA control catalogs: id, title, requirement, remediation and whether the control always needs human evidence |
| `Soc2Auditor` / `Iso27001Auditor` / `HipaaAuditor` | `Audit(CollectorContext, toolVersion)`, reusing the shared evidence collectors and the framework-specific checks |
| `StatementOfApplicabilityEntry` / `StatementOfApplicabilityDraft` | One Annex A entry per control, and `FromRun(ComplianceRun)`, `ToMarkdown()` and `Validate()` for the ISO/IEC 27001 Statement of Applicability draft |

`ControlResult.Validate()` rejects an undefined or unknown status, a control with no id, a null findings, evidence or human evidence checklist (or a null entry in one), a finding or evidence item that does not validate, a pass that carries findings or a human evidence checklist, and `NeedsHumanEvidence` without a checklist. `Finding.Validate()` rejects a finding with no rule id, an undefined or unknown severity, or a negative line, and `EvidenceItem.Validate()` rejects evidence with a negative line. `ComplianceRun.Validate()` rejects an undefined or unknown framework, a null control list or control entry, a run that finishes before it starts, and any control that does not validate; both `Serialize` and `Deserialize` call it. `Disclaimer` has no setter, so it always returns `DisclaimerText` and JSON cannot blank it.

## Framework readiness audits

`Soc2Auditor.Audit`, `Iso27001Auditor.Audit` and `HipaaAuditor.Audit` each scan the checkout once through the shared
evidence collectors and return one validated `ComplianceRun` (`framework` `Soc2`, `Iso27001` or `Hipaa`, ids `soc2`,
`iso27001` and `hipaa`) with one `ControlResult` per control in the matching catalog.

```csharp
using AnointedAutomation.Compliance;

CollectorContext context = new CollectorContext("/path/to/the/service");
ComplianceRun soc2 = Soc2Auditor.Audit(context, "1.0.0");
ComplianceRun iso27001 = Iso27001Auditor.Audit(context, "1.0.0");
ComplianceRun hipaa = HipaaAuditor.Audit(context, "1.0.0");
```

`HipaaControlCatalog` maps the Security Rule and the Privacy Rule provisions that leave code evidence: PHI in logs and
in schemas, access control with unique user IDs, audit controls, integrity, person or entity authentication,
transmission security, encryption at rest, automatic logoff and session expiry, minimum-necessary queries, backups,
retention and dependency malware protection. Business associate agreements, the risk analysis, workforce training, the
contingency plan and its restore test, physical safeguards, policies, the Notice of Privacy Practices and accounting of
disclosures stay `NeedsHumanEvidence` with a checklist, so a run never claims a document it cannot read.

The shared checks every framework reuses are: hardcoded credentials, encryption at rest, encryption in transit, access
control, audit logging, retention and deletion, backups, dependency vulnerabilities against the embedded
`Resources/dependency-advisories.json` data, incident-response documents and the data inventory. Dependency advisories
and logging markers are data files, not lists in C# code, and no check calls a network service. A walk never reads the
compliance package's own sources, command-line front end or tests, so the tool's detector pattern strings and its test
fixtures cannot become findings or evidence in its own run. The credential, encryption-in-transit and data-inventory
checks also skip any test harness in the checkout itself (a `test`, `tests`, `testdata`, `spec`, `specs` or
`__tests__` directory, or a directory whose name ends in `.test` or `.tests`, such as a `*.Tests` project), so a
fixture never fails the product.

Controls that code cannot prove (policies, training, risk assessment, change approval, physical security, supplier
agreements, incident procedures, business associate agreements, the Notice of Privacy Practices and accounting of
disclosures) report `NeedsHumanEvidence` with a checklist, never `Pass`. A checkout with no backup configuration also
reports `NeedsHumanEvidence`, because managed backups live outside the repository. These are readiness audits, not
certifications; certification needs an accredited auditor or certification body.

### ISO/IEC 27001 coverage and the Statement of Applicability

`Iso27001ControlCatalog` maps ISO/IEC 27001:2022: the ISMS clauses 4.3, 6.1.2, 6.1.3 and 9.3; the A.5 organisational
controls (asset inventory, classification, access, authentication, supplier security, incidents and privacy); the A.6
people and A.7 physical controls, which stay `NeedsHumanEvidence`; and the A.8 technological controls: privileged access
(8.2), secure authentication (8.5), dependency vulnerabilities (8.8), configuration management (8.9), information
deletion (8.10), data leakage prevention (8.12), backup (8.13), logging (8.15), monitoring (8.16), cryptography (8.24),
secure development (8.25), security requirements (8.26), secure architecture (8.27), secure coding (8.28), security
testing (8.29) and change management (8.32). The new checks fail on a plaintext credential comparison, an insecure
configuration default, an unguarded administrative route, a log call that carries a secret, a string-built query and a
missing security scanner, and they skip test harnesses so a fixture can never fail the product.

`StatementOfApplicabilityDraft.FromRun(run)` turns a finished ISO/IEC 27001 run into one `StatementOfApplicabilityEntry`
per control: the Annex A reference, whether the control applies, the status, the justification and the evidence. A control
the run reported `NotApplicable` becomes an exclusion a person must justify, and `ToMarkdown()` renders the draft as a
review table. The draft is not the approved statement: a person must confirm every justification, justify every
exclusion, add the documents code cannot see and record who approved it. The CLI writes it with `--soa <file>`, which
needs `--framework iso27001`.

### In-process runner and tool contract

`AuditRunner.Run(request, cancellationToken)` is the one typed entry point for any application or agent; the CLI uses
the same dispatch (`AuditRunner.AuditFramework`). It is static: it reads files under the checkout only, never builds or
runs project code, makes no network request and calls no model.

```csharp
AuditRequest request = new AuditRequest { Profile = AuditProfiles.Soc2, RootPath = "/path/to/checkout", maxFiles = 50000 };
request.ExcludePatterns.Add("samples/");
AuditResult result = AuditRunner.Run(request, cancellationToken);
string json = AuditContract.Serialize(result);          // validated first, contract version AuditContract.Version
AuditFindingPage page = result.Page(null, 100);         // findings, stable order, cursor tied to result.RunId
```

- `AuditProfiles.List()` gives the stable profile ids (`soc2`, `iso27001`, `hipaa`, `gdpr`, `appstore-apple`,
  `appstore-google`), their aliases and the artifacts each can return; `AuditProfiles.TryResolve` accepts either.
- `AuditResult.outcome` keeps the cases apart: `Passed`, `ControlsFailed`, `NeedsHumanEvidence` (nothing failed, but
  documents are still owed), `Incomplete` (file limit, unreadable checkout or a collector that threw; never a pass),
  `Canceled` and `InvalidRequest`. Only the first three carry controls. A transport reports its own failures.
- The result holds the run id, tool and rule-set versions, profile, framework, `Scope` (excluded, oversized and
  unreadable files), counts by status, control summaries with their human-evidence checklists, `NewFailingControls`
  when `BaselineFailingControls` was given, and the disclaimer.
- Findings travel as pages of `AuditFinding` (rule id, project relative path, line, severity, message, remediation),
  sorted by control, rule, path, line and message; no evidence lines or source text, and a path that is absolute or
  leaves the checkout fails validation. `includeArtifacts` adds the full run JSON, SARIF, the ISO Statement of
  Applicability or the store draft; it is off by default because those carry evidence lines.
- Results report readiness only, never certification, legal advice or approval.

### CLI and pull request gate

The CLI in `dotnet/AnointedAutomation.Compliance.Cli` runs the same auditors through `AuditRunner`:

```bash
dotnet run --project dotnet/AnointedAutomation.Compliance.Cli --configuration Release -- \
  run --framework soc2 --path . --json soc2-run.json --sarif soc2.sarif --fail-on any
```

`--baseline <file>` with `--fail-on new` fails only when a control fails that did not fail in the baseline, and
`--update-baseline` records the current failures. `--soa <file>` writes the ISO/IEC 27001 Statement of Applicability
draft and needs `--framework iso27001`. `.github/workflows/compliance-audit.yml` runs the four frameworks on
pull requests against `.github/compliance-baselines/`, so a new `Fail` blocks the change while existing debt does not.

`--exclude <glob>` (repeatable) skips more paths on top of the defaults, which skip only generated and vendored content (`.git`, `node_modules`, `bin`, `obj`, `vendor`, `bower_components`, `Pods`, `Carthage`, `.gradle`, `.venv`, `venv`, `__pycache__`, `.next`, `.nuxt`, `.svelte-kit`, `*.min.js`, `*.min.css`, `*.g.cs`, `*.generated.cs`, `*.Designer.cs`). A bare name matches at any depth, `*` stays within a folder, `**` spans folders and a trailing `/` matches folders only. `--max-files <n>` (default 100000) is the most files one scan reads; a checkout over it fails the run with an error naming both options, never a partial report. File text is read on demand through a bounded cache (256 MiB), so a large checkout is not held in memory. Every run carries `scanScope` in the JSON and the same lists in the SARIF run `properties`: the globs, every excluded path (a folder once, ending in `/`), files too large to read, admitted files whose read failed (`unreadableFiles`; the collector that needed one fails with `UnreadableFileException` rather than scanning empty text), and the file limit.
The skills that document the controls and conventions are in
[`skills/compliance/`](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/skills/compliance).

## App-store readiness

`AppStoreAuditor.Audit(context, "1.0.0")` reads the checkout once and returns a validated
[`AppStoreReadiness`](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Compliance/AppStoreReadiness.cs)
with one `ComplianceRun` per store (`framework = ComplianceFramework.AppStores`): the `apple` profile checks
`PrivacyInfo.xcprivacy` and the required-reason APIs, App Privacy label generation, App Tracking Transparency, account
deletion, Sign in with Apple, in-app purchase, `Info.plist` purpose strings, private APIs and App Transport Security; the
`google` profile checks the Data safety draft, target API level, declared permissions, background location and
foreground-service types, account and web deletion, Play Billing and Families flags. Both profiles check the privacy
policy URL, secrets in the bundle and the third-party SDK inventory.

The same call returns an `ApplePrivacyLabelDraft` and a `GoogleDataSafetyDraft` built from the app's API use and the
detected SDKs; `ToPasteText()` renders each as the answers for the store console. Store-console-only items (the two form
submissions, age rating, content questionnaire, screenshots and review notes) are reported as `NeedsHumanEvidence` with a
checklist. A profile whose project file is absent (`Info.plist` for Apple, `AndroidManifest.xml` for Google) reports
every control `NotApplicable`. The skill that documents both profiles and the full control catalog is
[skills/compliance/app-stores/SKILL.md](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/skills/compliance/app-stores/SKILL.md),
with [controls.yaml](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/skills/compliance/app-stores/controls.yaml).
Passing this readiness check does not guarantee store approval.

`SarifExport.ToSarif(run)` validates the run first, then writes one SARIF rule per distinct rule id and one result per finding, mapping severities to `error`, `warning` or `note` and stripping the run root from file paths that sit under it. The driver `version` is left out when the run carries no tool version. Neither a finding with no rule id nor one carrying an undefined severity ever reaches the export: `ToSarif` calls [`ComplianceRun.Validate()`](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Compliance/ComplianceRun.cs), which walks every finding through [`Finding.Validate()`](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Compliance/Finding.cs) and throws `InvalidOperationException` with `"A finding has no rule id."` or `"Finding {id} has an undefined severity {severity}."` respectively. `MapLevel` keeps a default branch that would throw the same undefined-severity message rather than upload the finding as level `none`, but run validation makes it unreachable.

## GDPR readiness

`GdprAuditor.Audit(context, "1.0.0")` reads the checkout once and returns a validated `ComplianceRun` with
`framework = ComplianceFramework.Gdpr`, id `gdpr` and one `ControlResult` per control in `GdprControlCatalog`. The
automated checks cover the personal-data inventory (field, purpose, retention), the lawful basis and consent capture, the
five data-subject rights (access, rectification, erasure, portability and objection), the scheduled retention and
deletion job, log calls that carry raw personal data, the third-party processor endpoints and their transfer mechanism,
the 72-hour breach notification hook and privacy-by-default settings. Findings carry the file, the line and the catalog
remediation.

Controls code cannot prove are reported as `NeedsHumanEvidence` with a checklist instead of a pass: the Article 30
record of processing activities (`GDPR-ROPA`), the processor agreements (`GDPR-PROCESSOR-DPA`), the DPIA (`GDPR-DPIA`),
the DPO appointment (`GDPR-DPO`) and the privacy notice wording (`GDPR-PRIVACY-NOTICE`). The logging markers the log
check matches are data, embedded from `Resources/logging-markers.json`. The skill that documents the procedure and the
full control catalog is
[skills/compliance/gdpr/SKILL.md](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/skills/compliance/gdpr/SKILL.md),
with [controls.yaml](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/skills/compliance/gdpr/controls.yaml).
Passing this readiness check is not a certification; certification needs an accredited auditor.

## Release notes

### 1.0.3: the log-PII control matches logged values, not prose

The GDPR log-PII control matched a personal data word anywhere on a log call line, so a message that only mentioned
the word failed: "the alert email was NOT sent" and "applying the address choice for order {orderId}" both reported
a finding although neither writes personal data. The control now reads the logged values only: an interpolation hole
(`{Email}`, `{remoteIp}`), a format argument or a concatenated identifier such as `customer.Email`. `ip`, `ipaddress`
and `remoteip` are matched as values, so a logged address still fails. Findings are the same for a line that does log a
raw value.

### 1.0.2: test harnesses are not product evidence

The hardcoded-credential, encryption-in-transit and data-inventory checks skipped no test source: they read every code
and configuration file the walk found, so a consumer repository failed SOC 2 and ISO/IEC 27001 controls on its own test
fixtures. They now skip any path where the package's `IsTestSource` rule holds (a `test`, `tests`, `testdata`,
`spec`, `specs` or `__tests__` directory, a directory whose name ends in `.test` or `.tests`, such as
`AnointedAutomation.API.Tests`).
A literal or a plaintext http URL in product source still fails, and the checks report the same file and line as before
for product code. There is no suppression comment: the rule changed, not the finding.

Consumer repositories that pin the CLI or the package should bump the pin to take the fix; the findings under a test
project then clear without an exemption.

## Readiness, not certification

This is an automated readiness check, not a certification. Certification requires an accredited auditor. Controls marked NeedsHumanEvidence need documents or attestations that code cannot prove.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
