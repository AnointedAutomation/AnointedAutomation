---
name: compliance-shared-evidence
description: The evidence collectors every compliance readiness auditor reuses (secrets, encryption at rest and in transit, access control, audit logging, retention and deletion, backups, dependency CVEs, incident-response documents and the data inventory), with the conventions and statuses the framework skills build on.
---
<!-- Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️ -->

# Shared compliance evidence

Jesus is King ✝️

Use this skill for the checks that are the same whether the question is SOC 2, ISO/IEC 27001, HIPAA or GDPR. Each
framework skill ([`soc2`](../soc2/SKILL.md), [`iso27001`](../iso27001/SKILL.md), [`hipaa`](../hipaa/SKILL.md),
[`gdpr`](../gdpr/SKILL.md)) adds its own controls and maps these shared checks to its own control ids.

**This is a readiness check, not a certification.** No code can certify an organisation. A certification needs an
accredited auditor. Every run says so in `ComplianceRun.Disclaimer`.

No data leaves the machine. These collectors read the checkout only: source and configuration in C#, TypeScript,
JavaScript, Python, Java, Kotlin, Go, Ruby, PHP, Swift, Objective-C, Rust, Scala, Vue, Svelte, YAML, JSON, TOML, XML,
Markdown and text, plus the data inventory files. There are no network calls.

## The evidence collectors

| Check id | Code | What it proves |
|---|---|---|
| `shared/secrets` | `SharedCredentialCollector` | No credential-shaped literal is hardcoded in source or configuration |
| `shared/encryption-at-rest` | `SharedEncryptionAtRestCollector` | A data store is encrypted at rest, or the checkout stores no data locally |
| `shared/encryption-in-transit` | `SharedEncryptionInTransitCollector` | No plaintext endpoint is used and TLS is enforced |
| `shared/access-control` | `SharedAccessControlCollector` | Endpoints are authenticated and authorized, or there are no endpoints |
| `shared/audit-logging` | `SharedAuditLoggingCollector` | Security-relevant events reach an audit trail |
| `shared/retention-and-deletion` | `SharedRetentionDeletionCollector` | A scheduled job deletes data when its retention period ends |
| `shared/backups` | `SharedBackupCollector` | A backup mechanism exists, or a person supplies the policy and restore test |
| `shared/dependency-cves` | `SharedDependencyVulnerabilityCollector` | No dependency is below a locally known fixed version and a scanner is configured |
| `shared/incident-response` | `HumanEvidenceCollector` | A person supplies the incident plan, the incident log and the review |
| `shared/data-inventory` | `SharedDataInventoryCollector` | Every personal or confidential field is inventoried with a purpose and retention |

## Conventions the checks use

- **Code or configuration.** A secret is just as likely in a `.json`, `.yaml`, `.env` or `.csproj` as in source, so the
  secret and TLS checks read both. Documents are not treated as implementations.
- **Test harnesses.** The secrets, encryption-in-transit and data-inventory checks skip any path a test harness owns (a
  `test`, `tests`, `testdata`, `spec`, `specs` or `__tests__` directory, or a directory whose name ends in `.test` or
  `.tests`, such as `AnointedAutomation.API.Tests`). A fixture may hold the very literal the check prohibits, and a test that
  calls a stub over http is not a product endpoint. The same literal or URL in product source still fails.
- **Secrets.** A credential-shaped assignment whose value is a placeholder (`${...}`, `process.env`, `changeme`,
  `example`, `your-`, `xxxx`) is not reported. The finding never repeats the value, so the report does not leak it.
- **Encryption at rest.** The check passes on any encryption marker (`encryption`, `aes`, `kms`, `tde`,
  `serverSideEncryption`, `diskEncryption`, `at rest`) and fails only when a data store is configured
  (`DbContext`, `MongoClient`, `SqlConnection`, `bucket`, `connectionString`, `postgres`, `mysql`, `mongodb`, ...)
  without one. A checkout with no data store is `NotApplicable`.
- **Encryption in transit.** `http://` on a service endpoint fails. Schema URLs, XML namespaces and local addresses
  (`localhost`, `127.0.0.1`, `w3.org`, `json-schema.org`, vendor documentation hosts) are exempt. Without a plaintext
  endpoint the check passes on TLS evidence (`https://`, `UseHttpsRedirection`, `RequireHttps`, `sslMode`, `tls`,
  `certificate`, `hsts`), and is `NotApplicable` when the checkout makes no network call.
- **Access control.** An endpoint marker (`[HttpGet`, `MapGet(`, `app.get(`, `@app.route`, `[Route(`, ...) with no
  authentication or authorization marker (`[Authorize`, `AddAuthentication`, `UseAuthorization`, `jwt`, `oauth`,
  `@login_required`, ...) fails. A checkout with no endpoint is `NotApplicable`.
- **Audit logging.** A source file must mention audit (`audit`, `securityEvent`, `auditTrail`) and a way to write it
  (`log`, `write`, `record`, `emit`, `insert`, ...). A file that shows only the word is not enough.
- **Retention and deletion.** A file must mention retention and delete, purge, erase, anonymise or remove. Without a
  scheduled trigger (`cron`, `schedule`, `BackgroundService`, `IHostedService`, `timer`, `Quartz`, `Hangfire`) the
  result is `Partial`, never `Pass`.
- **Backups.** A found backup mechanism (`backup`, `pg_dump`, `mysqldump`, `mongodump`, `snapshot`, `restore`, `wal-g`,
  `barman`, managed backup names) passes. Otherwise the control is `NeedsHumanEvidence`: managed backups live outside
  the repository and code cannot prove a restore test.
- **Dependency CVEs.** Manifests (`package.json`, `*.csproj`, `Directory.Packages.props`) are compared against the
  embedded `Resources/dependency-advisories.json` data, never a network service. A scanner configuration
  (`dependabot.yml`, `renovate.json`, `npm audit`, `dotnet list package --vulnerable`, `osv-scanner`, Snyk, Trivy,
  `pip-audit`, `composer audit`, `bundle audit`, `govulncheck`) is required as well. No manifest is `NotApplicable`.
- **Data inventory.** `data-inventory.yaml`, `data-inventory.yml`, `personal-data-inventory.yaml` or
  `personal-data-inventory.yml` with one list item per field:

  ```yaml
  personalData:
    - field: customer.email
      purpose: account sign-in
      retention: 24 months after account closure
  ```

  Every entry needs `field`, `purpose` and `retention`. If the code handles personal or confidential data and no
  inventory exists, the check fails. If neither exists, it is `NotApplicable`.

## Statuses

- `Pass` — the automated check found the evidence.
- `Fail` — the check found a concrete gap; fix it at the file and line in the finding.
- `Partial` — a gap that does not block the readiness call outright, such as a retention deletion with no schedule.
- `NeedsHumanEvidence` — a person must supply a document or attestation; the checklist says exactly what.
- `NotApplicable` — the check does not apply to this checkout, and the evidence says why.

## Reusing the collectors

```csharp
using AnointedAutomation.Compliance;

CollectorContext context = new CollectorContext("/path/to/the/service");
ComplianceRun run = HipaaAuditor.Audit(context, "1.0.0");
```

Each framework auditor builds its collectors from this same set, stamps its own control ids and catalog titles, and
returns one `ControlResult` per control in its catalog. The CLI runs the same code:

```bash
# From an installed CLI
anointed-compliance run --framework hipaa --path .

# From this repository, without installing
dotnet run --project dotnet/AnointedAutomation.Compliance.Cli --configuration Release -- run --framework hipaa --path .
```

## Boundaries

- Read-only: the skill inspects the checkout and never edits the service or its documents.
- No network calls: an endpoint is reported, not fetched.
- No legal advice and no certification claim. Policies, training, contracts, physical security and management review
  stay the owner's responsibility and come out as `NeedsHumanEvidence`.
