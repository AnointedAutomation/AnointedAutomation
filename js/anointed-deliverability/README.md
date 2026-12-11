# @anointedautomation/anointed-deliverability
Jesus is King ✝️


Email deliverability preflight for Node.js, with no runtime dependencies. It checks a sending domain's SPF, DKIM and
DMARC records, the `List-Unsubscribe` and RFC 8058 one-click headers, Gmail and Yahoo bulk-sender readiness, and a
10DLC SMS campaign before anything is sent.

MIT licensed. Requires Node.js 20 or newer. Installs with `npm install @anointedautomation/anointed-deliverability`.

## Status

This release is the skeleton tracked by #836: the typed finding and the DNS resolver contract every check will read
DNS through. The checks themselves ship in the epic's child issues:

| Area | Issue |
|---|---|
| DNS resolvers (JS `node:dns`, .NET minimal RFC 1035 client) with timeouts and size limits | #837 |
| SPF per RFC 7208 (record syntax, lookup limit, includes and redirects) | #838 |
| DKIM selector check per RFC 6376 (key record, key length, revoked or test keys) | #839 |
| DMARC per RFC 7489 (policy, alignment, reporting, subdomain policy) | #840 |
| `List-Unsubscribe` and `List-Unsubscribe-Post` per RFC 8058 | #841 |
| Gmail and Yahoo bulk-sender readiness score | #842 |
| 10DLC campaign-registration preflight | #843 |
| CLI with JSON output and CI exit codes | #844 |
| npm port of the checks and scorer with identical findings | #845 |
| Deterministic fake-resolver suite and cross-stack fixtures | #846 |

Until #837 lands there is no default resolver in this package; every caller supplies one.

## Findings

A check returns `DeliverabilityFinding` values. They are never thrown for a normal audit outcome:

```js
import { DeliverabilityFinding, DeliverabilitySeverity } from "@anointedautomation/anointed-deliverability";

const finding = new DeliverabilityFinding({
  code: "spf.record.missing",
  severity: DeliverabilitySeverity.Error,
  message: "The domain has no SPF record.",
  subject: "example.com",
});

console.log(finding.toString());
// [Error] spf.record.missing: The domain has no SPF record. (example.com)
```

`DeliverabilitySeverity.None` is the undetermined value for the enum convention and is rejected by the constructor, so
a check never reports an undetermined severity. Codes are stable dotted strings (`spf.*`, `dkim.*`, `dmarc.*`,
`headers.*`, `bulk.*`, `sms.*`) shared with the .NET package, and a finding is frozen once created.

## DNS

Every network read goes through one resolver shape:

```js
import { assertDnsResolver } from "@anointedautomation/anointed-deliverability";

const resolver = assertDnsResolver({
  resolveTxt: async (name) => [{ segments: ["v=spf1 -all"], text: "v=spf1 -all" }],
  resolveAddresses: async (name) => ["192.0.2.10"],
  resolveMx: async (name) => [{ preference: 10, exchange: "mail.example.com" }],
  resolvePtr: async (address) => ["mail.example.com"],
});
```

`segments` keeps the character-strings a TXT answer carries and `text` is their concatenation, because a long SPF,
DKIM or DMARC record is split over the wire and the RFCs read the record as the concatenation. `assertDnsResolver`
fails with a clear `TypeError` when a method is missing instead of running an empty audit. A resolver that cannot
answer rejects rather than inventing an answer.

The adapter in this package uses `node:dns/promises` (#837). The .NET adapter is a minimal RFC 1035 UDP then TCP
client over `System.Net.Sockets` that uses the operating system's configured nameservers: no DNS-over-HTTPS, no public
resolver hard-coded, no third-party service.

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
- RFC 2369, The Use of URLs as Meta-Syntax for Core Mail List Commands and their Transport through Message Header
  Fields: https://www.rfc-editor.org/rfc/rfc2369. The `List-Unsubscribe` header.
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
