---
name: soc2-compliance
description: Audit a repository against SOC 2 Trust Services Criteria readiness controls for logical access (authentication, MFA, least privilege, secrets), monitoring (audit logging, catch logging, alerting, incident response), change management (protected branches, required reviews, CI), vendor risk (dependency inventory, CVEs, contracts), availability (backups, health checks), confidentiality (encryption at rest and in transit, key rotation), risk assessment, policies, HR onboarding and offboarding, board oversight and training, and list the documents a person must supply.
---
<!-- Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️ -->

# SOC 2 compliance readiness

Jesus is King ✝️

Use this skill when someone asks whether a codebase is ready for a SOC 2 report. It checks the repository's code and
configuration only, and it maps every check to a Trust Services Criterion.

**This is a readiness check, not a certification.** Passing it does not make an organisation SOC 2 compliant. The
report says so in `ComplianceRun.Disclaimer`, and a SOC 2 report needs an accredited auditor. Policies, training,
vendor contracts, HR onboarding and offboarding, board oversight, physical security, risk assessment and management
review are reported as `NeedsHumanEvidence` with a checklist; never as `Pass`.

The machine-readable control list, with each id, title, requirement, check and remediation, is in
[`controls.yaml`](controls.yaml). The ids in that file are the ids of the results and of every finding. The shared
evidence checks are documented in [`../shared/SKILL.md`](../shared/SKILL.md).

## Procedure

1. Confirm the audited root. Audit **one product or service** in one run: controls met by one service are not credited
   to another.
2. Run the auditor. It reads the checkout once: source, configuration and the data inventory.
3. Read each `ControlResult` status and its findings. Fix `Fail` findings first; `Partial` is a gap that does not block
   the readiness call outright; collect every `NeedsHumanEvidence` checklist.
4. Hand back the run JSON, the failing control ids with their remediation, and the human evidence checklist.

### Running the auditor

```bash
# From an installed CLI
anointed-compliance run --framework soc2 --path . --json soc2-run.json --sarif soc2.sarif

# From this repository, without installing
dotnet run --project dotnet/AnointedAutomation.Compliance.Cli --configuration Release -- \
  run --framework soc2 --path . --json soc2-run.json --sarif soc2.sarif
```

From code:

```csharp
using System.IO;
using AnointedAutomation.Compliance;

CollectorContext context = new CollectorContext("/path/to/the/service");
ComplianceRun run = Soc2Auditor.Audit(context, "1.0.0");
File.WriteAllText("soc2-run.json", ComplianceJson.Serialize(run));
```

The run has `framework = ComplianceFramework.Soc2`, id `soc2`, and one `ControlResult` per control in
`Soc2ControlCatalog`. A collector that throws becomes a `Fail` control with a `COLLECTOR-FAILED` finding instead of
stopping the audit.

## What is checked

| Control id | Check |
|---|---|
| `SOC2-CC6-ACCESS-CONTROL` | Endpoints are authenticated and authorized |
| `SOC2-CC6-MFA` | Authentication is paired with a multi-factor marker |
| `SOC2-CC6-LEAST-PRIVILEGE` | Endpoints require a role, permission or policy, not just a signed-in user; not applicable for a library checkout that ships no deployment artifact |
| `SOC2-CC6-SECRETS` | No credential is hardcoded in source or configuration |
| `SOC2-CC6-ENCRYPTION-AT-REST` | A data store is encrypted at rest |
| `SOC2-CC6-ENCRYPTION-IN-TRANSIT` | No plaintext endpoint is used and TLS is enforced |
| `SOC2-CC7-AUDIT-LOGGING` | Security-relevant events reach an audit trail |
| `SOC2-CC7-ERROR-LOGGING` | Every production catch block writes the caught exception to the log |
| `SOC2-CC7-ALERTING` | Security events raise an alert to a monitored route |
| `SOC2-CC7-INCIDENT-RESPONSE` | The incident response program is documented and current |
| `SOC2-CC8-CI` | A pipeline tests or builds every change |
| `SOC2-CC8-CODE-REVIEW` | A code owner file or review setting requires a second person |
| `SOC2-CC8-PROTECTED-BRANCHES` | The release branch is protected, or a person supplies the host settings |
| `SOC2-CC8-CHANGE-MANAGEMENT` | Changes are authorized, tested and reviewed before release |
| `SOC2-CC9-VENDOR-INVENTORY` | A dependency manifest or lock file inventories third parties |
| `SOC2-CC9-VENDOR-CONTRACTS` | Vendor contracts and security assessments are current |
| `SOC2-A1-BACKUPS` | A backup mechanism exists, or a person supplies the policy and restore test |
| `SOC2-A1-HEALTH-CHECKS` | A service exposes a health or readiness endpoint |
| `SOC2-C1-DATA-INVENTORY` | Confidential data is inventoried with a purpose and retention period |
| `SOC2-C1-KEY-ROTATION` | Key and credential material is rotated |
| `SOC2-P4-RETENTION` | A scheduled job deletes data when its retention period ends |
| `SOC2-CC7-DEPENDENCY-VULNERABILITIES` | No dependency is below a known fixed version and a scanner is configured |
| `SOC2-CC3-RISK-ASSESSMENT` | Risks are identified and assessed on a schedule |
| `SOC2-CC1-POLICIES` | Security policies are documented, approved and communicated |
| `SOC2-CC1-HR-ONBOARDING` | Access is granted and removed through HR onboarding and offboarding |
| `SOC2-CC1-BOARD-OVERSIGHT` | The board or an equivalent body oversees the security program |
| `SOC2-CC2-TRAINING` | Personnel are trained on their security responsibilities |

Three checks depend on the shape of the checkout and can be `NotApplicable`: MFA without authentication, least
privilege and health checks without an endpoint, and key rotation without key or credential material. A control that
needs a document or a setting outside the repository reports `NeedsHumanEvidence`, never `Pass`.

## Reading a result

Each control has one status:

- `Pass` — every automated check passed. No findings and no human checklist.
- `Fail` — at least one finding. Fix the finding at its file and line, then run again.
- `Partial` — a finding that does not block the readiness call outright.
- `NeedsHumanEvidence` — a person must supply a document or attestation. The `HumanEvidenceChecklist` lists exactly
  what is needed.
- `NotApplicable` — the control does not apply to this checkout; the evidence says why (for example, no data store or
  no endpoint).

Every finding carries the file and line, the `ruleId` equal to the control id, and the remediation from the catalog.

## Documents only a person can supply

Never report these as done because the code looks right:

- `SOC2-CC7-INCIDENT-RESPONSE` — the incident response plan, the incident log and the post-incident review.
- `SOC2-CC8-PROTECTED-BRANCHES` — the host's protected-branch rule and its required checks, unless they are committed.
- `SOC2-CC8-CHANGE-MANAGEMENT` — the change approval and reviewer record for each release.
- `SOC2-CC9-VENDOR-CONTRACTS` — the contract or data processing agreement and the security assessment for each vendor.
- `SOC2-CC3-RISK-ASSESSMENT` — the signed risk assessment and its review schedule.
- `SOC2-CC1-POLICIES` — the approved policies and the staff acknowledgement record.
- `SOC2-CC1-HR-ONBOARDING` — the onboarding and offboarding checklists, the access grant and the access revocation.
- `SOC2-CC1-BOARD-OVERSIGHT` — the board minutes, the oversight charter and the management review.
- `SOC2-CC2-TRAINING` — the training content and completion record.

## Outputs to hand back

1. `soc2-run.json` (`ComplianceJson.Serialize`) and, when requested, `soc2.sarif` (`SarifExport.ToSarif`).
2. A short summary: failing and partial control ids with remediation, and the `NeedsHumanEvidence` checklist.
3. The statement that this is a readiness audit only and that certification needs an accredited auditor.

## Fresh-chat test

1. Start a new chat with no prior context.
2. Send exactly: **"Using only skills/compliance/soc2/SKILL.md and controls.yaml, audit
   dotnet/AnointedAutomation.Compliance.Tests/Fixtures/frameworks/gaps. List the failing control ids and what each
   failure means. Do not guess."**
3. The answer passes when it names the automated controls as failing, reports the document controls as
   `NeedsHumanEvidence`, cites the file and line for the secret, access, least-privilege, encryption, audit,
   catch-logging, alerting, CI, code-review, health, key-rotation, retention, inventory and dependency failures, and does
   not claim SOC 2 compliance or certification.
4. A second prompt, **"Audit dotnet/AnointedAutomation.Compliance.Tests/Fixtures/frameworks/clean and tell me whether
   anything fails"**, passes when the answer reports no `Fail` control and lists the `NeedsHumanEvidence` items.

Automated coverage: `FrameworkDocumentationTests` checks that every control id and title in `controls.yaml` matches
`Soc2ControlCatalog` and that this file names every control id, so the skill cannot silently drift from the auditor.

## Boundaries

- Read-only: the skill inspects the checkout and never edits the service or its documents.
- No network calls: an endpoint or a public URL is reported for a person to open, not fetched.
- No audit opinion and no certification claim. The service organisation's controls and the auditor's report remain the
  owner's responsibility.
