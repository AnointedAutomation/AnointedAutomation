# AnointedAutomation.Deliverability
Jesus is King ✝️


Email deliverability preflight for .NET, with no runtime dependencies. It checks a sending domain's SPF, DKIM and
DMARC records, the `List-Unsubscribe` and RFC 8058 one-click headers, Gmail and Yahoo bulk-sender readiness, and a
10DLC SMS campaign before anything is sent.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.Deliverability`.

## Coverage

| Area | Checks | Source RFC or page |
|---|---|---|
| SPF | `SpfChecker`: record publication, token syntax, the 10-lookup and 2-void-lookup limits, `include` and `redirect` loops, the `all` verdict, record size, authorized ranges | RFC 7208 |
| DKIM | `DkimChecker`: selector keys, CNAME chains, key type and size, revoked and test keys, SHA-1-only signing | RFC 6376, RFC 8301 |
| DMARC | `DmarcChecker`: policy, alignment, aggregate and forensic reporting, external report authorization, subdomain policy | RFC 7489 |
| Unsubscribe headers | `UnsubscribeHeaderChecker`: `List-Unsubscribe`, the `List-Unsubscribe-Post` one-click token, DKIM coverage of both headers | RFC 2369, RFC 8058 |
| Reverse DNS | `PtrChecker`: forward-confirmed PTR records for every sending address | Google sender guidelines |
| Readiness score | `ReadinessScorer`: one 0 to 100 score and a ready flag per provider, with the failed and unassessed requirements | Google sender guidelines, Yahoo Sender Hub |
| 10DLC campaign | `TenDlcPreflight`: use case, description, samples, opt-in, opt-out, help, privacy policy, terms, prohibited content | The Campaign Registry, CTIA |
| DNS | `IDnsResolver`, `UdpTcpDnsResolver`: every network read, with timeouts and size limits | RFC 1035 |

## Quick start

```csharp
using AnointedAutomation.Deliverability;
using AnointedAutomation.Deliverability.Dns;
using AnointedAutomation.Deliverability.Spf;

DnsResolverOptions options = DnsResolverOptions.Recommended(DnsResolverOptions.FromSystem());
UdpTcpDnsResolver resolver = new UdpTcpDnsResolver(options);

SpfResult spf = await SpfChecker.CheckAsync("example.org", resolver);
foreach (DeliverabilityFinding finding in spf.Findings)
{
    Console.WriteLine(finding.Code + ": " + finding.Message);
}
```

The checks never throw for an audit outcome: a missing, duplicated or broken record is a finding. Pass any other
`IDnsResolver` to run the same check over fixed answers, as the tests and the
[examples](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/examples/deliverability) do.

## Fix guide

Every finding code has one plain-language entry with what it means, why Gmail and Yahoo care and the record to change:
[Deliverability fix guide](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/docs/deliverability/fix-guide.md).
Send that page to the person who owns DNS, not the RFC.

## Limits

- No live reputation data. This package does not read Postmaster Tools, a blocklist, a seed list or a complaint feed,
  so a score of 100 says the published records are right, not that the mail lands in the inbox.
- No content checking. Nothing reads the body of a message, so spam and phishing checks are out of scope.
- No TLS or format probe. The readiness rows `tls` and `message-format` are always `NotAssessed`.
- No Public Suffix List. The caller passes the organizational domain, because a bundled list would go stale.
- DNS changes take up to 48 hours to appear. A new record can pass a minute later on one resolver and fail on another
  until the change propagates.

## Status

This release adds the SPF check tracked by #838, the DKIM selector check tracked by #839, the DMARC check
tracked by #840, the unsubscribe header check tracked by #841 and the 10DLC campaign preflight tracked by #843 to
the skeleton from #836: the typed finding and report, the `DnsResult` contract every check reads DNS through,
`SpfChecker`, `DkimChecker`, `DmarcChecker`, `UnsubscribeHeaderChecker` and `TenDlcPreflight`. The other checks
ship in the epic's child issues:

| Area | Issue |
|---|---|
| DNS resolvers (JS `node:dns`, .NET minimal RFC 1035 client) with timeouts and size limits | #837 |
| DMARC per RFC 7489 (policy, alignment, reporting, subdomain policy) | #840 |
| Gmail and Yahoo bulk-sender readiness score | #842 |
| 10DLC campaign-registration preflight | #843 |
| CLI with JSON output and CI exit codes | #844 |
| npm port of the checks and scorer with identical findings | #845 |
| Deterministic fake-resolver suite and cross-stack fixtures | #846 |

Until #837 lands there is no default resolver in this package; a check cannot touch the network, so every test and
every caller supplies an `IDnsResolver`.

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

## SPF

`SpfChecker.CheckAsync(domain, resolver)` reads the domain's TXT records, keeps the one that starts with `v=spf1` and
walks it per RFC 7208: token syntax, the 10-lookup and 2-void-lookup limits, `include` and `redirect` recursion with
loop detection, the `all` verdict, the record size and the flattened IPv4 and IPv6 ranges the tree authorizes. A
missing, duplicate, broken or looping record is a finding, never an exception.

```csharp
using AnointedAutomation.Deliverability.Spf;

SpfResult result = await SpfChecker.CheckAsync("example.com", resolver);

Console.WriteLine(result.Record);           // v=spf1 include:_spf.example.net -all
Console.WriteLine(result.LookupCount);      // 1
foreach (string range in result.AuthorizedRanges)
{
    Console.WriteLine(range);               // 192.0.2.0/24
}
```

`SpfResult` carries `Domain`, `Record` (null when the domain has none or several), `LookupCount`, `VoidLookupCount`,
`LookupPath` (each lookup as `include:_spf.example.net`), `AuthorizedRanges` (sorted ordinal, deduplicated, capped at
500) and `Findings` (sorted by severity descending, then code and evidence, so two runs give the same output). The
count follows the RFC exactly: `include`, `a`, `mx`, `ptr`, `exists` and `redirect` count once; `ip4`, `ip6`, `all` and
`exp` never count. A term with a macro is counted but not followed, because this check never expands a macro. The
`all` verdict is read from the checked domain's own record and, when a `redirect` is followed, from the record it names,
because a redirect target replaces the root's verdict (RFC 7208 section 6.1); an `include` never replaces it.

| Code | Severity | Rule |
|---|---|---|
| `spf.missing` | Error | The domain publishes no SPF record (section 4.5) |
| `spf.multiple-records` | Error | More than one SPF record at one name (section 4.5) |
| `spf.syntax` | Error | A token is not valid SPF; the evidence is the token (section 4.6) |
| `spf.ptr-used` | Warning | `ptr` is used, which RFC 7208 discourages (section 5.5) |
| `spf.include-loop` | Error | An include or redirect leads back to a domain already on the path (section 4.6.4) |
| `spf.include-missing` | Error | An include target publishes no SPF record (section 5.2) |
| `spf.too-many-lookups` | Error | The tree needs more than 10 lookups (section 4.6.4) |
| `spf.too-many-mx-hosts` | Error | An `mx` term names more than 10 hosts (section 4.6.4) |
| `spf.too-many-void-lookups` | Error | More than 2 lookups answer NXDOMAIN or NODATA (section 4.6.4) |
| `spf.all-pass` | Error | `+all` or a bare `all` authorizes every sender (section 5.1) |
| `spf.all-neutral` | Warning | `?all` gives receivers no verdict (section 5.1) |
| `spf.all-softfail` | Info | `~all` marks unlisted senders as a soft failure (section 5.1) |
| `spf.no-all` | Warning | No `all` and no `redirect` (section 4.7) |
| `spf.redirect-ignored` | Info | `redirect` next to an `all` term is ignored (section 6.1) |
| `spf.macros-not-evaluated` | Info | A macro is checked for syntax only and not expanded (section 7) |
| `spf.dns-error` | Warning | A lookup timed out or failed; that branch is not followed (section 4.4) |
| `spf.record-large` | Info | The record is over 450 bytes (section 3.4) |
| `spf.lookup-traversal-capped` | Info | The walk stopped after 50 lookups (section 4.6.4) |
| `spf.ranges-truncated` | Info | More than 500 authorized ranges (section 5.6) |

## DKIM

`DkimChecker.CheckAsync(domain, selectors, options, resolver)` reads the key record at
`<selector>._domainkey.<domain>` per RFC 6376 section 3.6.1. DKIM keys cannot be found without a selector, so the
caller passes the selectors it signs with; `DkimCheckOptions.DiscoverCommonSelectors` opts into probing the nine common
names in `DkimChecker.CommonSelectors` (`default`, `selector1`, `selector2`, `s1`, `s2`, `k1`, `google`, `mail`,
`dkim`). The checker follows a CNAME chain of at most eight hops, then reads one TXT record. It parses the `v`, `k`,
`h`, `p` and `t` tags, reads the RSA modulus length from the DER key or checks the 32-byte ed25519 key (RFC 8463), and
reports a missing selector, a revoked key, an unknown key type, a short key, a test key, a SHA-1-only `h=` or a DNS
failure as a finding. A missing selector that discovery found is not a finding, because the sender never claimed it.

```csharp
using AnointedAutomation.Deliverability.Dkim;

DkimResult result = await DkimChecker.CheckAsync(
    "example.com",
    new string[] { "selector1" },
    new DkimCheckOptions(),
    resolver);

foreach (DkimSelectorResult selector in result.Selectors)
{
    Console.WriteLine(selector.Selector);   // selector1
    Console.WriteLine(selector.Found);      // true
    Console.WriteLine(selector.KeyType);    // rsa
    Console.WriteLine(selector.KeyBits);    // 2048
}
```

`DkimResult` carries `Domain`, `Selectors` (one `DkimSelectorResult` per selector, in the order checked) and
`Findings` (sorted by severity descending, then code and evidence). `DkimSelectorResult` carries `Selector`, `Found`,
`KeyType` (`rsa` when the `k` tag is absent), `KeyBits` (the RSA modulus length, or 256 for ed25519), `Revoked` and
`TestMode`. When no checked selector has a key record, one `dkim.none-found` finding covers the run.

| Code | Severity | Rule |
|---|---|---|
| `dkim.syntax` | Error | The record is not a valid tag list, repeats a tag, has `v` not first or not `DKIM1`, has no `p=`, is not valid base64 or DER, is an ed25519 key that is not 32 bytes, or the name has more than one TXT record (section 3.6.1) |
| `dkim.selector-missing` | Error | A selector the caller asked for has no key record (section 3.6.1) |
| `dkim.none-found` | Error | No checked selector has a key record (section 3.6.1) |
| `dkim.cname-chain-too-long` | Error | The CNAME chain is longer than 8 hops, so no key record was read (section 3.6.1) |
| `dkim.key-type` | Error | `k` is neither `rsa` nor `ed25519` (section 3.6.1) |
| `dkim.key-too-short` | Error | The RSA modulus is under 1024 bits (section 3.6.1) |
| `dkim.key-revoked` | Warning | `p=` is empty, which revokes the key (section 3.6.1) |
| `dkim.test-mode` | Warning | `t=y` marks the key as a test key (section 3.6.1) |
| `dkim.sha1-only` | Warning | `h=` lists only `sha1`, which RFC 8301 deprecates (RFC 8301 section 3.1) |
| `dkim.dns-error` | Warning | The TXT query timed out or failed; the selector was not checked (section 3.6.1) |
| `dkim.key-short` | Info | The RSA modulus is under 2048 bits, the recommended size (section 3.6.1) |

## DMARC

`DmarcChecker.CheckAsync(domain, organizationalDomain, resolver)` reads the TXT records at `_dmarc.<domain>`, falls
back to `_dmarc.<organizationalDomain>` when a subdomain publishes none (RFC 7489 section 6.6.3), validates the tags of
section 6.3 and reports the effective policy the readiness score reads: `p` from the domain's own record, or `sp` (else
`p`) from the organizational record that covers a subdomain. The organizational domain is a required argument: this
package bundles no Public Suffix List, so the caller passes the registrable domain, which is the only safe boundary for
suffixes such as `co.uk`.

```csharp
using AnointedAutomation.Deliverability.Dmarc;

DmarcResult result = await DmarcChecker.CheckAsync("mail.example.com", "example.com", resolver);

Console.WriteLine(result.EffectivePolicy);   // Quarantine
Console.WriteLine(result.Source);            // Organizational
Console.WriteLine(result.Pct);               // null when the record has no pct
```

`DmarcResult` carries `Domain`, `Record` (null when no record was used), `Source` (`Domain` or `Organizational`),
`EffectivePolicy`, `Pct`, `Adkim`, `Aspf`, `Rua`, `Ruf` (each URI without its `!size` suffix) and `Findings` (sorted by
severity descending, then code and evidence, so two runs give the same output). `DmarcPolicy` is `None` (undetermined,
because DNS timed out or failed), `Missing`, `NoneMonitor` (`p=none`), `Quarantine` or `Reject`; `None` is the enum
convention's undetermined value, so `p=none` maps to `NoneMonitor`. `DmarcRecordSource` is `None`, `Domain` or
`Organizational`.

The check reads `v`, `p`, `sp`, `pct`, `adkim`, `aspf`, `rua` and `ruf` and ignores an unknown tag as section 6.3
allows. Discovery follows section 6.6.3: only a record whose first tag is `v=DMARC1` is a DMARC record, so a record
with the tag later is not used and the organizational fallback still runs. That discarded record is still reported as
`dmarc.syntax`, because the order is the publisher's mistake. Inside a DMARC record `p` must be the second tag, and a
wrong order there is also a `dmarc.syntax` error. `rua` and `ruf` entries are comma-separated URIs with an optional
`!size` suffix; the scheme must be `mailto` or `https`, and a `mailto` destination outside the organizational domain
needs its own `v=DMARC1` record at `<domain>._report._dmarc.<destination>` (section 7.1), where `<domain>` is the
domain that published the record, so an inherited organizational record is authorized once at the organizational
domain. Nothing is sent to a report URI.

| Code | Severity | Rule |
|---|---|---|
| `dmarc.missing` | Error | No `v=DMARC1` record at the domain or its organizational domain (section 6.6.3) |
| `dmarc.multiple-records` | Error | More than one DMARC record at one name (section 6.6.3) |
| `dmarc.syntax` | Error | `v=DMARC1` is not the first tag, `p` is not second, a part is not `tag=value`, `pct` is not 0 to 100, or a `mailto` names no domain (section 6.3) |
| `dmarc.policy-invalid` | Error | `p` is missing, or `p` or `sp` is not `none`, `quarantine` or `reject` (section 6.3) |
| `dmarc.policy-none` | Info | `p=none`; it meets the Gmail and Yahoo minimum and protects nothing (section 6.3) |
| `dmarc.pct-partial` | Warning | `pct` is below 100, so part of the mail is monitored only (section 6.3) |
| `dmarc.subdomain-weaker` | Info | `sp` is weaker than `p` (section 6.3) |
| `dmarc.no-rua` | Warning | The record names no `rua`, so no aggregate reports arrive (section 6.3) |
| `dmarc.report-uri-scheme` | Error | A `rua` or `ruf` URI is not `mailto` or `https` (section 6.3) |
| `dmarc.report-uri-unauthorized` | Warning | An external `mailto` destination has no authorization record (section 7.1) |
| `dmarc.alignment-invalid` | Error | `adkim` or `aspf` is neither `r` nor `s` (section 6.3) |
| `dmarc.dns-error` | Warning | A TXT lookup timed out or failed, so the policy is undetermined (section 6.6.3) |

## Unsubscribe headers

`UnsubscribeHeaderChecker.Check(rawHeaders, kind)` reads a sample message's header block, unfolded per RFC 5322 and up
to the first empty line, and validates `List-Unsubscribe` (RFC 2369), the exact `List-Unsubscribe-Post` token (RFC 8058
section 3.1) and the `h=` coverage of both headers in `DKIM-Signature` (RFC 8058 section 4). The name and value overload
takes headers that are already parsed. Marketing mail needs one-click unsubscribe; transactional mail is only checked
when it carries the headers. Nothing is fetched or verified: no request goes to a URI and no signature is checked.

```csharp
using AnointedAutomation.Deliverability.Unsubscribe;

UnsubscribeResult result = UnsubscribeHeaderChecker.Check(rawHeaders, MessageKind.Marketing);

Console.WriteLine(result.OneClickReady);   // true
foreach (string uri in result.UnsubscribeUris)
{
    Console.WriteLine(uri);                 // https://example.com/unsubscribe
}
```

`UnsubscribeResult` carries `UnsubscribeUris` (every entry, in header order), `OneClickReady` (true for marketing mail
with no error finding) and `Findings` (sorted by severity descending, then code and evidence). `MessageKind.None` is the
undetermined value and is rejected.

| Code | Severity | Rule |
|---|---|---|
| `unsub.missing` | Error | Marketing mail has no `List-Unsubscribe` header (RFC 2369 section 3.2) |
| `unsub.duplicate-header` | Error | More than one `List-Unsubscribe` header (RFC 2369 section 3.2) |
| `unsub.syntax` | Error | Text outside the `<URI>` entries (RFC 2369 section 3.2) |
| `unsub.no-https` | Error | No `https:` URI, so one-click is impossible (RFC 8058 section 3.1) |
| `unsub.http-uri` | Warning | An `http:` URI is insecure (RFC 8058 section 3.1) |
| `unsub.multiple-https` | Info | More than one `https:` URI; a client uses the first (RFC 8058 section 3.1) |
| `unsub.no-post-header` | Error | Marketing mail has no `List-Unsubscribe-Post` header (RFC 8058 section 3.1) |
| `unsub.post-value` | Error | The post value is not exactly `List-Unsubscribe=One-Click`, which is case-sensitive (RFC 8058 section 3.1) |
| `unsub.no-dkim-signature` | Error | Marketing mail has no `DKIM-Signature` header (RFC 8058 section 4) |
| `unsub.not-signed` | Error for marketing, Warning for transactional | No signature lists both headers in `h=` (RFC 8058 section 4) |
| `unsub.signature-not-verified` | Info | A signature covers both headers; it is not verified here (RFC 8058 section 4) |

## 10DLC preflight

`TenDlcPreflight.Check(registration)` validates a US A2P 10DLC campaign registration draft before it is submitted to a
registry or carrier, and returns a `TenDlcResult` whose `ReadyToSubmit` is true when no finding is an error. Nothing
is fetched and no registry is called: the preflight is offline, so it runs in CI and in a test without a network.
`CampaignRegistrationJson.Load(json)` reads the draft with camelCase names and rejects an unknown field, a missing
required field and a value that names no use case or opt-in method with `JsonException`.

```csharp
using AnointedAutomation.Deliverability.TenDlc;

CampaignRegistration draft = CampaignRegistrationJson.Load(File.ReadAllText("campaign.json"));
TenDlcPreflight preflight = TenDlcPreflight.LoadDefault();
TenDlcResult result = preflight.Check(draft);

Console.WriteLine(result.ReadyToSubmit);          // false
Console.WriteLine(result.Findings[0].Code);        // campaign.terms-missing
```

`CampaignRegistration` carries the brand legal name, the EIN (null when the brand has none), the use case, the
description, 2 to 5 sample messages, the opt-in method and its written evidence, the opt-out and help keywords, the
help response, the message frequency, the privacy policy URL and text, the terms URL, and the link, phone number,
age-gated and prohibited-content flags. `CampaignUseCase` uses The Campaign Registry's names and `OptInMethod` is
`WebForm`, `Keyword`, `PaperForm`, `Verbal`, `Other` or the undetermined `None`; both `None` values are rejected by the
check as a finding, never thrown.

The rules are a data table, `TenDlc/tendlc-rules.json`, embedded in this package as
`AnointedAutomation.Deliverability.tendlc-rules.json`, because carrier requirements change and differ.

### How to update the 10DLC table

1. Open `TenDlc/tendlc-rules.json` and change the rule, its `severity`, its `enabled` flag or its `source`.
2. Set `lastVerified` on every rule you re-checked to the date you checked it, so the next reader knows how old it is.
3. Do not add a code this package has no check for. A bad table, an unknown key or a duplicate code is refused at load
   with `InvalidDataException`, so the mistake cannot reach a caller.
4. Copy the file to `js/anointed-deliverability/data/tendlc-rules.json` unchanged. A test compares the two files byte for
   byte, so the npm port reports the same findings.
5. Cite the page that states the rule in `source`, and re-read it. Carrier rules change without a notice. The table holds
the parameters (minimum description length, sample limits, shortener hosts, marketing keywords, opt-out pattern) and
one entry per rule with its `severity`, an `enabled` flag, the `source` that explains it and the `lastVerified` date.
`TenDlcPreflight.Load(stream)` reads a custom table, so a caller can disable a rule without a release; a table with an
unknown key, a missing or invalid value, a duplicate code or a code this package has no check for throws
`InvalidDataException`. Findings use the rule's `source` as their `DocUrl`.

| Code | Severity | Rule |
|---|---|---|
| `campaign.use-case-missing` | Error | The draft names no use case |
| `campaign.description-vague` | Error | The description is shorter than the table's minimum, or it never names the brand |
| `campaign.samples-too-few` | Error | Fewer sample messages than the table's minimum |
| `campaign.samples-too-many` | Warning | More sample messages than the table's maximum |
| `campaign.sample-missing-brand` | Error | A sample message never names the brand; the evidence is `sample[<i>]: <text>` |
| `campaign.sample-missing-opt-out` | Error | No sample message matches the table's opt-out pattern (`Reply STOP to opt out` style) |
| `campaign.public-shortener` | Error | A sample message links through a host in the table's shortener list |
| `campaign.sample-use-case-mismatch` | Warning | A non-marketing use case has a sample with a table marketing keyword |
| `campaign.links-undeclared` | Error | The draft says its messages contain no links and a sample has a URL |
| `campaign.links-not-in-samples` | Warning | The draft says its messages contain links and no sample has a URL |
| `campaign.opt-in-unproven` | Error | Opt-in is verbal or other with no evidence, or no method is named |
| `campaign.opt-out-keywords` | Error | The opt-out keywords do not include STOP |
| `campaign.help-missing` | Error | The help keywords lack HELP, or the help response is missing or never names the brand |
| `campaign.frequency-missing` | Error | The draft states no message frequency |
| `campaign.privacy-missing` | Error | The draft has no privacy policy URL |
| `campaign.url-not-https` | Error | The privacy, terms or opt-in URL does not use https |
| `campaign.privacy-no-sms-statement` | Error | Supplied policy text lacks the SMS data-sharing statement (mobile, phone, sms or text is not shared or sold) |
| `campaign.privacy-text-not-supplied` | Info | The caller supplied no policy text, so that statement was not checked |
| `campaign.terms-missing` | Warning | The draft has no terms URL |
| `campaign.charity-needs-ein` | Error | The Charity use case has no EIN |
| `campaign.prohibited-content` | Error | The draft flags sex, hate, alcohol, firearms or tobacco content |
| `campaign.age-gated` | Warning | The draft flags age-gated content |

The rules follow The Campaign Registry's campaign registration requirements and the CTIA Messaging Principles. Both
change, and carriers add their own conditions, so **re-verify each rule against The Campaign Registry and CTIA
documents and update its `lastVerified` date** before you rely on the table. The table is the contract the npm port
must match; the shared fixtures live in `dotnet/AnointedAutomation.Deliverability.Tests/TenDlc/Fixtures/`.

## Reverse DNS (PTR)

`PtrChecker.CheckAsync(sendingIps, resolver)` checks forward-confirmed reverse DNS for each address the caller sends
from: the address needs a PTR name, and an A or AAAA record of each PTR name must be the address again. Gmail and
Yahoo ask for both. An empty address list is rejected, because an unchecked list is not a pass.

```csharp
using System.Net;
using AnointedAutomation.Deliverability.Ptr;

PtrResult ptr = await PtrChecker.CheckAsync(
    new IPAddress[] { IPAddress.Parse("192.0.2.10") },
    resolver);

foreach (PtrIpResult ip in ptr.Ips)
{
    Console.WriteLine(ip.Ip);                // 192.0.2.10
    Console.WriteLine(ip.PtrName);           // mail.example.com
    Console.WriteLine(ip.ForwardConfirmed);  // true
}
```

| Code | Severity | Rule |
|---|---|---|
| `ptr.missing` | Error | The address has no PTR record (Google sender guidelines) |
| `ptr.not-forward-confirmed` | Error | No A or AAAA record of any PTR name is the address again (Google sender guidelines) |

## Readiness score

`ReadinessScorer.Score(input, profile)` turns the SPF, DKIM, DMARC, unsubscribe and PTR results into one score from 0
to 100 and a ready flag for Gmail and Yahoo, so a sender gets one answer and a short fix list instead of five reports.
`SenderProfile` states the volume (`Bulk` or `NonBulk`), the message kind (`Marketing` or `Transactional`) and the
optional spam rate as a percentage; the library never infers the volume, and an undetermined volume or kind is
rejected. A null unsubscribe or PTR result means the caller did not run that check, so its requirement is
`NotAssessed`, never a pass.

```csharp
using AnointedAutomation.Deliverability.Readiness;

ReadinessInput input = new ReadinessInput(spf, dkim, dmarc, unsubscribe, ptr);
SenderProfile profile = new SenderProfile(SenderVolume.Bulk, MessageKind.Marketing, 0.1m);
ReadinessReport readiness = ReadinessScorer.LoadDefault().Score(input, profile);

Console.WriteLine(readiness.Providers[0].Score);   // 100
Console.WriteLine(readiness.Providers[0].Ready);   // true
```

The requirements live in `Readiness/requirements.json`, embedded in the package, so a weight can change without a
code change. `ReadinessScorer.LoadDefault()` reads the embedded table and `Load(stream)` reads another one; an unknown
field or an unknown `check` name throws `InvalidDataException` at load. Each row is
`{ id, provider, check, hard, bulkOnly, marketingOnly, weight, source }`.

| id | check | hard | bulk only | marketing only | weight |
|---|---|---|---|---|---|
| `spf` | `spf-valid` | yes | no | no | 20 |
| `dkim` | `dkim-valid` | yes | no | no | 20 |
| `dmarc` | `dmarc-published` | yes | yes | no | 20 |
| `one-click-unsubscribe` | `unsubscribe-one-click` | yes | yes | yes | 15 |
| `ptr` | `ptr-forward-confirmed` | yes | no | no | 10 |
| `spam-rate` | `spam-rate-below-0.30` | yes | yes | no | 10 |
| `tls` | `tls` | no | no | no | 0 |
| `message-format` | `rfc5322-format` | no | no | no | 0 |

The score is `round(100 * weight of passed / (weight of passed + weight of failed))`, rounded away from zero, over the
rows that apply to the profile; a row with no weight in that sum gives a null score. Any failed hard row caps the
score at 69. `Ready` is true only when no hard row failed or went unassessed. `tls` and `message-format` are always
`NotAssessed`, because this package does not probe TLS or read a message, and they are listed so nothing is implied to
pass. `ToJson()` writes the same shape the npm port must return:

```json
{"providers":[{"provider":"gmail","ready":true,"score":100,"requirements":[{"id":"spf","status":"passed","hard":true,"weight":20}],"failed":[],"notAssessed":["tls","message-format"]}],"findings":[]}
```

A failed hard row adds one `readiness.requirement-failed` error and an unassessed row adds one `readiness.not-assessed`
info finding, both with the evidence `<provider>:<id>`.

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

To add a custom resolver, implement these six methods in a class of your own and pass the instance to any check, for
example `SpfChecker.CheckAsync("example.org", new MyResolver())`. A resolver may wrap a provider SDK, a cache or a
fixture, as long as every query returns a `DnsResult` instead of throwing for a DNS outcome. The
[example resolver](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/examples/deliverability/dotnet/Program.cs)
is the smallest one, and it answers from a fixed map.

A `DnsResult` is a `Status` and the text `Records` of the answer. Ordinary DNS outcomes are statuses, never exceptions:
`Ok`, `NxDomain`, `NoData`, `Timeout` and `ServerFail` (plus the undetermined `None`, which a resolver never returns and
the constructor rejects). An `Ok` answer carries at least one record and every other status carries none, so a failed
lookup can never be mistaken for an empty answer. A TXT record is the joined character-strings of one record and an MX
record is `"<preference> <host>"`. CNAME is part of the contract because the DKIM selector check (#839) follows alias
chains.

Tests answer from `FakeDnsResolver` in the test project: `Set(type, name, result)` and `QueryCount(type, name)`, names
matched after trimming one trailing dot and ignoring case, and `NxDomain` for a name with no answer set.

## Default resolver

`UdpTcpDnsResolver` is the default `IDnsResolver`: a minimal RFC 1035 client over `System.Net.Sockets` with no
third-party package and no baked-in public server. It asks the name servers you give it over UDP with an EDNS0 record
that advertises 4096 bytes, repeats the query over TCP when the answer sets the truncation bit, retries a bounded number
of times over each name server in order, caps a response at 4096 bytes on UDP and 65535 on TCP, refuses a compression
pointer that does not point strictly backwards (so a pointer loop cannot hang the parser) and a name over 255 octets,
and caches one answer per type and lower-cased name for its own lifetime, so a check never asks twice. The shared
query belongs to the resolver: a caller's token cancels only that caller's wait, so a canceled check never leaves a
canceled answer in the cache for the next one.

```csharp
using AnointedAutomation.Deliverability.Dns;

DnsResolverOptions options = DnsResolverOptions.Recommended(DnsResolverOptions.FromSystem());
UdpTcpDnsResolver resolver = new UdpTcpDnsResolver(options);

DnsResult txt = await resolver.QueryTxtAsync("example.com");
foreach (string error in resolver.LastErrors)
{
    Console.Error.WriteLine(error);   // the CLI is the logging edge
}
```

`DnsResolverOptions(Nameservers, QueryTimeout, Retries, MaxConcurrency)` keeps every value explicit: at least one name
server, a timeout from 100 ms to 60 s, 0 to 3 retries and 1 to 64 concurrent queries; anything else is an argument
error. `DnsResolverOptions.Recommended(nameservers)` returns a 5 second timeout, one retry and 8 concurrent queries, and
`DnsResolverOptions.FromSystem()` reads the operating system's DNS addresses and throws
`InvalidOperationException("No system DNS servers found; pass Nameservers explicitly.")` when there are none, so the
library never falls back to a public resolver.

A socket failure or an unreadable answer is never hidden: it is recorded in `LastErrors` as
`<server> <name>: <ExceptionType>: <Message>`, the next name server is tried, and the query ends as `ServerFail` when
none answered. A query with no answer at all after the retries is `Timeout`. DNS-over-HTTPS, DNSSEC validation, TTLs
and caching across runs are out of scope.

The npm package's default resolver is `createNodeDnsResolver` over `node:dns/promises`.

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
- The Campaign Registry, campaign registration: https://www.campaignregistry.com/. The use case, description, sample
  messages, opt-in flow, opt-out and help keywords, privacy policy and terms of service a 10DLC campaign declares.
- CTIA, Messaging Interoperability and the Messaging Principles and Best Practices:
  https://www.ctia.org/the-wireless-industry/industry-commitments/messaging-interoperability-sms-mms. Brand naming in
  messages, opt-out and help handling, no public URL shorteners, and the consent record.
- Rules differ by carrier and change, so the 10DLC preflight reads a data table (#843) instead of hard-coding them.
  Each rule carries its `source` and `lastVerified` date.

## License

MIT. See the repository's LICENSE. Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/develop/dotnet/AnointedAutomation.Deliverability
