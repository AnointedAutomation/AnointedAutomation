# AnointedAutomation.AdGrantsCompliance

Jesus is King ✝️

An offline rules linter that keeps a nonprofit's Google Ad Grants account inside the program policy. It reads the CSV
exports a person downloads from Google Ads, builds an account snapshot and reports each problem with the policy page it
cites and the date that page was checked. No Google Ads API, no OAuth, no network, no changes to the account.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.AdGrantsCompliance`.

## Quick start

```csharp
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

ComplianceReport report = new ComplianceLinter(new ComplianceOptions()).Run(snapshot);
Console.Write(ComplianceReportWriter.ToText(report));
```

`report.Passed` is false when any finding is an error.

## Rules

| Rule id | Severity | What it checks | Policy page |
|---|---|---|---|
| `ctr.monthly-below-5` | Warning | The account CTR is at least 5 percent each month, from that month's own clicks and impressions; a month without impressions has no rate and is skipped | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `ctr.two-consecutive-months` | Error | No two calendar months in a row under 5 percent CTR, which can deactivate the grant | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `quality-score` | Error, unconfirmed | No keyword has a Quality Score of 1 or 2 (the threshold is an option) | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |
| `single-word-keyword` | Error | No single-word keyword, except the documented words, the organization's own brand terms and approved medical conditions | [Single keyword policy](https://support.google.com/nonprofits/answer/7587473) |
| `geo-targeting` | Error, and Warning for a broad target | Each campaign uses the presence setting and targets cities or a region | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `ad-groups-per-campaign` | Error | Each campaign holds at least 2 ad groups | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |
| `ads-per-ad-group` | Warning, unconfirmed | Each ad group holds at least 2 enabled ads (the rule can be switched off, and an ad group with an enabled responsive search ad can be exempt) | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |
| `sitelinks` | Error | The account holds at least 2 unique sitelink assets | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `conversion-tracking` | Error, and Warning for an empty month | Conversion tracking is on, the category is `Other`, and each month logs at least 1 conversion | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |

The account CTR is always the month's clicks divided by its impressions, never the average of the campaign rates, because
the policy measures the account. The floor is the constant `CtrMonthlyBelowFiveRule.MinimumCtr` (0.05), not an option,
because it is the published policy number. An account with at least one enabled campaign whose enabled campaigns are all
Smart campaigns is exempt: the monthly rule gives one `Info` finding instead of warnings, and the consecutive rule stays
quiet. Paused and removed campaigns serve no ads, so they do not change the kind of account.

### The documented single-word exceptions

`charity`, `charities`, `donate`, `donation`, `ngo`, `ngos`, `nonprofit`, `nonprofits`, `volunteer`, `volunteering`.
Add the organization's own brand terms and approved medical conditions with `ComplianceOptions.BrandTerms` and
`ComplianceOptions.ApprovedMedicalTerms`.

### Two rules are marked unconfirmed

Every finding carries its policy page URL and the verified date (`2026-12-09` for this release), and a rule the policy
pages do not fully state is marked `FindingConfidence.Unconfirmed`, appears in the text report as
`[unconfirmed wording]`, and is a warning so it never fails a gate on its own.

- **Two ads per ad group.** The compliance guide states the 2 ad groups per campaign minimum but not a 2 ads minimum; a
  Google FAQ and third-party summaries mention it, and a third-party summary says ad groups with an active responsive
  search ad were exempted after 2022. `ComplianceOptions.requireTwoAdsPerAdGroup` and
  `ComplianceOptions.exemptResponsiveSearchAdGroups` control it.
- **Quality Score threshold.** The guide's prose says Quality Score 1 and 2 are not permitted, while its automated-rule
  text says "above 3". The rule reports 1 and 2 by default; `ComplianceOptions.qualityScoreThreshold` changes the line.

Re-verify every page before a release and move `PolicySources.VerifiedOn`.

## Exports

One record is one line. Columns are found by name, case does not matter, and a missing column, a blank required value or
an unknown value is an `AdGrantsFormatException` naming the export and the 1-based line. Add the exports in this order,
because each one refers to the one before it.

| Export | Columns |
|---|---|
| `campaigns.csv` | `Campaign ID`, `Campaign`, `Status`; optional `Campaign type` |
| `ad-groups.csv` | `Campaign ID`, `Ad group ID`, `Ad group` |
| `ads.csv` | `Campaign ID`, `Ad group ID`, `Ad ID`, `Ad type`, `Ad status` |
| `keywords.csv` | `Campaign ID`, `Ad group ID`, `Keyword`, `Quality Score`; optional `Impressions` and `Clicks` |
| `locations.csv` | `Campaign ID`, `Location setting`, `Location`, `Location type` |
| `sitelinks.csv` | `Asset` (one row per sitelink asset) |
| `performance.csv` | `Month`, `Impressions`, `Clicks`, `Conversions`, `Conversion tracking`, `Conversion category` |

- `Status` on a campaign: `enabled`, `paused` or `removed`.
- `Campaign type`: `smart`, `search` or `other`; a blank cell or no column means the export does not say, and the
  Smart exemption then does not apply.
- `Ad type`: `text`, `responsive search`, `responsive display` or `other`.
- `Ad status`: `enabled`, `paused` or `removed`.
- `Quality Score`: 1 to 10, or `--` when the export has none (such a keyword is not reported).
- `Impressions` and `Clicks` on a keyword feed the CTR fix text only; a blank cell means the export does not say, and the
  fix then gives the policy guide's advice.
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
