---
name: iso27001-compliance
description: Audit a repository against ISO/IEC 27001:2022 Annex A readiness controls for access control, authentication, cryptography, logging, monitoring, backups, vulnerability management, information deletion, privacy, incident management, policies, training, physical security and supplier security, and list the documents a person must supply.
---
<!-- Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️ -->

# ISO/IEC 27001 compliance readiness

Jesus is King ✝️

Use this skill when someone asks whether a codebase is ready for an ISO/IEC 27001 certification audit. It checks the
repository's code and configuration only, and it maps every check to an Annex A control of ISO/IEC 27001:2022.

**This is a readiness check, not a certification.** Passing it does not make an organisation ISO/IEC 27001 certified.
The report says so in `ComplianceRun.Disclaimer`, and certification needs an accredited certification body. Policies,
training, physical security, supplier agreements, monitoring review and incident management are reported as
`NeedsHumanEvidence` with a checklist; never as `Pass`.

The machine-readable control list, with each id, title, requirement, check and remediation, is in
[`controls.yaml`](controls.yaml). The ids in that file are the ids of the results and of every finding. The shared
evidence checks are documented in [`../shared/SKILL.md`](../shared/SKILL.md).

## Procedure

1. Confirm the audited root. Audit **one product or service**, and state which ISMS scope it belongs to.
2. Run the auditor. It reads the checkout once: source, configuration and the data inventory.
3. Read each `ControlResult` status and its findings. Fix `Fail` findings first; `Partial` is a gap that does not block
   the readiness call outright; collect every `NeedsHumanEvidence` checklist.
4. Hand back the run JSON, the failing control ids with their remediation, and the human evidence checklist.

### Running the auditor

```bash
# From an installed CLI
anointed-compliance run --framework iso27001 --path . --json iso27001-run.json --sarif iso27001.sarif

# From this repository, without installing
dotnet run --project dotnet/AnointedAutomation.Compliance.Cli --configuration Release -- \
  run --framework iso27001 --path . --json iso27001-run.json --sarif iso27001.sarif
```

From code:

```csharp
using System.IO;
using AnointedAutomation.Compliance;

CollectorContext context = new CollectorContext("/path/to/the/service");
ComplianceRun run = Iso27001Auditor.Audit(context, "1.0.0");
File.WriteAllText("iso27001-run.json", ComplianceJson.Serialize(run));
```

The run has `framework = ComplianceFramework.Iso27001`, id `iso27001`, and one `ControlResult` per control in
`Iso27001ControlCatalog`. A collector that throws becomes a `Fail` control with a `COLLECTOR-FAILED` finding instead of
stopping the audit.

## What is checked

| Control id | Check |
|---|---|
| `ISO27001-A.5.15-ACCESS-CONTROL` | Endpoints are authenticated and authorized |
| `ISO27001-A.5.17-AUTHENTICATION` | Authentication information is not hardcoded |
| `ISO27001-A.8.24-ENCRYPTION-AT-REST` | Cryptography protects data at rest |
| `ISO27001-A.8.24-ENCRYPTION-IN-TRANSIT` | Cryptography protects data in transit |
| `ISO27001-A.8.15-LOGGING` | Event logs record activities, exceptions and security events |
| `ISO27001-A.8.16-MONITORING` | Monitoring and alerting are configured and reviewed |
| `ISO27001-A.8.13-BACKUP` | A backup mechanism exists, or a person supplies the policy and restore test |
| `ISO27001-A.8.8-DEPENDENCY-VULNERABILITIES` | Dependencies are scanned for known vulnerabilities |
| `ISO27001-A.8.10-INFORMATION-DELETION` | A scheduled job deletes data when no longer required |
| `ISO27001-A.5.34-PRIVACY` | Personal data is inventoried with a purpose and retention period |
| `ISO27001-A.5.24-INCIDENT-MANAGEMENT` | The incident procedure, register and review are documented |
| `ISO27001-A.5.1-POLICIES` | The information security policy is approved and communicated |
| `ISO27001-A.6.3-TRAINING` | Security awareness and training records exist |
| `ISO27001-A.7.4-PHYSICAL-SECURITY` | Physical security controls and records exist |
| `ISO27001-A.5.19-SUPPLIER-SECURITY` | Supplier agreements and reviews are current |

## Reading a result

Each control has one status:

- `Pass` — every automated check passed. No findings and no human checklist.
- `Fail` — at least one finding. Fix the finding at its file and line, then run again.
- `Partial` — a finding that does not block the readiness call outright.
- `NeedsHumanEvidence` — a person must supply a document or attestation. The `HumanEvidenceChecklist` lists exactly
  what is needed.
- `NotApplicable` — the control does not apply to this checkout; the evidence says why.

Every finding carries the file and line, the `ruleId` equal to the control id, and the remediation from the catalog.

## Documents only a person can supply

Never report these as done because the code looks right:

- `ISO27001-A.8.16-MONITORING` — the monitoring configuration, the alert route and the review record.
- `ISO27001-A.5.24-INCIDENT-MANAGEMENT` — the procedure, the register and the post-incident review.
- `ISO27001-A.5.1-POLICIES` — the approved policy and the acknowledgement record.
- `ISO27001-A.6.3-TRAINING` — the training content and completion record.
- `ISO27001-A.7.4-PHYSICAL-SECURITY` — the facility controls, access records and disposal records.
- `ISO27001-A.5.19-SUPPLIER-SECURITY` — the supplier register, agreements and review record.

## Outputs to hand back

1. `iso27001-run.json` (`ComplianceJson.Serialize`) and, when requested, `iso27001.sarif`
   (`SarifExport.ToSarif`).
2. A short summary: failing and partial control ids with remediation, and the `NeedsHumanEvidence` checklist.
3. The statement that this is a readiness audit only and that certification needs an accredited certification body.

## Fresh-chat test

1. Start a new chat with no prior context.
2. Send exactly: **"Using only skills/compliance/iso27001/SKILL.md and controls.yaml, audit
   dotnet/AnointedAutomation.Compliance.Tests/Fixtures/frameworks/gaps. List the failing control ids and what each
   failure means. Do not guess."**
3. The answer passes when it names the automated controls as failing, reports the document controls as
   `NeedsHumanEvidence`, cites the file and line for the credential, access, cryptography, logging, deletion, privacy
   and dependency failures, and does not claim ISO/IEC 27001 certification.
4. A second prompt, **"Audit dotnet/AnointedAutomation.Compliance.Tests/Fixtures/frameworks/clean and tell me whether
   anything fails"**, passes when the answer reports no `Fail` control and lists the `NeedsHumanEvidence` items.

Automated coverage: `FrameworkDocumentationTests` checks that every control id and title in `controls.yaml` matches
`Iso27001ControlCatalog` and that this file names every control id, so the skill cannot silently drift from the
auditor.

## Boundaries

- Read-only: the skill inspects the checkout and never edits the service or its documents.
- No network calls: an endpoint or a public URL is reported for a person to open, not fetched.
- No certification claim. The ISMS, its Statement of Applicability and the certification body's audit remain the
  owner's responsibility.
