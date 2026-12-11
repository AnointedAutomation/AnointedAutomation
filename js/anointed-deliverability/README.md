# @anointedautomation/anointed-deliverability
Jesus is King ✝️


Email deliverability preflight for Node.js, with no runtime dependencies. It checks a sending domain's SPF, DKIM and
DMARC records, the `List-Unsubscribe` and RFC 8058 one-click headers, Gmail and Yahoo bulk-sender readiness, and a
10DLC SMS campaign before anything is sent.

MIT licensed. Requires Node.js 20 or newer. Installs with `npm install @anointedautomation/anointed-deliverability`.

## Checks

| Area | Call | What it checks |
|---|---|---|
| SPF | `checkSpf(domain, resolver)` | One `v=spf1` record, valid mechanisms, the 10-lookup and 2-void limits of RFC 7208, includes and redirects, and an `all` mechanism. |
| DKIM | `checkDkim(domain, selectors, resolver)` | The record at `<selector>._domainkey.<domain>`, the `v`, `k`, `p` and `t` tags, a revoked key, and an RSA key shorter than 1024 or 2048 bits. |
| DMARC | `checkDmarc(domain, resolver)` | The record at `_dmarc.<domain>`, `p`, `sp`, `pct`, `rua`, `adkim` and `aspf`. |
| Unsubscribe | `checkUnsubscribe(headers)` | `List-Unsubscribe` with an https URI, `List-Unsubscribe-Post: List-Unsubscribe=One-Click`, and a `DKIM-Signature` that covers both headers (RFC 2369 and RFC 8058). |
| Bulk sender | `checkBulk(spf, dkim, dmarc, unsub, profile)` | A 0-100 Gmail and Yahoo readiness score and the findings behind it. |
| 10DLC | `checkCampaign(registration, rules?)` | The brand, use case, description, sample messages, opt-in, privacy policy, data-sharing statement and frequency a US A2P registration needs, read from a rules table. |
| Whole audit | `audit(domain, options, resolver)` | Every check over one resolver, one combined report and the score. |

```js
import { audit, createNodeResolver } from "@anointedautomation/anointed-deliverability";

const result = await audit(
  "example.com",
  {
    selectors: ["selector1"],
    headers,
    profile: { spamRatePercent: 0.05, tlsEnabled: true, reverseDnsValid: true },
    campaign: null,
  },
  createNodeResolver(),
);

console.log(result.score);          // 0 to 100
console.log(JSON.stringify(result)); // the same JSON the .NET package writes
```

Every check returns typed findings and never rejects for an ordinary audit outcome. A missing record, a bad tag, a
lookup over the limit and a failed DNS query are all findings or statuses. Only a programming error throws a
`TypeError`: a missing domain, a missing selector or a wrong argument type.

Codes are stable dotted strings shared with the .NET package: `spf.*`, `dkim.*`, `dmarc.*`, `unsub.*`, `readiness.*`
and `campaign.*`. A clean area reports one info finding (`spf.valid`, `dkim.valid`, `dmarc.valid`, `unsub.valid`,
`campaign.valid`) and the score always reports `readiness.score`. `FINDING_CODES` lists every code and its severity.

The 10DLC rules (thresholds, vague words, public shorteners, opt-in phrases, opt-out and HELP keywords, frequency
phrases, data-sharing phrases and use cases) live in `src/rules/campaign-rules.json`, the same table the .NET package
embeds. `checkCampaign(registration, rules)` takes another table when a caller needs one.

## Shared fixtures

The `fixtures/deliverability` folder at the repository root holds `{ domain, records, headers, profile, campaign }` files
with the expected score, code list and JSON. Both test suites run the same files through a fake resolver and assert the
same bytes, so the two stacks cannot drift. `fixtures/deliverability/generate.mjs` rewrites the expected values after a
deliberate change. `createCachingResolver` makes an audit ask each name and type once.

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

The adapter in this package, `createNodeResolver()`, uses `node:dns/promises` and asks the operating system's
configured nameservers. The .NET adapter is a minimal RFC 1035 UDP then TCP client over `System.Net.Sockets` that does
the same: no DNS-over-HTTPS, no public resolver hard-coded, no third-party service.

## Command

```bash
npx anointed-deliverability <domain> --selector <name> [options]
```

```bash
npx anointed-deliverability example.com --selector selector1 --json
npx anointed-deliverability example.com --selector selector1 \
  --headers headers.json --campaign campaign.json \
  --spam-rate 0.05 --tls --reverse-dns --fail-under 90
```

Options: `--selector <name>` (repeatable, required), `--headers <file>` (a JSON object of message headers),
`--campaign <file>` (a JSON campaign profile), `--spam-rate <pct>`, `--tls`, `--reverse-dns`, `--json`,
`--fail-under <n>` and `--help`. Exit codes: `0` the audit passed, `1` at least one error finding or the score is below
`--fail-under`, `2` the arguments were invalid.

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
