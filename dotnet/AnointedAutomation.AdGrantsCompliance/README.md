# AnointedAutomation.AdGrantsCompliance

Jesus is King ✝️

An offline rules linter that keeps a nonprofit's Google Ad Grants account inside the program policy. It reads the CSV
exports a person downloads from Google Ads, builds an account snapshot and reports each problem with the policy page it
cites and the date that page was checked. No Google Ads API, no OAuth, no network, no changes to the account.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.AdGrantsCompliance`.

## Quick start

```csharp
using System;
using AnointedAutomation.AdGrantsCompliance;

AccountSnapshot snapshot = new AccountSnapshotBuilder()
    .AddCampaignsCsv(campaignsCsv)
    .AddAdGroupsCsv(adGroupsCsv)
    .AddAdsCsv(adsCsv)
    .AddKeywordsCsv(keywordsCsv)
    .AddLocationsCsv(locationsCsv)
    .AddSitelinksCsv(sitelinksCsv)
    .AddPerformanceCsv(performanceCsv)
    .Build();

ComplianceOptions options = new ComplianceOptions { clock = TimeProvider.System };
ComplianceReport report = new ComplianceLinter(options).Run(snapshot);
Console.Write(ComplianceReportWriter.ToText(report));
```

`report.Passed` is false when any finding is an error.

## Rules

| Rule id | Severity | What it checks | Policy page |
|---|---|---|---|
| `account-ctr` | Warning, then Error on the second month in a row | The account CTR is at least 5 percent each month; two consecutive months below the line can deactivate the account | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `quality-score` | Error, unconfirmed | No keyword has a Quality Score of 1 or 2 (the threshold is an option) | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |
| `single-word-keyword` | Error | No single-word keyword, except the documented words, the organization's own brand terms and approved medical conditions | [Single keyword policy](https://support.google.com/nonprofits/answer/7587473) |
| `geo-targeting` | Error, and Warning for a broad target | Each campaign uses the presence setting and targets cities or a region | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `structure.ad-groups-per-campaign` | Error | Each enabled campaign holds at least 2 enabled ad groups; a Smart or Performance Max campaign is not checked | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |
| `structure.ads-per-ad-group` | Warning, unconfirmed | Each enabled ad group holds at least 2 enabled ads (the rule can be switched off, and one enabled responsive search ad satisfies it by default) | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |
| `sitelinks` | Error | The account holds at least 2 unique sitelink assets | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `conversion.none` | Error, and Warning for an account created before 2018-01-01 | At least one enabled conversion action is counted in Conversions; an account with tracking off always fails | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `conversion.zero-month` | Error, and Warning for the current month | Every month records at least 1 conversion | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `conversion.non-qualifying` | Warning | A page view, visit, time-on-site or scroll action (matched by name or type) is filed in `Other` and kept out of Conversions, and conversions do not nearly equal clicks | [Account management policy](https://support.google.com/nonprofits/answer/117827) |

### The documented single-word exceptions

`charity`, `charities`, `donate`, `donation`, `ngo`, `ngos`, `nonprofit`, `nonprofits`, `volunteer`, `volunteering`.
Add the organization's own brand terms and approved medical conditions with `ComplianceOptions.BrandTerms` and
`ComplianceOptions.ApprovedMedicalTerms`.

### Conversions and the account creation date

`ComplianceOptions.accountCreated` is the date the account was created. The account management policy requires
conversion tracking for an account created on or after 2018-01-01, or for any account that uses conversion-based Smart
Bidding. This kit does not read the bidding strategy, so an account created before that date gets a warning with that
note instead of an error. When the date is not given the strictest rule applies, and the finding says so.

`ComplianceOptions.NonQualifyingConversionTerms` defaults to `NonQualifyingMetrics.Words` (`page view`, `pageview`,
`homepage`, `visit`, `time on site`, `time-on-site`, `scroll`), and `ComplianceOptions.conversionClickRatioWarning`
defaults to `0.9`. Each action is judged by its own name and type, so a qualifying action filed in `Purchase` passes.
`ComplianceOptions.clock` names the current month, so the same snapshot and the same clock give the same report; the
caller must supply it, because the options hold no default clock. A snapshot built by `SnapshotBuilder` carries the
conversion actions of the Conversion report; a snapshot built by `AccountSnapshotBuilder` names no action, and then the
`Conversion tracking` cell decides.

### Two rules are marked unconfirmed

Every finding carries its policy page URL and the verified date (`2026-12-09` for this release), and a rule the policy
pages do not fully state is marked `FindingConfidence.Unconfirmed`, appears in the text report as
`[unconfirmed wording]`, and is a warning so it never fails a gate on its own.

- **Two ads per ad group.** The compliance guide states the 2 ad groups per campaign minimum but not a 2 ads minimum; a
  Google FAQ and third-party summaries mention it, and a third-party summary says ad groups with an active responsive
  search ad were exempted after 2022. `ComplianceOptions.requireTwoAdsPerAdGroup` and
  `ComplianceOptions.treatRsaAsSatisfying` (default true) control it.
- **Ad group structure.** Both structure rules count only enabled campaigns, ad groups and ads, and both skip Smart and
  Performance Max campaigns, which have no ad groups the account builds.
- **Quality Score threshold.** The guide's prose says Quality Score 1 and 2 are not permitted, while its automated-rule
  text says "above 3". The rule reports 1 and 2 by default; `ComplianceOptions.qualityScoreThreshold` changes the line.

Re-verify every page before a release and move `PolicySources.VerifiedOn`.

## Exports

One record is one line. Columns are found by name, case does not matter, and a missing column, a blank required value or
an unknown value is an `AdGrantsFormatException` naming the export and the 1-based line. Add the exports in this order,
because each one refers to the one before it.

| Export | Columns |
|---|---|
| `campaigns.csv` | `Campaign ID`, `Campaign` |
| `ad-groups.csv` | `Campaign ID`, `Ad group ID`, `Ad group` |
| `ads.csv` | `Campaign ID`, `Ad group ID`, `Ad ID`, `Ad type`, `Ad status` |
| `keywords.csv` | `Campaign ID`, `Ad group ID`, `Keyword`, `Quality Score` |
| `locations.csv` | `Campaign ID`, `Location setting`, `Location`, `Location type` |
| `sitelinks.csv` | `Asset` (one row per sitelink asset) |
| `performance.csv` | `Month`, `Impressions`, `Clicks`, `Conversions`, `Conversion tracking`, `Conversion category` |

- `Ad type`: `text`, `responsive search`, `responsive display` or `other`.
- `Ad status`: `enabled`, `paused` or `removed`.
- `Quality Score`: 1 to 10, or `--` when the export has none (such a keyword is not reported).
- `Location setting`: `presence` or `presence or interest`.
- `Location type`: `worldwide`, `country`, `region` (or `state`, `province`), `city` (or `postal code`).
- `Month`: `yyyy-MM` or `yyyy-MM-dd`.
- `Conversion tracking`: `enabled` or `disabled`; `Conversion category`: `other` or `none`.
- Every campaign needs at least one location row, and every performance row needs the same conversion tracking and
  category.

## Report output

`ComplianceReportWriter.ToText(report)` writes a header, the counts, one line per finding with its source and a
`Policy sources` list. `ComplianceReportWriter.ToJson(report)` writes `passed`, `counts`, `findings` (each with
`ruleId`, `severity`, `confidence`, `message`, `subject`, `sourceUrl`, `verifiedOn`) and `policySources`. Both use LF line
endings and end with one newline.

## Scope

Compliance only. Budget, bid and keyword optimization, the Google Ads API, OAuth, uploads and changes to an account are
out of scope, and this kit is not legal advice or a guarantee of program status.

## The command line gate

`AnointedAutomation.AdGrantsCompliance.Cli` ships the `anointed-adgrants` dotnet tool:

```
anointed-adgrants --dir exports [--json] [--fail-on error|warning|none]
```

It reads the seven CSV files from the folder, writes the report to standard output, and exits 0 when the gate passes, 1
when it fails and 2 for invalid arguments. Files are named `campaigns.csv`, `ad-groups.csv`, `ads.csv`, `keywords.csv`,
`locations.csv`, `sitelinks.csv` and `performance.csv`.
