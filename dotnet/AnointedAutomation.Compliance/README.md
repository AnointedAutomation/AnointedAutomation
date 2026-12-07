# AnointedAutomation.Compliance

Jesus is King ✝️

Typed results for open-source compliance readiness audits (SOC 2, ISO 27001, HIPAA, GDPR): runs, control results, findings and evidence, serialized to JSON. The package can also emit a SARIF 2.1.0 log for upload to code scanning. Readiness only, not a certification.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Compliance.svg)](https://www.nuget.org/packages/AnointedAutomation.Compliance) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Compliance.svg)](https://www.nuget.org/packages/AnointedAutomation.Compliance)

## Installation

```bash
dotnet add package AnointedAutomation.Compliance
```

- Target framework: `net10.0`
- Dependencies: `Newtonsoft.Json` (through `AnointedAutomation.Objects`)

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
| `ComplianceRun` | `Id`, `framework`, `startedAt`, `finishedAt`, `RootPath`, `ToolVersion`, `Controls`, `Disclaimer` (get-only, always `DisclaimerText`), `CountWithStatus()`, `Validate()` |
| `ComplianceJson` | `Serialize(ComplianceRun)`, `Deserialize(string)` |
| `SarifExport` | `ToSarif(ComplianceRun)`, writes the run as a [SARIF 2.1.0](https://docs.oasis-open.org/sarif/sarif/v2.1.0/sarif-v2.1.0.html) log |

`ControlResult.Validate()` rejects an undefined or unknown status, a control with no id, a null findings, evidence or human evidence checklist (or a null entry in one), a finding or evidence item that does not validate, a pass that carries findings or a human evidence checklist, and `NeedsHumanEvidence` without a checklist. `Finding.Validate()` rejects a finding with no rule id, an undefined or unknown severity, or a negative line, and `EvidenceItem.Validate()` rejects evidence with a negative line. `ComplianceRun.Validate()` rejects an undefined or unknown framework, a null control list or control entry, a run that finishes before it starts, and any control that does not validate; both `Serialize` and `Deserialize` call it. `Disclaimer` has no setter, so it always returns `DisclaimerText` and JSON cannot blank it.

`SarifExport.ToSarif(run)` validates the run first, then writes one SARIF rule per distinct rule id and one result per finding, mapping severities to `error`, `warning` or `note` and stripping the run root from file paths that sit under it. The driver `version` is left out when the run carries no tool version. Neither a finding with no rule id nor one carrying an undefined severity ever reaches the export: `ToSarif` calls [`ComplianceRun.Validate()`](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Compliance/ComplianceRun.cs), which walks every finding through [`Finding.Validate()`](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Compliance/Finding.cs) and throws `InvalidOperationException` with `"A finding has no rule id."` or `"Finding {id} has an undefined severity {severity}."` respectively. `MapLevel` keeps a default branch that would throw the same undefined-severity message rather than upload the finding as level `none`, but run validation makes it unreachable.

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
