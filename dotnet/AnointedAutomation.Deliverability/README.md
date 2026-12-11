# AnointedAutomation.Deliverability
Jesus is King ✝️


Email deliverability preflight for .NET, with no runtime dependencies. It checks a sending domain's SPF, DKIM and
DMARC records, the `List-Unsubscribe` and RFC 8058 one-click headers, Gmail and Yahoo bulk-sender readiness, and a
10DLC SMS campaign before anything is sent.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.Deliverability`.

## Checks

| Area | Call | What it checks |
|---|---|---|
| SPF | `SpfCheck.CheckAsync(domain, resolver)` | One `v=spf1` record, valid mechanisms, the 10-lookup and 2-void limits of RFC 7208, includes and redirects, and an `all` mechanism. |
| DKIM | `DkimCheck.CheckAsync(domain, selectors, resolver)` | The record at `<selector>._domainkey.<domain>`, the `v`, `k`, `p` and `t` tags, a revoked key, and an RSA key shorter than 1024 or 2048 bits. |
| DMARC | `DmarcCheck.CheckAsync(domain, resolver)` | The record at `_dmarc.<domain>`, `p`, `sp`, `pct`, `rua`, `adkim` and `aspf`. |
| Unsubscribe | `ListUnsubscribeCheck.Check(headers)` | `List-Unsubscribe` with an https URI, `List-Unsubscribe-Post: List-Unsubscribe=One-Click`, and a `DKIM-Signature` that covers both headers (RFC 2369 and RFC 8058). |
| Bulk sender | `BulkSenderCheck.Check(spf, dkim, dmarc, unsub, profile)` | A 0-100 Gmail and Yahoo readiness score and the findings behind it. |
| 10DLC | `CampaignCheck.Check(registration, rules?)` | The brand, use case, description, sample messages, opt-in, privacy policy, data-sharing statement and frequency a US A2P registration needs, read from a rules table. |
| Whole audit | `DeliverabilityAudit.AuditAsync(domain, options, resolver)` | Every check over one resolver, one combined report and the score. |

```csharp
using System.Collections.Generic;
using AnointedAutomation.Deliverability.Checks;
using AnointedAutomation.Deliverability.Dns;

IDnsResolver resolver = new SystemDnsResolver(5000);
DeliverabilityAuditOptions options = new DeliverabilityAuditOptions(
    new List<string> { "selector1" },
    headers,
    new BulkSenderProfile(0.05, true, true),
    null);

DeliverabilityAuditResult result = await DeliverabilityAudit.AuditAsync("example.com", options, resolver);
Console.WriteLine(result.Score);       // 0 to 100
Console.WriteLine(result.ToJson());     // the same JSON the npm package writes
```

Every check returns typed findings and never throws for an ordinary audit outcome. A missing record, a bad tag, a
lookup over the limit and a failed DNS query are all findings or statuses. Only a programming error throws: a missing
domain, a missing selector or a null argument is an `ArgumentException`.

Codes are stable dotted strings shared with the npm package: `spf.*`, `dkim.*`, `dmarc.*`, `unsub.*`, `readiness.*`
and `campaign.*`. The checks also report one info finding per area when it is clean (`spf.valid`, `dkim.valid`,
`dmarc.valid`, `unsub.valid`, `campaign.valid`) and `readiness.score` for the score. `FindingCodes.All` lists every code
and its severity.

The 10DLC rules (thresholds, vague words, public shorteners, opt-in phrases, opt-out and HELP keywords, frequency
phrases, data-sharing phrases and use cases) live in the embedded `rules/campaign-rules.json`, the same table the npm
package reads. `CampaignRules.Load(json)` supplies another table, and `CampaignCheck.Check(registration, rules)` uses it.

## Shared fixtures

The `fixtures/deliverability` folder at the repository root holds `{ domain, records, headers, profile, campaign }` files
with the expected score, code list and JSON. Both test suites run the same files through a fake resolver and assert the
same bytes, so the two stacks cannot drift; a reversed record order must also write the same bytes.
`CachingDnsResolver` makes an audit ask each name and type once, and a caught query failure is logged through
`System.Diagnostics.Trace` at warning level before it becomes a status.

## Default resolver

`SystemDnsResolver` is a minimal RFC 1035 client over `System.Net.Sockets`: UDP first with an EDNS0 buffer, then TCP when
the answer is truncated. It asks the operating system's configured nameservers and reads `/etc/resolv.conf` where the
network interfaces do not list them. There is no DNS-over-HTTPS, no hard-coded public resolver and no third-party
service. Tests use `FakeDnsResolver` and never touch the network.

## Findings

A check returns `DeliverabilityFinding` values. They are never thrown for a normal audit outcome:

```csharp
using AnointedAutomation.Deliverability;

DeliverabilityFinding finding = new DeliverabilityFinding(
    "spf.record.missing",
    DeliverabilitySeverity.Error,
    "The domain has no SPF record.",
    "no TXT record at example.com",
    "https://www.rfc-editor.org/rfc/rfc7208#section-3.4");

Console.WriteLine(finding);
// [Error] spf.record.missing: The domain has no SPF record. (no TXT record at example.com) https://www.rfc-editor.org/rfc/rfc7208#section-3.4
```

`Evidence` is the raw record, header or value the finding is about and `DocUrl` is the RFC or guideline that explains
the rule; the constructor throws `ArgumentException` when either is blank. `DeliverabilitySeverity.None` is the
undetermined value for the enum convention and is rejected, so a check never reports an undetermined severity. Codes
are stable dotted strings (`dns.*`, `spf.*`, `dkim.*`, `dmarc.*`, `unsub.*`, `ptr.*`, `readiness.*`, `campaign.*`)
shared with the npm package.

`DeliverabilityReport` collects findings, sorts them on read (severity descending, then code and evidence ordinal),
exposes `Passed` and the three counts, and `ToJson()` writes the exact shape the npm `toJSON()` returns:

```csharp
DeliverabilityReport report = new DeliverabilityReport();
report.Add(finding);

Console.WriteLine(report.ToJson());
// {"passed":false,"errorCount":1,"warningCount":0,"infoCount":0,"findings":[{"code":"spf.record.missing","severity":"error","message":"The domain has no SPF record.","evidence":"no TXT record at example.com","docUrl":"https://www.rfc-editor.org/rfc/rfc7208#section-3.4"}]}
```

## DNS

Every network read goes through one interface in `AnointedAutomation.Deliverability.Dns`:

```csharp
public interface IDnsResolver
{
    Task<DnsResult> QueryTxtAsync(string name, CancellationToken ct);
    Task<DnsResult> QueryAAsync(string name, CancellationToken ct);
    Task<DnsResult> QueryAaaaAsync(string name, CancellationToken ct);
    Task<DnsResult> QueryMxAsync(string name, CancellationToken ct);
    Task<DnsResult> QueryPtrAsync(string ipAddress, CancellationToken ct);
    Task<DnsResult> QueryCnameAsync(string name, CancellationToken ct);
}
```

A `DnsResult` is a `Status` and the text `Records` of the answer. Ordinary DNS outcomes are statuses, never exceptions:
`Ok`, `NxDomain`, `NoData`, `Timeout` and `ServerFail` (plus the undetermined `None`, which a resolver never returns and
the constructor rejects). An `Ok` answer carries at least one record and every other status carries none, so a failed
lookup can never be mistaken for an empty answer. A TXT record is the joined character-strings of one record and an MX
record is `"<preference> <host>"`. CNAME is part of the contract because a DKIM selector can be an alias.

Tests answer from `FakeDnsResolver` in the test project: `Set(type, name, result)` and `QueryCount(type, name)`, names
matched after trimming one trailing dot and ignoring case, and `NxDomain` for a name with no answer set.

The adapter in the npm package uses `node:dns/promises`; see `createNodeResolver()`.

## Sources

The checks follow these specifications and policies. Re-check each at the source before relying on it; sender rules
change, and a newer RFC can obsolete an old one.

- RFC 7208, Sender Policy Framework (SPF): https://www.rfc-editor.org/rfc/rfc7208. The 10 DNS-mechanism lookup limit,
  the 2 void-lookup limit, `include`, `redirect` and `all`.
- RFC 6376, DomainKeys Identified Mail (DKIM) Signatures: https://www.rfc-editor.org/rfc/rfc6376. Selector records at
  `<selector>._domainkey.<domain>`, tags `v`, `k`, `p`, `t`; an empty `p=` means the key is revoked.
- RFC 7489, Domain-based Message Authentication, Reporting, and Conformance (DMARC):
  https://www.rfc-editor.org/rfc/rfc7489. The record at `_dmarc.<domain>`, tags `v`, `p`, `sp`, `pct`, `rua`, `adkim`,
  `aspf`. RFC 7489 is the DMARC specification this kit follows; the IETF has DMARCbis in progress, so check
  rfc-editor.org for an obsoleting RFC before relying on the exact tag set.
- RFC 8058, Signaling One-Click Functionality for List Email Headers: https://www.rfc-editor.org/rfc/rfc8058.
  `List-Unsubscribe-Post: List-Unsubscribe=One-Click`, an HTTPS URI in `List-Unsubscribe`, and a valid DKIM signature
  that covers both headers.
- RFC 2369, The Use of URLs as Meta-Syntax for Core Mail List Commands and their Transmission through Message Header
  Fields: https://www.rfc-editor.org/rfc/rfc2369. The `List-Unsubscribe` header.
- RFC 1035, Domain Names - Implementation and Specification: https://www.rfc-editor.org/rfc/rfc1035. The NXDOMAIN and
  NODATA outcomes behind `DnsStatus`.
- Google, Email sender guidelines: https://support.google.com/a/answer/81126. Senders of more than 5,000 messages a
  day need SPF, DKIM and DMARC aligned with the From domain, one-click unsubscribe plus a visible unsubscribe link for
  marketing mail, a spam rate below 0.30% (aim below 0.10%), valid forward and reverse DNS, TLS and RFC 5322
  formatting.
- Yahoo Sender Hub, best practices: https://senders.yahooinc.com/best-practices. SPF and DKIM, DMARC at least
  `p=none` for bulk senders, DKIM keys of at least 1024 bits, `List-Unsubscribe` with the RFC 8058 POST method, spam
  rate below 0.3%, unsubscribe honored within 2 days.
- 10DLC: US A2P SMS campaign registration through The Campaign Registry and the carriers. Rules differ by carrier and
  change, so the preflight reads a data table (#843) instead of hard-coding them.

## License

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.Deliverability
