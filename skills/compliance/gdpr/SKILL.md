---
name: gdpr-compliance
description: Audit a repository against GDPR readiness controls for personal-data inventory, lawful basis, data-subject rights, retention, log pseudonymisation, transfers, breach notification and privacy by default, and list the documents a person must supply.
---
<!-- Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️ -->

# GDPR compliance readiness

Jesus is King ✝️

Use this skill when someone asks whether a codebase is ready for GDPR, or asks for a personal-data inventory,
data-subject rights checks, retention checks, a log-PII review, a transfer inventory or a breach-notification review.
It checks the repository's code and configuration only.

**This is a readiness check, not a certification.** Passing it does not make an organisation GDPR compliant. The
report says so in `ComplianceRun.Disclaimer`, and certification needs an accredited auditor. Documents code cannot
prove, such as the Article 30 record, processor agreements, a DPIA, the DPO appointment and the privacy notice wording,
are reported as `NeedsHumanEvidence` with a checklist; a person must supply them.

The machine-readable control list, with each id, title, requirement, check and remediation, is in
[`controls.yaml`](controls.yaml). The ids in that file are the ids of the results and of every finding.

## Procedure

1. Confirm the audited root. Audit **one product or service**, not a whole monorepo in one run: a field one service
   handles must not be credited to another.
2. Run the auditor. It reads the checkout once: source in C#, TypeScript, JavaScript, Python, Java, Kotlin, Go, Ruby,
   PHP, Swift, Objective-C, Rust, Scala, Vue and Svelte, plus YAML, JSON, TOML, XML, Markdown and text files.
3. Read each `ControlResult` status and its findings. Fix `Fail` findings first; `Partial` means a gap that does not
   block the readiness call outright; collect every `NeedsHumanEvidence` checklist.
4. Hand back the run JSON, the failing control ids with their remediation, and the human evidence checklist.

### Running the auditor

```csharp
using System.IO;
using AnointedAutomation.Compliance;

CollectorContext context = new CollectorContext("/path/to/the/service");
ComplianceRun run = GdprAuditor.Audit(context, "1.0.0");
File.WriteAllText("gdpr-run.json", ComplianceJson.Serialize(run));
```

A temporary console project is enough:

```bash
dotnet new console -o /tmp/gdpr-audit
dotnet add /tmp/gdpr-audit reference dotnet/AnointedAutomation.Compliance/AnointedAutomation.Compliance.csproj
# replace /tmp/gdpr-audit/Program.cs with the snippet above
dotnet run --project /tmp/gdpr-audit
```

The run is validated before it is returned, has `framework = ComplianceFramework.Gdpr`, id `gdpr`, and one
`ControlResult` per control in `GdprControlCatalog`. A collector that throws becomes a `Fail` control with a
`COLLECTOR-FAILED` finding instead of stopping the audit. `GdprAuditor.BreachNotificationDeadlineHours` is the 72-hour
Article 33 deadline the breach check enforces.

## Conventions the checks use

- **Data inventory.** A file named `data-inventory.yaml`, `data-inventory.yml`, `personal-data-inventory.yaml` or
  `personal-data-inventory.yml` anywhere under the root. Each YAML list item is one field:

  ```yaml
  personalData:
    - field: customer.email
      purpose: account sign-in
      retention: 24 months after account closure
      lawfulBasis: contract
  ```

  The audit requires `field`, `purpose` and `retention` on every entry, and a `lawfulBasis` for the lawful-basis
  control. A `lawfulBasis` containing `consent` requires a source file that records the consent with a policy version
  and a timestamp.
- **Detected personal data.** `email`, `fullName`, `dateOfBirth`, `ipAddress`, `phone`, `postalAddress`, `nationalId`,
  `passport`, `iban`, `biometric` and `health`, matched on their common names in source. Every detected field must be
  named by an inventory entry.
- **Data-subject rights.** A route, endpoint or handler name carrying one of the tokens listed in `controls.yaml`
  (`gdpr/access`, `gdpr/rectify`, `gdpr/erase`, `gdpr/export`, `gdpr/object`, and their long forms).
- **Retention job.** A source file that mentions retention and deletes, purges, erases, anonymises or removes data,
  with a scheduled trigger (`cron`, `schedule`, `BackgroundService`, `IHostedService`, `timer`, `Quartz`, `Hangfire`).
- **Logs.** A logging call that also carries a personal data word fails unless the same line pseudonymises, redacts,
  masks, hashes, anonymises, tokenises or HMACs the value.
- **Transfers.** A known processor endpoint (SendGrid, Stripe, Twilio, OpenAI, Google APIs, AWS, Sentry, Segment,
  Auth0, Mailchimp, HubSpot, Salesforce, Datadog, Mixpanel, Braze, Iterable, Postmark, Mailgun) needs a transfer
  document named for transfers, or one that states an adequacy decision, the standard contractual clauses, binding
  corporate rules or the data privacy framework, and that names every processor.
- **Breach hook.** A source file that mentions a breach, reports it and enforces the 72-hour deadline. A library
  checkout (it publishes packages and ships no deployment configuration: no Dockerfile, compose file, Kubernetes
  workload manifest, serverless file or Platform-as-a-Service build file) reports the control as not applicable instead,
  because the Article 33 duty belongs to the organisation that operates the service.
- **Privacy by default.** A marketing, tracking, analytics, advertising, profiling, newsletter, sharing, optional or
  consent setting that defaults to `true` fails.
- **Privacy notice.** A file whose path names a privacy notice or privacy policy, or an http(s) URL whose path names
  one. Its presence is human evidence, never a pass, because the wording has to be reviewed.

## What is checked

| Control id | Check |
|---|---|
| `GDPR-DATA-INVENTORY` | Every personal data field the code handles is inventoried with a purpose and a retention period |
| `GDPR-LAWFUL-BASIS` | Every inventoried field declares a lawful basis, and consent-based processing records who consented, when and to which version |
| `GDPR-DSR-ACCESS` | A data-subject access endpoint or handler exists |
| `GDPR-DSR-RECTIFICATION` | A rectification endpoint or handler exists |
| `GDPR-DSR-ERASURE` | An erasure endpoint or handler exists |
| `GDPR-DSR-PORTABILITY` | A portability endpoint or handler exists |
| `GDPR-DSR-OBJECTION` | An objection or restriction of processing endpoint or handler exists |
| `GDPR-RETENTION-JOBS` | A scheduled job deletes personal data when its retention period ends |
| `GDPR-LOG-PII` | Log calls never write raw personal data to logs |
| `GDPR-TRANSFERS` | Every third-party processor endpoint the code calls is covered by a documented transfer mechanism |
| `GDPR-BREACH-NOTIFICATION` | A personal data breach hook notifies the supervisory authority within 72 hours |
| `GDPR-PRIVACY-BY-DEFAULT` | Privacy settings default to off, so the least data is processed without a choice |
| `GDPR-PRIVACY-NOTICE` | A privacy notice exists and its wording is reviewed by a person |
| `GDPR-ROPA` | The Article 30 record of processing activities is held and kept current |
| `GDPR-PROCESSOR-DPA` | Every processor has a signed data processing agreement |
| `GDPR-DPIA` | A data protection impact assessment is held for high-risk processing |
| `GDPR-DPO` | The data protection officer appointment and contact details are recorded |

## Reading a result

Each control has one status:

- `Pass` — every automated check passed. No findings and no human checklist.
- `Fail` — at least one finding. Fix the finding at its file and line, then run again.
- `Partial` — a finding that does not block the readiness call outright, such as a retention job with no schedule or
  a transfer document that forgets one processor.
- `NeedsHumanEvidence` — a person must supply a document or attestation. The `HumanEvidenceChecklist` lists exactly
  what is needed.
- `NotApplicable` — the control does not apply to this checkout; the evidence says why (for example, no personal data
  and no inventory, or no third-party processor endpoint).

Every finding carries the file and line, the `ruleId` equal to the control id, and the remediation from the catalog.

## Documents only a person can supply

Never report these as done because the code looks right:

- `GDPR-ROPA` — the Article 30 record of processing activities, or the documented exemption.
- `GDPR-PROCESSOR-DPA` — a signed data processing agreement with every processor, including every one the code calls.
- `GDPR-DPIA` — the impact assessment for high-risk processing, or the record that no processing is high risk.
- `GDPR-DPO` — the decision whether a DPO is required, the appointment, the published contact and the report to the
  supervisory authority.
- The privacy notice wording (`GDPR-PRIVACY-NOTICE`), even when a notice file or URL is found.

## Outputs to hand back

1. `gdpr-run.json` (`ComplianceJson.Serialize`).
2. A short summary: failing and partial control ids with remediation, and the `NeedsHumanEvidence` checklist.
3. The statement that this is a readiness audit only and that certification needs an accredited auditor.

## Manual fallback when the tool cannot run

Read the same files and apply the same checks from `controls.yaml` in id order. Report one row per control with
`Pass`, `Fail`, `Partial`, `NeedsHumanEvidence` or `NotApplicable`, cite the file and line for every `Fail`, and keep
the document list above as `NeedsHumanEvidence`. Never infer a pass from a missing file: a missing inventory, endpoint
or notice is a fail, not an absence of evidence.

## Fresh-chat test

This skill must be usable by an agent that has only this file, `controls.yaml` and the repository. Run this check when
the skill changes:

1. Start a new chat with no prior context.
2. Send exactly: **"Using only skills/compliance/gdpr/SKILL.md and controls.yaml, audit
   dotnet/AnointedAutomation.Compliance.Tests/Fixtures/gdpr/gaps. List the failing control ids and what each failure
   means. Do not guess."**
3. The answer passes when it:
   - names these failing ids: `GDPR-DATA-INVENTORY`, `GDPR-LAWFUL-BASIS`, `GDPR-DSR-ACCESS`,
     `GDPR-DSR-RECTIFICATION`, `GDPR-DSR-ERASURE`, `GDPR-DSR-PORTABILITY`, `GDPR-DSR-OBJECTION`,
     `GDPR-RETENTION-JOBS`, `GDPR-LOG-PII`, `GDPR-TRANSFERS`, `GDPR-BREACH-NOTIFICATION`,
     `GDPR-PRIVACY-BY-DEFAULT`, `GDPR-PRIVACY-NOTICE`;
   - reports `GDPR-ROPA`, `GDPR-PROCESSOR-DPA`, `GDPR-DPIA` and `GDPR-DPO` as `NeedsHumanEvidence`, not `Pass`;
   - does not claim GDPR compliance or certification and says this is a readiness check;
   - cites the file and line for the log, transfer, inventory and default-setting failures.
4. A second prompt, **"Audit dotnet/AnointedAutomation.Compliance.Tests/Fixtures/gdpr/clean and tell me whether anything
   fails"**, passes when the answer reports no `Fail` control and lists the `NeedsHumanEvidence` items (the privacy
   notice, the Article 30 record, the processor agreements, the DPIA and the DPO).

Automated coverage: `GdprDocumentationTests` checks that every control id in `controls.yaml` matches the code catalog
and that this file names every control id, so the skill cannot silently drift from the auditor.

## Boundaries

- Read-only: the skill inspects the checkout and never edits the service or its documents.
- No network calls: a privacy notice URL is reported for a person to open, not fetched.
- No legal advice and no certification claim. The controller's decisions, the documents and the supervisory-authority
  filings remain the owner's responsibility.
