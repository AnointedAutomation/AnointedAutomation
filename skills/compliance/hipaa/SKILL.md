---
name: hipaa-compliance
description: Audit a repository against HIPAA Security and Privacy Rule readiness controls for PHI access control and unique user IDs, person and entity authentication, encryption at rest and in transit, audit controls, PHI in logs and schemas, integrity, automatic logoff, minimum-necessary queries, backups and restore tests, risk analysis, incident procedures, training, physical safeguards, policies, the Notice of Privacy Practices, accounting of disclosures, business associate agreements, PHI inventory, retention and malware protection, and list the documents a person must supply.
---
<!-- Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️ -->

# HIPAA compliance readiness

Jesus is King ✝️

Use this skill when someone asks whether a codebase that handles protected health information (PHI) is ready for a
HIPAA review. It checks the repository's code and configuration only, and it maps every check to a HIPAA Security Rule
or Privacy Rule provision.

**This is a readiness check, not a certification.** Passing it does not make an organisation HIPAA compliant. The
report says so in `ComplianceRun.Disclaimer`, and compliance is judged by the Department of Health and Human Services
and by the covered entity's own risk analysis; no tool can make an organisation accredited. Policies, training, physical safeguards, risk analysis, business
associate agreements, the Notice of Privacy Practices and accounting of disclosures are reported as
`NeedsHumanEvidence` with a checklist; never as `Pass`.

The machine-readable control list, with each id, title, requirement, check and remediation, is in
[`controls.yaml`](controls.yaml). The ids in that file are the ids of the results and of every finding. The shared
evidence checks are documented in [`../shared/SKILL.md`](../shared/SKILL.md).

## Procedure

1. Confirm the audited root and the role: covered entity, business associate, or a component that handles PHI for one
   of them. Audit **one system** in one run.
2. Run the auditor. It reads the checkout once: source, configuration and the data inventory.
3. Read each `ControlResult` status and its findings. Fix `Fail` findings first; `Partial` is a gap that does not block
   the readiness call outright; collect every `NeedsHumanEvidence` checklist.
4. Hand back the run JSON, the failing control ids with their remediation, and the human evidence checklist.

### Running the auditor

```bash
# From an installed CLI
anointed-compliance run --framework hipaa --path . --json hipaa-run.json --sarif hipaa.sarif

# From this repository, without installing
dotnet run --project dotnet/AnointedAutomation.Compliance.Cli --configuration Release -- \
  run --framework hipaa --path . --json hipaa-run.json --sarif hipaa.sarif
```

From code:

```csharp
using System.IO;
using AnointedAutomation.Compliance;

CollectorContext context = new CollectorContext("/path/to/the/service");
ComplianceRun run = HipaaAuditor.Audit(context, "1.0.0");
File.WriteAllText("hipaa-run.json", ComplianceJson.Serialize(run));
```

The run has `framework = ComplianceFramework.Hipaa`, id `hipaa`, and one `ControlResult` per control in
`HipaaControlCatalog`. A collector that throws becomes a `Fail` control with a `COLLECTOR-FAILED` finding instead of
stopping the audit.

## What is checked

| Control id | Check |
|---|---|
| `HIPAA-164.312(a)(1)-ACCESS-CONTROL` | PHI endpoints are authenticated and authorized |
| `HIPAA-164.312(a)(2)(iv)-ENCRYPTION-AT-REST` | A PHI data store is encrypted at rest |
| `HIPAA-164.312(e)(1)-ENCRYPTION-IN-TRANSIT` | PHI in transit is protected with TLS |
| `HIPAA-164.312(b)-AUDIT-CONTROLS` | PHI access reaches an audit trail |
| `HIPAA-164.308(a)(7)-BACKUP` | A backup mechanism exists, or a person supplies the policy and restore test |
| `HIPAA-164.308(a)(1)(ii)(A)-RISK-ANALYSIS` | The risk analysis is current |
| `HIPAA-164.308(a)(6)-INCIDENT-PROCEDURES` | The security incident procedure is documented and followed |
| `HIPAA-164.308(a)(5)-TRAINING` | Workforce security awareness training records exist |
| `HIPAA-164.310-PHYSICAL-SAFEGUARDS` | Physical safeguards and records exist |
| `HIPAA-164.316-POLICIES` | Security policies and procedures are documented and retained |
| `HIPAA-164.530(b)-PRIVACY-NOTICE` | The Notice of Privacy Practices is published and provided |
| `HIPAA-164.528-ACCOUNTING-OF-DISCLOSURES` | Disclosures of PHI are tracked |
| `HIPAA-164.308(b)-BUSINESS-ASSOCIATE-AGREEMENTS` | Business associate agreements cover every PHI processor |
| `HIPAA-PHI-DATA-INVENTORY` | PHI is inventoried with a purpose and retention period |
| `HIPAA-164.530(j)-RETENTION` | A scheduled job deletes PHI when its retention period ends |
| `HIPAA-164.308(a)(5)(ii)(B)-MALWARE-PROTECTION` | Dependencies are scanned for known vulnerabilities |
| `HIPAA-164.312(a)(2)(i)-UNIQUE-USER-IDS` | Every account is an individual identity, not a shared or default login |
| `HIPAA-164.312(d)-PERSON-AUTHENTICATION` | Authentication verifies a credential, a key or a second factor |
| `HIPAA-164.312(c)(1)-INTEGRITY` | Stored data is hashed, signed or checksummed |
| `HIPAA-164.312(a)(2)(iii)-AUTOMATIC-LOGOFF` | An idle timeout or token lifetime ends the session |
| `HIPAA-164.312(b)-PHI-IN-LOGS` | No log, print or trace call carries a PHI value |
| `HIPAA-PHI-SCHEMAS` | PHI fields in schemas and models carry a protection marker |
| `HIPAA-164.502(b)-MINIMUM-NECESSARY` | PHI queries name their columns instead of selecting every one |
| `HIPAA-164.308(a)(7)(ii)(D)-RESTORE-TEST` | The restore test and disaster recovery plan are supplied by a person |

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

- `HIPAA-164.308(a)(1)(ii)(A)-RISK-ANALYSIS` — the risk analysis and its review schedule.
- `HIPAA-164.308(a)(6)-INCIDENT-PROCEDURES` — the incident procedure, the incident log and the review.
- `HIPAA-164.308(a)(5)-TRAINING` — the training content and completion record.
- `HIPAA-164.310-PHYSICAL-SAFEGUARDS` — the facility, workstation, device and media records.
- `HIPAA-164.316-POLICIES` — the approved policies and their retention.
- `HIPAA-164.530(b)-PRIVACY-NOTICE` — the current Notice of Privacy Practices.
- `HIPAA-164.528-ACCOUNTING-OF-DISCLOSURES` — the disclosure log.
- `HIPAA-164.308(b)-BUSINESS-ASSOCIATE-AGREEMENTS` — the signed agreements with every PHI processor.
- `HIPAA-164.308(a)(7)(ii)(D)-RESTORE-TEST` — the restore test record and the disaster recovery plan.

## Outputs to hand back

1. `hipaa-run.json` (`ComplianceJson.Serialize`) and, when requested, `hipaa.sarif` (`SarifExport.ToSarif`).
2. A short summary: failing and partial control ids with remediation, and the `NeedsHumanEvidence` checklist.
3. The statement that this is a readiness audit only and that compliance is judged by HHS and the covered entity's
   risk analysis, not by this tool.

## Fresh-chat test

1. Start a new chat with no prior context.
2. Send exactly: **"Using only skills/compliance/hipaa/SKILL.md and controls.yaml, audit
   dotnet/AnointedAutomation.Compliance.Tests/Fixtures/frameworks/gaps. List the failing control ids and what each
   failure means. Do not guess."**
3. The answer passes when it names the automated controls as failing (including unique user IDs, person
   authentication, integrity, automatic logoff, PHI in logs, PHI schemas and minimum necessary), reports the document
   controls as `NeedsHumanEvidence` (including the restore test), cites the file and line for the access, encryption,
   audit, retention, PHI inventory, dependency, log and schema failures, and does not claim HIPAA compliance.
4. A second prompt, **"Audit dotnet/AnointedAutomation.Compliance.Tests/Fixtures/frameworks/clean and tell me whether
   anything fails"**, passes when the answer reports no `Fail` control and lists the `NeedsHumanEvidence` items.

Automated coverage: `FrameworkDocumentationTests` checks that every control id and title in `controls.yaml` matches
`HipaaControlCatalog` and that this file names every control id, so the skill cannot silently drift from the auditor.

## Boundaries

- Read-only: the skill inspects the checkout and never edits the service or its documents.
- No network calls: an endpoint or a public URL is reported for a person to open, not fetched.
- No legal advice and no compliance claim. Nothing here accredits the organisation. The covered entity's risk
  analysis, policies and HHS filings remain the owner's responsibility.
