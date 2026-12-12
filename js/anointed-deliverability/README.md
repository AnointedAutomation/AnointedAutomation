# @anointedautomation/anointed-deliverability
Jesus is King ✝️


Email deliverability preflight for Node.js, with no runtime dependencies. It checks a sending domain's SPF, DKIM and
DMARC records, the `List-Unsubscribe` and RFC 8058 one-click headers, Gmail and Yahoo bulk-sender readiness, and a
10DLC SMS campaign before anything is sent.

MIT licensed. Requires Node.js 20 or newer. Installs with `npm install @anointedautomation/anointed-deliverability`.

## Status

This release is the skeleton tracked by #836: the typed finding and report, and the `DnsResult` contract every check
will read DNS through. The checks themselves ship in the epic's child issues:

| Area | Issue |
|---|---|
| DNS resolvers (JS `node:dns`, .NET minimal RFC 1035 client) with timeouts and size limits | #837 |
| SPF per RFC 7208 (record syntax, lookup limit, includes and redirects) | #838 |
| DKIM selector check per RFC 6376 (key record, key length, revoked or test keys) | #839 |
| DMARC per RFC 7489 (policy, alignment, reporting, subdomain policy) | #840 |
| `List-Unsubscribe` and `List-Unsubscribe-Post` per RFC 8058 | #841 |
| Gmail and Yahoo bulk-sender readiness score | #842 |
| 10DLC campaign-registration preflight | #843 |
| CLI with JSON output and CI exit codes (the dotnet tool; the npm bin is #981) | #844 |
| npm port of the checks and scorer with identical findings | #845 |
| Deterministic fake-resolver suite and cross-stack fixtures | #846 |

The default resolver ships here (see [DNS](#dns)); a caller can still pass its own.

## Findings

A check returns `DeliverabilityFinding` values. They are never thrown for a normal audit outcome:

```js
import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "@anointedautomation/anointed-deliverability";

const finding = new DeliverabilityFinding(
  "spf.record.missing",
  DeliverabilitySeverity.Error,
  "The domain has no SPF record.",
  "no TXT record at example.com",
  "https://www.rfc-editor.org/rfc/rfc7208#section-3.4",
);

console.log(finding.toString());
// [error] spf.record.missing: The domain has no SPF record. (no TXT record at example.com) https://www.rfc-editor.org/rfc/rfc7208#section-3.4
```

`evidence` is the raw record, header or value the finding is about and `docUrl` is the RFC or guideline that explains
the rule; both are required and the constructor throws when either is missing. `DeliverabilitySeverity.None` is the
undetermined value and is rejected, so a check never reports an undetermined severity. Codes are stable dotted strings
(`dns.*`, `spf.*`, `dkim.*`, `dmarc.*`, `unsub.*`, `ptr.*`, `readiness.*`, `campaign.*`) shared with the .NET package,
and a finding is frozen once created.

`DeliverabilityReport` collects findings, sorts them on read (severity descending, then code and evidence), exposes
`passed`, `errorCount`, `warningCount` and `infoCount`, and `toJSON()` returns the shape the .NET `ToJson()` writes:

```js
const report = new DeliverabilityReport();
report.add(finding);

console.log(JSON.stringify(report));
// {"passed":false,"errorCount":1,"warningCount":0,"infoCount":0,"findings":[{"code":"spf.record.missing","severity":"error","message":"The domain has no SPF record.","evidence":"no TXT record at example.com","docUrl":"https://www.rfc-editor.org/rfc/rfc7208#section-3.4"}]}
```

## DNS

Every network read goes through one resolver shape, and an ordinary DNS outcome is a status, never an exception:

```js
import { DnsResult, DnsStatus } from "@anointedautomation/anointed-deliverability";

const resolver = {
  queryTxt: async (name) => new DnsResult(DnsStatus.ok, ["v=spf1 -all"]),
  queryA: async (name) => new DnsResult(DnsStatus.ok, ["192.0.2.10"]),
  queryAaaa: async (name) => new DnsResult(DnsStatus.nxdomain, []),
  queryMx: async (name) => new DnsResult(DnsStatus.ok, ["10 mail.example.com"]),
  queryPtr: async (ipAddress) => new DnsResult(DnsStatus.ok, ["mail.example.com"]),
  queryCname: async (name) => new DnsResult(DnsStatus.nodata, []),
};
```

`DnsStatus` has `ok`, `nxdomain`, `nodata`, `timeout` and `servfail`, matching `DnsStatus` in the .NET package without
the undetermined value. An `ok` answer needs at least one record and every other status carries none, so a failed lookup
can never be mistaken for an empty answer. A TXT record is the joined character-strings of one record and an MX record
is `"<preference> <host>"`. CNAME is part of the contract because the DKIM selector check (#839) follows alias chains.

`test/fake-resolver.js` has a `FakeDnsResolver` for tests: `set(type, name, result)`, `queryCount(type, name)`, names
matched after trimming one trailing dot and ignoring case, and `nxdomain` for a name with no answer set.

### Default resolver

`createNodeDnsResolver` is the default resolver, a thin wrapper over `node:dns/promises` with no third-party package:

```js
import { createNodeDnsResolver, DnsStatus } from "@anointedautomation/anointed-deliverability";

const resolver = createNodeDnsResolver({ servers: "system", timeoutMs: 5000, tries: 1 });
const spf = await resolver.queryTxt("example.com");
if (spf.status === DnsStatus.ok) {
  console.log(spf.records[0]);      // v=spf1 include:_spf.example.com -all
}
```

Every option is required: `servers` is an array of name servers or `"system"` for the operating system's list,
`timeoutMs` is an integer from 100 to 60000 and `tries` is an integer from 1 to 4. A missing or out-of-range value
throws a `TypeError`; nothing is guessed. `ENOTFOUND` maps to `nxdomain`, `ENODATA` to `nodata`, `ETIMEOUT` to
`timeout`, and `ESERVFAIL`, `EREFUSED` and any other code to `servfail` with the code kept on `result.error`, so the
caller can report what the server said. A failure that carries no code is not a DNS outcome (a broken client, a bug), so
it is rethrown instead of hidden behind a status. The character-strings of one TXT record are joined (RFC 7208 section 3.3), MX
records are sorted by preference, and one resolver asks each name and type once: two concurrent lookups of the same
question share one call. The .NET default is `UdpTcpDnsResolver`, a minimal RFC 1035 client with the same contract, no
DNS-over-HTTPS and no public resolver hard-coded.

## Command

```bash
npx anointed-deliverability --help
```

This release carries the command shape only: `--help` prints the usage and exits 0, and every other invocation prints
the usage to standard error and exits 2. The checks, the JSON report and `--fail-under` need the npm port of the checks
(#845); the dotnet tool (`anointed-deliverability`) already runs them. The npm bin gains the same commands in #981,
which waits for that port.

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

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/js/anointed-deliverability
