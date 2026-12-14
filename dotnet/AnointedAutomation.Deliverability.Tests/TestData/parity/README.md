# Shared parity fixtures

Jesus is King ✝️

One fixture set, read by both stacks. The .NET tests run it today (`ParityFixtureTests`), and the npm tests of #921 and
#923 read the same files by relative path, so the same DNS answers, headers and registration print the same report JSON
in both languages. No test sends a packet, opens a socket or calls a registry.

## Layout

| Folder | One file holds | Read by |
|---|---|---|
| `dns/` | `check` (`spf`, `dkim` or `dmarc`), `domain`, `organizationalDomain` for DMARC, `selectors` for DKIM, `profile`, `records` and `expected` | `SpfChecker`, `DkimChecker`, `DmarcChecker` |
| `headers/` | `check` (`headers`), `kind` (`marketing` or `transactional`), `headers` and `expected` | `UnsubscribeHeaderChecker` |
| `sms/` | `check` (`sms`), `registration` and `expected` | `CampaignRegistrationJson` and `TenDlcPreflight` |
| `cli/` | the goldens a CLI run prints (`check-compliant.txt`, `check-compliant.json`) and the registration its `sms` command reads (`sms-vague.json`) | `DeliverabilityCliTests` |

`expected` is the exact text of `DeliverabilityReport.ToJson()` for the check's findings, written on one line. The test
compares it byte for byte, so keep it compact: a reformatted `expected` block fails the test. Generate it by running the
check, then review the finding against the RFC section or guideline its `docUrl` names.

`profile` is the sending profile of the domain (`bulk`, `marketing`, `spamRatePercent` as a decimal string so .NET has
no float drift, and `senderIps`). The bulk-sender readiness score (#842) will read it; today the loader validates it.

## DNS answers

`records` maps a name to a map of record type to either the list of records or one status word:

```json
{
  "example.com": { "TXT": ["v=spf1 -all"] },
  "mx.example.com": { "MX": ["10 m1.example.com", "20 m2.example.com"] },
  "slow.example.com": { "A": "timeout" }
}
```

A name that is absent answers `NxDomain`. A listed name with no record of the asked type answers `NoData`. A type
value may be the word `nxdomain`, `nodata`, `timeout` or `servfail` instead of a list, which is how a fixture states a
DNS failure without a network. The type is one of `TXT`, `A`, `AAAA`, `MX`, `PTR` and `CNAME`; anything else is an
error.

## Coverage

`Fixtures_CoverEveryFindingCode` compares every code the checkers define (`FindingCodes.All`) with the union of the
codes in every `expected` block. A code with no fixture fails the test and is listed.

| Code | Fixture |
|---|---|
| `campaign.age-gated` | `sms/sms-sample-defects.json` |
| `campaign.charity-needs-ein` | `sms/sms-charity-without-ein.json` |
| `campaign.description-vague` | `sms/sms-missing-fields.json` |
| `campaign.frequency-missing` | `sms/sms-missing-fields.json` |
| `campaign.help-missing` | `sms/sms-missing-fields.json` |
| `campaign.links-not-in-samples` | `sms/sms-marketing-keywords.json` |
| `campaign.links-undeclared` | `sms/sms-sample-defects.json` |
| `campaign.opt-in-unproven` | `sms/sms-opt-in-and-privacy.json` |
| `campaign.opt-out-keywords` | `sms/sms-too-many-samples.json` |
| `campaign.privacy-missing` | `sms/sms-missing-fields.json` |
| `campaign.privacy-no-sms-statement` | `sms/sms-opt-in-and-privacy.json` |
| `campaign.privacy-text-not-supplied` | `sms/sms-missing-fields.json` |
| `campaign.prohibited-content` | `sms/sms-sample-defects.json` |
| `campaign.public-shortener` | `sms/sms-sample-defects.json` |
| `campaign.sample-missing-brand` | `sms/sms-sample-defects.json` |
| `campaign.sample-missing-opt-out` | `sms/sms-sample-defects.json` |
| `campaign.sample-use-case-mismatch` | `sms/sms-marketing-keywords.json` |
| `campaign.samples-too-few` | `sms/sms-missing-fields.json` |
| `campaign.samples-too-many` | `sms/sms-too-many-samples.json` |
| `campaign.terms-missing` | `sms/sms-missing-fields.json` |
| `campaign.url-not-https` | `sms/sms-opt-in-and-privacy.json` |
| `campaign.use-case-missing` | `sms/sms-missing-fields.json` |
| `dkim.cname-chain-too-long` | `dns/dkim-cname-chain.json` |
| `dkim.dns-error` | `dns/dkim-dns-error.json` |
| `dkim.key-revoked` | `dns/dkim-key-defects.json` |
| `dkim.key-short` | `dns/dkim-key-defects.json` |
| `dkim.key-too-short` | `dns/dkim-key-defects.json` |
| `dkim.key-type` | `dns/dkim-key-defects.json` |
| `dkim.none-found` | `dns/dkim-none-found.json` |
| `dkim.selector-missing` | `dns/dkim-none-found.json` |
| `dkim.sha1-only` | `dns/dkim-key-defects.json` |
| `dkim.syntax` | `dns/dkim-key-defects.json` |
| `dkim.test-mode` | `dns/dkim-key-defects.json` |
| `dmarc.alignment-invalid` | `dns/dmarc-syntax-alignment-scheme.json` |
| `dmarc.dns-error` | `dns/dmarc-dns-error.json` |
| `dmarc.missing` | `dns/dmarc-missing-record.json` |
| `dmarc.multiple-records` | `dns/dmarc-multiple-records.json` |
| `dmarc.no-rua` | `dns/dmarc-policy-none-no-rua.json` |
| `dmarc.pct-partial` | `dns/dmarc-subdomain-weaker-pct.json` |
| `dmarc.policy-invalid` | `dns/dmarc-policy-invalid.json` |
| `dmarc.policy-none` | `dns/dmarc-policy-none-no-rua.json` |
| `dmarc.report-uri-scheme` | `dns/dmarc-syntax-alignment-scheme.json` |
| `dmarc.report-uri-unauthorized` | `dns/dmarc-unauthorized-report.json` |
| `dmarc.subdomain-weaker` | `dns/dmarc-subdomain-weaker-pct.json` |
| `dmarc.syntax` | `dns/dmarc-syntax-alignment-scheme.json` |
| `spf.all-neutral` | `dns/spf-all-neutral.json` |
| `spf.all-pass` | `dns/spf-all-pass.json` |
| `spf.all-softfail` | `dns/spf-all-softfail.json` |
| `spf.dns-error` | `dns/spf-mx-hosts-and-dns-error.json` |
| `spf.include-loop` | `dns/spf-include-loop.json` |
| `spf.include-missing` | `dns/spf-missing-includes.json` |
| `spf.lookup-traversal-capped` | `dns/spf-traversal-cap.json` |
| `spf.macros-not-evaluated` | `dns/spf-ptr-redirect-macro.json` |
| `spf.missing` | `dns/spf-missing-record.json` |
| `spf.multiple-records` | `dns/spf-multiple-records.json` |
| `spf.no-all` | `dns/spf-syntax-and-no-all.json` |
| `spf.ptr-used` | `dns/spf-ptr-redirect-macro.json` |
| `spf.ranges-truncated` | `dns/spf-ranges-truncated.json` |
| `spf.record-large` | `dns/spf-traversal-cap.json` |
| `spf.redirect-ignored` | `dns/spf-ptr-redirect-macro.json` |
| `spf.syntax` | `dns/spf-syntax-and-no-all.json` |
| `spf.too-many-lookups` | `dns/spf-traversal-cap.json` |
| `spf.too-many-mx-hosts` | `dns/spf-mx-hosts-and-dns-error.json` |
| `spf.too-many-void-lookups` | `dns/spf-missing-includes.json` |
| `unsub.duplicate-header` | `headers/headers-duplicate-and-multiple-https.json` |
| `unsub.http-uri` | `headers/headers-http-uri.json` |
| `unsub.missing` | `headers/headers-missing.json` |
| `unsub.multiple-https` | `headers/headers-duplicate-and-multiple-https.json` |
| `unsub.no-dkim-signature` | `headers/headers-missing.json` |
| `unsub.no-https` | `headers/headers-http-uri.json` |
| `unsub.no-post-header` | `headers/headers-missing.json` |
| `unsub.not-signed` | `headers/headers-http-uri.json` |
| `unsub.post-value` | `headers/headers-bad-post-value.json` |
| `unsub.signature-not-verified` | `headers/headers-complete-one-click.json` |
| `unsub.syntax` | `headers/headers-syntax.json` |

Scenarios that hold no finding on purpose: `dns/dmarc-organizational-fallback.json`,
`dns/dkim-healthy-key.json` and `sms/sms-complete-charity.json`. They are the control cases, so a regression that
invents a finding fails.

## Tests

| Test | What it proves |
|---|---|
| `Fixtures_EachDns_MatchesExpectedJson` | Each domain fixture prints its expected JSON byte for byte |
| `Fixtures_EachHeaders_MatchesExpectedJson` | Each header fixture prints its expected JSON byte for byte |
| `Fixtures_EachSms_MatchesExpectedJson` | Each registration fixture prints its expected JSON byte for byte |
| `Fixtures_CoverEveryFindingCode` | Every code has a fixture, and no fixture expects an unknown code |
| `Fixtures_ReversedRecordOrder_SameOutput` | Reversing every record list never changes the report |
| `Fixtures_NeverCreateRealResolver` | No fixture builds the production resolver, so no socket opens |
| `Fixtures_AtLeastTwenty` | The set holds at least twenty scenarios |
| `Fixture_UnknownKey_Throws` | A fixture typo fails instead of passing as a default |

The reversed-order test needs the findings themselves to be order-independent, so the evidence of
`spf.multiple-records`, `dmarc.multiple-records` and the DKIM many-record `dkim.syntax` sorts the records it quotes.
