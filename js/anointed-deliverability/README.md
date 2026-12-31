# @anointedautomation/anointed-deliverability
Jesus is King ✝️


Email deliverability preflight for Node.js, with no runtime dependencies. It checks a sending domain's SPF, DKIM and
DMARC records, the `List-Unsubscribe` and RFC 8058 one-click headers, the reverse DNS of the sending addresses, the
Gmail and Yahoo bulk-sender readiness score, and a 10DLC SMS campaign before anything is sent.

The checks are a port of the [.NET package](../../dotnet/AnointedAutomation.Deliverability/README.md)
`AnointedAutomation.Deliverability`: the same finding codes, severities, messages and JSON, so a team can run the same
preflight from Node or .NET and get the same answers.

MIT licensed. Requires Node.js 20 or newer. Installs with `npm install @anointedautomation/anointed-deliverability`.

## Deprecation notice

Support for Node.js 20 will be removed by 2027-03-31. Upgrade to Node.js 22 or newer before then.

## Coverage

| Area | Checks | Source RFC or page |
|---|---|---|
| SPF | `checkSpf`: record publication, token syntax, the 10-lookup and 2-void-lookup limits, `include` and `redirect` loops, the `all` verdict, record size, authorized ranges | RFC 7208 |
| DKIM | `checkDkim`: selector keys, CNAME chains, key type and size, revoked and test keys, SHA-1-only signing | RFC 6376, RFC 8301 |
| DMARC | `checkDmarc`: policy, alignment, aggregate and forensic reporting, external report authorization, subdomain policy | RFC 7489 |
| Unsubscribe headers | `checkUnsubscribeHeaders`: `List-Unsubscribe`, the `List-Unsubscribe-Post` one-click token, DKIM coverage of both headers | RFC 2369, RFC 8058 |
| Readiness score | `scoreReadiness`: one 0 to 100 score and a ready flag per provider, with the failed and unassessed requirements | Google sender guidelines, Yahoo Sender Hub |
| Reverse DNS | `checkPtr`: a PTR name for every sending address, forward-confirmed by an A or AAAA record that is the address again | Google sender guidelines |
| 10DLC campaign | `checkTenDlc`: use case, description, samples, opt-in, opt-out, help, privacy policy, terms, prohibited content | The Campaign Registry, CTIA |
| DNS | `createNodeDnsResolver`, the six-method resolver contract: every network read, with timeouts and size limits | RFC 1035 |

## Quick start

```js
import { checkSpf, createNodeDnsResolver } from "@anointedautomation/anointed-deliverability";

const resolver = createNodeDnsResolver({ servers: "system", timeoutMs: 5000, tries: 1 });
const spf = await checkSpf("example.org", resolver);

for (const finding of spf.findings) {
  console.log(`${finding.code}: ${finding.message}`);
}
```

The checks never throw for an audit outcome: a missing, duplicated or broken record is a finding. Pass any object with the
six resolver methods to run the same check over fixed answers, as the tests and the
[examples](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/examples/deliverability) do.

## Fix guide

Every finding code has one plain-language entry with what it means, why Gmail and Yahoo care and the record to change:
[Deliverability fix guide](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/docs/deliverability/fix-guide.md).
Send that page to the person who owns DNS, not the RFC.

## Limits

- No live reputation data. This package does not read Postmaster Tools, a blocklist, a seed list or a complaint feed, so
  a score of 100 says the published records are right, not that the mail lands in the inbox.
- No content checking. Nothing reads the body of a message, so spam and phishing checks are out of scope.
- No TLS or format probe. The readiness rows `tls` and `message-format` are always not assessed.
- No Public Suffix List. The caller passes the organizational domain, because a bundled list would go stale.
- DNS changes take up to 48 hours to appear. A new record can pass a minute later on one resolver and fail on another
  until the change propagates.

## Status

The npm package ships every check in the coverage table above, and `npx anointed-deliverability` runs the same three
commands as the dotnet tool `AnointedAutomation.Deliverability.Cli`: the same flags, the same readable text and JSON,
and the same exit codes, checked against the `cli` goldens in
`dotnet/AnointedAutomation.Deliverability.Tests/TestData/parity/cli/`. A CI job can use either tool (see
[the CI example](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/examples/deliverability/ci.yml)).

### Parity fixtures

The cases live with the .NET package, in `dotnet/AnointedAutomation.Deliverability.Tests/TestData/parity/dns/`: each
file holds the records and the `expected` JSON the .NET package writes for them. `test/parity.test.js` runs every case
here and fails when a code, severity, message, evidence or docUrl differs. The expected files were written by the .NET package itself, so regenerate them with the .NET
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

To add a custom resolver, pass any object with these six methods to a check, for example
`checkSpf("example.org", myResolver)`. It may wrap a provider client, a cache or a fixture, as long as every query
returns a `DnsResult` instead of throwing for a DNS outcome. The
[example resolver](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/examples/deliverability/node/check.mjs)
is the smallest one, and it answers from a fixed map.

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

## Command

```bash
npx anointed-deliverability check example.org --selector s1 --marketing
npx anointed-deliverability check example.org --selector s1 --sender-ip 192.0.2.10 --marketing --bulk --spam-rate 0.05 --json
npx anointed-deliverability headers message.txt
cat message.txt | npx anointed-deliverability headers -
npx anointed-deliverability sms registration.json
```

`check` needs a domain, exactly one of `--marketing` and `--transactional`, and at least one `--selector` or
`--discover-selectors`. A compliant domain prints its score and the findings it still has to report:

```console
$ npx anointed-deliverability check example.org --selector s1 --sender-ip 192.0.2.10 --marketing --bulk --spam-rate 0.05
Sender profile: bulk=true, marketing
Score: 100/100

INFO readiness.not-assessed: The Gmail requirement message-format was not assessed, so it is not counted as a pass.
 Fix: Supply the input the requirement needs, so it is checked instead of skipped.
 See: https://support.google.com/a/answer/81126
```

| Option | Meaning |
|---|---|
| `--selector <s>` | DKIM selector to read at `<s>._domainkey.<domain>` (repeatable). |
| `--discover-selectors` | Also try a fixed list of common DKIM selectors. |
| `--sender-ip <ip>` | Check the forward and reverse DNS of a sending IP (repeatable). |
| `--marketing`, `--transactional` | The sender profile. Exactly one for `check`; `headers` defaults to the marketing rules. |
| `--bulk` | The sender sends bulk mail. Absent means not bulk; the first output line states it. |
| `--spam-rate <n>` | Complaint rate in percent, 0 to 100. A bulk sender that gives none is told the requirement was not assessed. |
| `--nameserver <ip>` | DNS server to query (repeatable). Default the system servers. |
| `--timeout <ms>` | Timeout for each DNS query in milliseconds. Default the recommended 5000. |
| `--json` | Print the machine readable report. |
| `--fail-under <n>` | Exit 1 when the score is below `n` (0 to 100). |
| `-h`, `--help` | Show the help. |
| `--version` | Show the version in `package.json`, never invented. |

Exit code `0` means the check passed, `1` an error finding or a score below `--fail-under`, and `2` a usage error (an
unknown flag, a missing value, a bad number or a missing file): the message and the usage go to standard error. The
score is 100, less 20 per error and 5 per warning, never below zero. The full reference, including the JSON shape, is
in
[the dotnet CLI README](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Deliverability.Cli/README.md),
and [the CI example](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/examples/deliverability/ci.yml)
shows the step that fails a build below a score.

## Unsubscribe headers

`checkUnsubscribeHeaders(headers, kind)` reads a header block (or a list of name and value pairs) offline: the
`List-Unsubscribe` URIs of RFC 2369 section 3.2, the exact `List-Unsubscribe-Post: List-Unsubscribe=One-Click` token of
RFC 8058 section 3.1, and whether a `DKIM-Signature` lists both headers in its `h=` tag (section 4). It never sends a
request and never verifies a signature. A marketing message is one-click ready when no finding is an error; a
transactional message has its headers checked only when they are present. `parseHeaderBlock(raw)` unfolds the raw
header block first, so a folded line is read as one value.

## Readiness score

`scoreReadiness(input, profile)` turns the SPF, DKIM, DMARC, unsubscribe and PTR results into a 0 to 100 score and a
ready flag for Gmail and Yahoo. The score is the weighted share of the requirements that passed, rounded away from
zero; any failed hard requirement caps it at 69, and a requirement whose input was not supplied is not assessed
rather than passed. The weights live in `data/readiness-weights.json`, the .NET `requirements.json` copied byte for
byte, so a weight changes without a code change. `scoreReadinessWithTable(input, profile, json)` reads another table.

## Reverse DNS

`checkPtr(sendingIps, resolver)` reads the PTR name of every sending address and checks that an A or AAAA record of a
PTR name is the address again (forward-confirmed reverse DNS). A missing name is `ptr.missing`, a name that does not
point back is `ptr.not-forward-confirmed`, and both are errors because Gmail and Yahoo ask for reverse DNS that the
forward lookup confirms. `check` runs it for every `--sender-ip`, and the readiness `ptr` requirement reads its answer.

## 10DLC preflight

`checkTenDlc(registration)` validates a US A2P campaign registration draft and returns typed findings, never an
exception for an ordinary audit outcome. The rules, their severities, the shortener hosts, the marketing keywords and
the opt-out pattern live in `data/tendlc-rules.json`, the .NET `tendlc-rules.json` copied byte for byte, and every rule
carries the source that explains it and the date a maintainer last checked it. `readyToSubmit` is true when no finding
is an error. `loadCampaignRegistration(json)` reads a draft from JSON and rejects an unknown field, a missing required field or an unknown enum name, and `loadTenDlcRules(json)` reads an alternative table.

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
