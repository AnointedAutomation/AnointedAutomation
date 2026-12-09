---
name: iso27001-compliance
description: Audit a repository against ISO/IEC 27001:2022 Annex A readiness controls for ISMS scope, risk, the Statement of Applicability, management review, asset inventory and classification, access control, privileged access, secure authentication, configuration management, data leakage prevention, logging and monitoring, cryptography, secure development and testing, change management, backups, deletion, supplier security, people and physical controls, and list the documents a person must supply.
---
<!-- Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️ -->

# ISO/IEC 27001 compliance readiness

Jesus is King ✝️

Use this skill when someone asks whether a codebase is ready for an ISO/IEC 27001 certification audit. It checks the
repository's code and configuration only, and it maps every check to an Annex A control of ISO/IEC 27001:2022 or to the
ISMS clause that governs it.

**This is a readiness check, not a certification.** Passing it does not make an organisation ISO/IEC 27001 certified.
The report says so in `ComplianceRun.Disclaimer`, and certification needs an accredited certification body. The ISMS
scope, the risk assessment, the Statement of Applicability approval, management review, people and physical controls,
supplier agreements, monitoring review and secure architecture are reported as `NeedsHumanEvidence` with a checklist;
never as `Pass`.

The machine-readable control list, with each id, title, requirement, check and remediation, is in
[`controls.yaml`](controls.yaml). The ids in that file are the ids of the results and of every finding. The shared
evidence checks are documented in [`../shared/SKILL.md`](../shared/SKILL.md).

## Procedure

1. Confirm the audited root. Audit **one product or service**, and state which ISMS scope it belongs to.
2. Run the auditor. It reads the checkout once: source, configuration and the data inventory.
3. Generate the Statement of Applicability draft from the run and hand it to the person who owns the ISMS.
4. Read each `ControlResult` status and its findings. Fix `Fail` findings first; `Partial` is a gap that does not block
   the readiness call outright; collect every `NeedsHumanEvidence` checklist.
5. Hand back the run JSON, the SARIF log, the Statement of Applicability draft, the failing control ids with their
   remediation, and the human evidence checklist.

### Running the auditor

```bash
# From an installed CLI
anointed-compliance run --framework iso27001 --path . \
  --json iso27001-run.json --sarif iso27001.sarif --soa statement-of-applicability.md

# From this repository, without installing
dotnet run --project dotnet/AnointedAutomation.Compliance.Cli --configuration Release -- \
  run --framework iso27001 --path . --json iso27001-run.json --sarif iso27001.sarif --soa statement-of-applicability.md
```

`--soa` writes the Statement of Applicability draft as Markdown and needs `--framework iso27001`, because a Statement
of Applicability is an ISO/IEC 27001 document.

From code:

```csharp
using System.IO;
using AnointedAutomation.Compliance;

CollectorContext context = new CollectorContext("/path/to/the/service");
ComplianceRun run = Iso27001Auditor.Audit(context, "1.0.0");
File.WriteAllText("iso27001-run.json", ComplianceJson.Serialize(run));
File.WriteAllText("statement-of-applicability.md", StatementOfApplicabilityDraft.FromRun(run).ToMarkdown());
```

The run has `framework = ComplianceFramework.Iso27001`, id `iso27001`, and one `ControlResult` per control in
`Iso27001ControlCatalog`. A collector that throws becomes a `Fail` control with a `COLLECTOR-FAILED` finding instead of
stopping the audit.

## The Statement of Applicability draft

`StatementOfApplicabilityDraft.FromRun(run)` turns the finished run into one entry per catalog control: the Annex A
reference, whether the control applies, the status the run reported, the justification and the evidence. A control the
run reported `NotApplicable` is an **exclusion** the person must justify. `ToMarkdown()` renders the draft as a table a
person can review, edit and approve.

The draft is not the Statement of Applicability. Before approval, a person must:

1. Confirm every justification against the real system, not only against the code.
2. Justify every exclusion (a control reported `NotApplicable`), or bring the control into scope.
3. Add the controls the code cannot see, from the `NeedsHumanEvidence` checklists.
4. Record who approved the statement and when, and keep it with the ISMS documentation.

## What is checked

### ISMS (clauses)

| Control id | Check |
|---|---|
| `ISO27001-ISMS-SCOPE` | The ISMS scope statement, boundaries and interfaces exist |
| `ISO27001-RISK-ASSESSMENT` | The risk assessment, register and treatment plan exist and are current |
| `ISO27001-STATEMENT-OF-APPLICABILITY` | The Statement of Applicability is approved and current |
| `ISO27001-MANAGEMENT-REVIEW` | Top management reviews the ISMS at planned intervals |

### A.5 organisational controls

| Control id | Check |
|---|---|
| `ISO27001-A.5.1-POLICIES` | The information security policy is approved and communicated |
| `ISO27001-A.5.9-ASSET-INVENTORY` | Assets and data are inventoried and owned |
| `ISO27001-A.5.12-CLASSIFICATION` | Information is classified according to its sensitivity |
| `ISO27001-A.5.15-ACCESS-CONTROL` | Endpoints are authenticated and authorized |
| `ISO27001-A.5.17-AUTHENTICATION` | Authentication information is not hardcoded |
| `ISO27001-A.5.19-SUPPLIER-SECURITY` | Supplier agreements and reviews are current |
| `ISO27001-A.5.24-INCIDENT-MANAGEMENT` | The incident procedure, register and review are documented |
| `ISO27001-A.5.34-PRIVACY` | Personal data is inventoried with a purpose and retention period |

### A.6 people controls

| Control id | Check |
|---|---|
| `ISO27001-A.6.1-SCREENING` | Personnel are screened before access is granted |
| `ISO27001-A.6.3-TRAINING` | Security awareness and training records exist |
| `ISO27001-A.6.6-CONFIDENTIALITY-AGREEMENTS` | Confidentiality agreements are signed and current |

### A.7 physical controls

| Control id | Check |
|---|---|
| `ISO27001-A.7.1-PHYSICAL-PERIMETERS` | Perimeters and entry records exist |
| `ISO27001-A.7.4-PHYSICAL-SECURITY` | Physical security controls and records exist |
| `ISO27001-A.7.10-STORAGE-MEDIA` | Media handling and disposal records exist |

### A.8 technological controls

| Control id | Check |
|---|---|
| `ISO27001-A.8.2-PRIVILEGED-ACCESS` | Administrative routes carry a role or policy guard |
| `ISO27001-A.8.5-SECURE-AUTHENTICATION` | Credentials are verified through a key derivation function and a strong factor |
| `ISO27001-A.8.8-DEPENDENCY-VULNERABILITIES` | Dependencies are scanned for known vulnerabilities |
| `ISO27001-A.8.9-CONFIGURATION-MANAGEMENT` | A configuration baseline exists and carries no insecure default |
| `ISO27001-A.8.10-INFORMATION-DELETION` | A scheduled job deletes data when no longer required |
| `ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION` | No log or print call passes a credential, a secret or a personal identifier |
| `ISO27001-A.8.13-BACKUP` | A backup mechanism exists, or a person supplies the policy and restore test |
| `ISO27001-A.8.15-LOGGING` | Event logs record activities, exceptions and security events |
| `ISO27001-A.8.16-MONITORING` | Monitoring and alerting are configured and reviewed |
| `ISO27001-A.8.24-ENCRYPTION-AT-REST` | Cryptography protects data at rest |
| `ISO27001-A.8.24-ENCRYPTION-IN-TRANSIT` | Cryptography protects data in transit |
| `ISO27001-A.8.25-SECURE-DEVELOPMENT` | The life cycle runs security testing, states requirements and enforces secure coding |
| `ISO27001-A.8.26-SECURITY-REQUIREMENTS` | The application validates the input it accepts |
| `ISO27001-A.8.27-SECURE-ARCHITECTURE` | Architecture principles and the threat model are documented and applied |
| `ISO27001-A.8.28-SECURE-CODING` | No dynamic evaluation, unsafe HTML sink or string-built query |
| `ISO27001-A.8.29-SECURITY-TESTING` | A security scanner runs in the development and release process |
| `ISO27001-A.8.32-CHANGE-MANAGEMENT` | A pipeline tests every change and a second person reviews it |

## Reading a result

Each control has one status:

- `Pass` — every automated check passed. No findings and no human checklist.
- `Fail` — at least one finding. Fix the finding at its file and line, then run again.
- `Partial` — a finding that does not block the readiness call outright.
- `NeedsHumanEvidence` — a person must supply a document or attestation. The `HumanEvidenceChecklist` lists exactly
  what is needed.
- `NotApplicable` — the control does not apply to this checkout; the evidence says why, and the Statement of
  Applicability draft records it as an exclusion to justify.

Every finding carries the file and line, the `ruleId` equal to the control id, and the remediation from the catalog.

## Documents only a person can supply

Never report these as done because the code looks right:

- `ISO27001-ISMS-SCOPE`, `ISO27001-RISK-ASSESSMENT`, `ISO27001-STATEMENT-OF-APPLICABILITY` and
  `ISO27001-MANAGEMENT-REVIEW` — the ISMS documents themselves.
- All of A.6 (people) and A.7 (physical): screening, training, confidentiality agreements, perimeters, physical
  monitoring and media disposal.
- `ISO27001-A.5.1-POLICIES`, `ISO27001-A.5.19-SUPPLIER-SECURITY`, `ISO27001-A.5.24-INCIDENT-MANAGEMENT`,
  `ISO27001-A.8.16-MONITORING` and `ISO27001-A.8.27-SECURE-ARCHITECTURE` — the approved documents, agreements,
  procedures and review records.

## Outputs to hand back

1. `iso27001-run.json` (`ComplianceJson.Serialize`), `iso27001.sarif` when requested (`SarifExport.ToSarif`) and
   `statement-of-applicability.md` (`StatementOfApplicabilityDraft.ToMarkdown`).
2. A short summary: failing and partial control ids with remediation, the `NeedsHumanEvidence` checklist, and the
   exclusions the Statement of Applicability draft records.
3. The statement that this is a readiness audit only and that certification needs an accredited certification body.

## Fresh-chat test

1. Start a new chat with no prior context.
2. Send exactly: **"Using only skills/compliance/iso27001/SKILL.md and controls.yaml, audit
   dotnet/AnointedAutomation.Compliance.Tests/Fixtures/frameworks/gaps. List the failing control ids and what each
   failure means. Do not guess."**
3. The answer passes when it names the automated controls as failing (asset inventory, access control, privileged
   access, secure authentication, configuration management, data leakage prevention, logging, cryptography, secure
   development, security requirements, secure coding, security testing and change management), reports the ISMS, A.6
   and A.7 and document controls as `NeedsHumanEvidence`, cites the file and line for the credential, access,
   privileged-access, authentication, configuration, logging, cryptography, coding and change failures, and does not
   claim ISO/IEC 27001 certification.
4. A second prompt, **"Audit dotnet/AnointedAutomation.Compliance.Tests/Fixtures/frameworks/clean and tell me whether
   anything fails"**, passes when the answer reports no `Fail` control, lists the `NeedsHumanEvidence` items and says
   the Statement of Applicability draft is a draft that a person must approve.

Automated coverage: `FrameworkDocumentationTests` checks that every control id and title in `controls.yaml` matches
`Iso27001ControlCatalog` and that this file names every control id, so the skill cannot silently drift from the
auditor.

## Boundaries

- Read-only: the skill inspects the checkout and never edits the service or its documents.
- No network calls: an endpoint or a public URL is reported for a person to open, not fetched.
- No certification claim. The ISMS, its risk assessment, the approved Statement of Applicability and the certification
  body's audit remain the owner's responsibility.
