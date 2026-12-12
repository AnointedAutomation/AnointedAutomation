# @anointedautomation/anointed-deliverability
Jesus is King ✝️


Email deliverability preflight for Node.js, with no runtime dependencies. This release checks a sending domain's SPF,
DKIM and DMARC records, the `List-Unsubscribe` and RFC 8058 one-click headers, the reverse DNS of the sending
addresses, the Gmail and Yahoo bulk-sender readiness score, and a 10DLC SMS campaign registration.

The checks are a port of the .NET package `AnointedAutomation.Deliverability`: the same finding codes, severities,
messages and JSON, so a team can run the same preflight from Node or .NET and get the same answers.

MIT licensed. Requires Node.js 20 or newer. Installs with `npm install @anointedautomation/anointed-deliverability`.

## Status

The npm package ships every check the .NET package has. The command-line report lands with #844.

| Area | Issue |
|---|---|
| DNS resolvers (JS `node:dns`, .NET minimal RFC 1035 client) with timeouts and size limits | #837 |
| SPF per RFC 7208 (record syntax, lookup limit, includes and redirects) | #838 |
| DKIM selector check per RFC 6376 (key record, key length, revoked or test keys) | #839 |
| DMARC per RFC 7489 (policy, alignment, reporting, subdomain policy) | #840 |
| `List-Unsubscribe` and `List-Unsubscribe-Post` per RFC 8058 | #841 |
| Forward-confirmed reverse DNS and the Gmail and Yahoo bulk-sender readiness score | #842 |
| 10DLC campaign-registration preflight | #843 |
| CLI with JSON output and CI exit codes (the dotnet tool; the npm bin is #981) | #844 |
| npm port of the checks and scorer with identical findings | #845 |
| Deterministic fake-resolver suite and cross-stack fixtures | #846 |

### Parity fixtures

The cases live with the .NET package, in `dotnet/AnointedAutomation.Deliverability.Tests/TestData/parity/`: `dns/`
holds SPF, DKIM and DMARC records, `headers/` holds a header block and its message kind, and `sms/` holds a 10DLC
registration, and each file carries the `expected` JSON the .NET package writes for it. `test/parity.test.js` runs
every case here and fails when a code, severity, message, evidence or docUrl differs. The expected files were written by the .NET package itself, so regenerate them with the .NET
checkers when a case changes. The shared fixture folder belongs to #846.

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
is `"<preference> <host>"`. CNAME is part of the contract because the DKIM selector check follows alias chains.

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

`servers`, `timeoutMs` and `tries` are required: `servers` is an array of name servers or `"system"` for the operating
system's list, `timeoutMs` is an integer from 100 to 60000 and `tries` is an integer from 1 to 4. A missing or
out-of-range value throws a `TypeError`; nothing is guessed. `logger` is optional: it is a function that receives one line
per failed lookup, naming the query and the client code, before the outcome is mapped or the failure is rethrown. It
defaults to `process.emitWarning`, so a failed lookup is never silent. `ENOTFOUND` maps to `nxdomain`, `ENODATA` to `nodata`, `ETIMEOUT` to
`timeout`, and `ESERVFAIL`, `EREFUSED` and any other code to `servfail` with the code kept on `result.error`, so the
caller can report what the server said. A failure that carries no code is not a DNS outcome (a broken client, a bug), so
it is rethrown instead of hidden behind a status. The character-strings of one TXT record are joined (RFC 7208 section 3.3), MX
records are sorted by preference, and one resolver asks each name and type once: two concurrent lookups of the same
question share one call. The .NET default is `UdpTcpDnsResolver`, a minimal RFC 1035 client with the same contract, no
DNS-over-HTTPS and no public resolver hard-coded.

## SPF

`checkSpf(domain, resolver)` reads the record at the domain and walks its tree per RFC 7208. It returns an `SpfResult`
with `record`, `lookupCount`, `voidLookupCount`, `lookupPath`, `authorizedRanges` and `findings`.

```js
import { checkSpf, createNodeDnsResolver } from "@anointedautomation/anointed-deliverability";

const resolver = createNodeDnsResolver({ servers: "system", timeoutMs: 5000, tries: 1 });
const spf = await checkSpf("example.com", resolver);
console.log(spf.lookupCount, spf.authorizedRanges);
```

| Code | Severity | What it means |
|---|---|---|
| `spf.missing` | error | The domain, or a redirect target, publishes no SPF record. |
| `spf.multiple-records` | error | More than one SPF record at one name, which RFC 7208 forbids. |
| `spf.syntax` | error | A token that is not valid SPF. |
| `spf.include-missing` | error | An include target publishes no SPF record. |
| `spf.include-loop` | error | An include or redirect closes a loop in the tree. |
| `spf.too-many-lookups` | error | More than 10 DNS lookups. |
| `spf.too-many-void-lookups` | error | More than 2 lookups that came back NXDOMAIN or NODATA. |
| `spf.too-many-mx-hosts` | error | An `mx` term names more than 10 hosts. |
| `spf.all-pass` | error | The record ends with `+all` or a bare `all`. |
| `spf.all-neutral` | warning | The record ends with `?all`. |
| `spf.no-all` | warning | No `all` and no `redirect`, so receivers get no default verdict. |
| `spf.ptr-used` | warning | The record uses `ptr`, which RFC 7208 discourages. |
| `spf.dns-error` | warning | A DNS query timed out or failed. |
| `spf.all-softfail` | info | The record ends with `~all`. |
| `spf.redirect-ignored` | info | `redirect` next to `all`, so the redirect is ignored. |
| `spf.macros-not-evaluated` | info | The record uses a macro, which is checked for syntax only. |
| `spf.record-large` | info | The record is over 450 bytes. |
| `spf.lookup-traversal-capped` | info | The walk stopped at 50 lookups, so the counts are a lower bound. |
| `spf.ranges-truncated` | info | The tree authorizes more than 500 ranges. |

## DKIM

`checkDkim(domain, selectors, options, resolver)` reads the key record at `<selector>._domainkey.<domain>` for each
selector, following a CNAME chain of at most eight hops. DKIM keys are not discoverable, so the caller passes the
selectors it signs with; `{ discoverCommonSelectors: true }` probes `DkimCommonSelectors` instead, and a discovered
selector with no record is not reported.

```js
import { checkDkim } from "@anointedautomation/anointed-deliverability";

const dkim = await checkDkim("example.com", ["selector1"], {}, resolver);
console.log(dkim.selectors[0].keyBits);
```

| Code | Severity | What it means |
|---|---|---|
| `dkim.none-found` | error | No key was found under the selectors that were checked. |
| `dkim.selector-missing` | error | A selector the caller asked for has no key record. |
| `dkim.cname-chain-too-long` | error | The CNAME chain is longer than eight hops. |
| `dkim.syntax` | error | The key record is not valid per RFC 6376 section 3.6.1. |
| `dkim.key-type` | error | `k=` is neither `rsa` nor `ed25519`. |
| `dkim.key-too-short` | error | The RSA key is under 1024 bits. |
| `dkim.key-short` | info | The RSA key is under 2048 bits, the recommended size. |
| `dkim.key-revoked` | warning | `p=` is empty, which revokes the key. |
| `dkim.test-mode` | warning | `t=` contains `y`. |
| `dkim.sha1-only` | warning | `h=` allows only sha1, which RFC 8301 deprecates. |
| `dkim.dns-error` | warning | The TXT query timed out or failed. |

## DMARC

`checkDmarc(domain, organizationalDomain, resolver)` reads `_dmarc.<domain>`, falls back to the organizational domain
(RFC 7489 section 6.6.3), checks the tags of section 6.3 and the external reporting authorization of section 7.1, and
reports the effective policy. The organizational domain is the caller's registrable domain: the package bundles no
Public Suffix List, so the caller says where the organizational domain is.

```js
import { checkDmarc } from "@anointedautomation/anointed-deliverability";

const dmarc = await checkDmarc("mail.example.com", "example.com", resolver);
console.log(dmarc.effectivePolicy);   // reject, quarantine, noneMonitor, missing or none
```

| Code | Severity | What it means |
|---|---|---|
| `dmarc.missing` | error | No DMARC record at the domain or its organizational domain. |
| `dmarc.multiple-records` | error | More than one DMARC record at one name. |
| `dmarc.syntax` | error | A part that is not `tag=value`, a misplaced `v` or `p`, or a bad `pct`. |
| `dmarc.policy-invalid` | error | No `p` tag, or a `p` or `sp` value that is not none, quarantine or reject. |
| `dmarc.alignment-invalid` | error | `adkim` or `aspf` is neither `r` nor `s`. |
| `dmarc.report-uri-scheme` | error | A report URI is neither `mailto` nor `https`. |
| `dmarc.report-uri-unauthorized` | warning | An external `mailto` destination publishes no authorization record. |
| `dmarc.no-rua` | warning | No `rua`, so the owner receives no aggregate reports. |
| `dmarc.pct-partial` | warning | `pct` is below 100. |
| `dmarc.policy-none` | info | `p=none`, which monitors without blocking. |
| `dmarc.subdomain-weaker` | info | `sp` is weaker than `p`. |
| `dmarc.dns-error` | warning | A TXT query timed out or failed. |

## Unsubscribe headers

`checkUnsubscribe(headers, kind)` checks the `List-Unsubscribe` URIs (RFC 2369 section 3.2), the exact
`List-Unsubscribe-Post` token (RFC 8058 section 3.1) and whether a `DKIM-Signature` lists both headers in its `h=` tag
(RFC 8058 section 4). It never requests a URI and never verifies a signature. Pass the raw header block or a list of
`{name, value}` pairs.

```js
import { checkUnsubscribe, MessageKind } from "@anointedautomation/anointed-deliverability";

const result = checkUnsubscribe(rawHeaders, MessageKind.Marketing);
console.log(result.oneClickReady, result.unsubscribeUris);
```

| Code | Severity | What it means |
|---|---|---|
| `unsub.missing` | error | Marketing mail has no `List-Unsubscribe` header. |
| `unsub.no-post-header` | error | Marketing mail has no `List-Unsubscribe-Post` header. |
| `unsub.no-dkim-signature` | error | Marketing mail has no `DKIM-Signature` header. |
| `unsub.no-https` | error | No `https` URI, so one-click unsubscribe is impossible. |
| `unsub.not-signed` | error for marketing, warning for transactional | No signature lists both headers in its `h=` tag. |
| `unsub.duplicate-header` | error | More than one `List-Unsubscribe` header, which RFC 2369 forbids. |
| `unsub.post-value` | error | The post value is not the exact `List-Unsubscribe=One-Click` token. |
| `unsub.syntax` | error | Text outside the `<URI>` angle brackets. |
| `unsub.http-uri` | warning | A URI uses `http`, which is not secure. |
| `unsub.multiple-https` | info | More than one `https` URI; a mail client uses the first. |
| `unsub.signature-not-verified` | info | A signature covers both headers; the signature itself is not checked here. |

## Reverse DNS

`checkPtr(sendingIps, resolver)` reads the PTR name of every sending address and then the A and AAAA records of those
names, so the reverse lookup is forward-confirmed.

```js
import { checkPtr } from "@anointedautomation/anointed-deliverability";

const ptr = await checkPtr(["192.0.2.10"], resolver);
console.log(ptr.ips[0].ptrName, ptr.ips[0].forwardConfirmed);
```

| Code | Severity | What it means |
|---|---|---|
| `ptr.missing` | error | A sending address has no PTR record. |
| `ptr.not-forward-confirmed` | error | No PTR name of an address resolves back to it. |

## Readiness score

`ReadinessScorer` turns the SPF, DKIM, DMARC, unsubscribe and PTR results into one 0 to 100 score and a ready flag per
provider, Gmail and Yahoo. The score is the weighted share of the requirements that passed, rounded away from zero; a
failed hard requirement caps it at 69, and a requirement whose input was not supplied is not assessed rather than
passed. The requirements are the same JSON table the .NET package ships; `ReadinessScorer.load(text)` reads a custom
one.

```js
import {
  MessageKind, ReadinessInput, SenderProfile, SenderVolume, scoreReadiness,
} from "@anointedautomation/anointed-deliverability";

const report = scoreReadiness(
  new ReadinessInput(spf, dkim, dmarc, unsubscribe, ptr),
  new SenderProfile(SenderVolume.Bulk, MessageKind.Marketing, 0.1),
);
console.log(report.providers[0].provider, report.providers[0].score, report.providers[0].ready);
console.log(JSON.stringify(report));
// {"providers":[{"provider":"gmail","ready":true,"score":100,"requirements":[{"id":"spf","status":"passed","hard":true,"weight":20},...],"failed":[],"notAssessed":[]},...],"findings":[...]}
```

`scoreReadiness(input, profile)` uses the table the package ships. `ReadinessScorer.loadDefault()` or
`ReadinessScorer.load(text)` with `score(input, profile)` reads a custom table.

The spam rate is the caller's percentage from the provider's postmaster tools (0 to 100, or `null` when unknown); no
DNS record carries it. `SenderProfile` rejects the undetermined volume and kind, so the score never guesses.

| Code | Severity | What it means |
|---|---|---|
| `readiness.requirement-failed` | error | A hard requirement of a provider is not met. |
| `readiness.not-assessed` | info | The input a requirement needs was not supplied, so it is not a pass. |

## 10DLC preflight

`TenDlcPreflight` checks a US A2P campaign registration draft before it is submitted to a registry or carrier. It is
offline: nothing is fetched and no registry is called. The rules are the same data table the .NET package ships, and
`TenDlcPreflight.load(text)` reads a custom one.

```js
import { checkTenDlc, parseCampaignRegistration } from "@anointedautomation/anointed-deliverability";

const draft = parseCampaignRegistration(json);            // strict: unknown field, missing field or bad name throws
const result = checkTenDlc(draft);
console.log(result.readyToSubmit, result.findings);
```

| Code | Severity | What it means |
|---|---|---|
| `campaign.use-case-missing` | error | The draft declares no use case. |
| `campaign.description-vague` | error | The description is too short or never names the brand. |
| `campaign.samples-too-few` | error | Fewer sample messages than the registry asks for. |
| `campaign.samples-too-many` | warning | More sample messages than the registry asks for. |
| `campaign.sample-missing-brand` | error | A sample message never names the brand. |
| `campaign.sample-missing-opt-out` | error | No sample message shows the opt-out wording. |
| `campaign.public-shortener` | error | A sample links through a public URL shortener. |
| `campaign.sample-use-case-mismatch` | warning | A marketing phrase in a sample of a non-marketing use case. |
| `campaign.links-undeclared` | error | A sample has a URL and the draft says it has no links. |
| `campaign.links-not-in-samples` | warning | The draft declares links and no sample has one. |
| `campaign.opt-in-unproven` | error | No opt-in method, or verbal or other opt-in without written evidence. |
| `campaign.opt-out-keywords` | error | The opt-out keywords do not include `STOP`. |
| `campaign.help-missing` | error | No `HELP` keyword, or a help response that is missing or never names the brand. |
| `campaign.frequency-missing` | error | The draft does not state the message frequency. |
| `campaign.privacy-missing` | error | The draft has no privacy policy URL. |
| `campaign.url-not-https` | error | A policy, terms or opt-in URL does not use https. |
| `campaign.privacy-no-sms-statement` | error | The privacy text lacks the SMS data-sharing statement. |
| `campaign.privacy-text-not-supplied` | info | No privacy text was supplied, so that statement was not checked. |
| `campaign.terms-missing` | warning | The draft has no terms of service URL. |
| `campaign.charity-needs-ein` | error | A charity campaign supplies no EIN. |
| `campaign.prohibited-content` | error | The draft flags content carriers prohibit in A2P messages. |
| `campaign.age-gated` | warning | The draft flags age-gated content. |

## Command

```bash
npx anointed-deliverability --help
```

This release carries the command shape only: `--help` prints the usage and exits 0, and every other invocation prints
the usage to standard error and exits 2. The checks are available from the library; the JSON report and `--fail-under`
need the npm bin, which lands with #981, and the dotnet tool (`anointed-deliverability`) already runs them.

## Sources

The checks follow these specifications and policies. Re-check each at the source before relying on it; sender rules
change, and a newer RFC can obsolete an old one.

- RFC 7208, Sender Policy Framework (SPF): https://www.rfc-editor.org/rfc/rfc7208. The 10 DNS-mechanism lookup limit,
  the 2 void-lookup limit, `include`, `redirect` and `all`.
- RFC 6376, DomainKeys Identified Mail (DKIM) Signatures: https://www.rfc-editor.org/rfc/rfc6376. Selector records at
  `<selector>._domainkey.<domain>`, tags `v`, `k`, `p`, `t`; an empty `p=` means the key is revoked.
- RFC 8301, Cryptographic Algorithm and Key Usage Update to DKIM: https://www.rfc-editor.org/rfc/rfc8301. The 1024-bit
  minimum RSA key and the deprecation of sha1.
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
  change, so the preflight reads a data table instead of hard-coding them.

## License

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/js/anointed-deliverability
