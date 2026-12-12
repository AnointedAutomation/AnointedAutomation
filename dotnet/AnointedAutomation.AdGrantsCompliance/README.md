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
| `account-ctr` | Warning, then Error on the second month in a row | The account CTR is at least 5 percent each month; two consecutive months below the line can deactivate the account | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `quality-score` | Error, unconfirmed | No keyword has a Quality Score of 1 or 2 (the threshold is an option) | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |
| `single-word-keyword` | Error | No single-word keyword, except the documented words, the organization's own brand terms and approved medical conditions | [Single keyword policy](https://support.google.com/nonprofits/answer/7587473) |
| `geo-targeting` | Error | Each enabled campaign uses the presence location setting | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `geo.missing` | Error | Each enabled campaign targets at least one location that is not excluded, and does not target `All countries and territories` | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `geo.broader-than-service-area` | Warning, and one Info finding when no service area is declared | Each targeted location of an enabled campaign is inside `ComplianceOptions.ServiceAreaLocations` | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `ad-groups-per-campaign` | Error | Each campaign holds at least 2 ad groups | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |
| `ads-per-ad-group` | Warning, unconfirmed | Each ad group holds at least 2 enabled ads (the rule can be switched off, and an ad group with an enabled responsive search ad can be exempt) | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |
| `sitelinks.minimum` | Error | The account, or each enabled campaign with `ComplianceOptions.SitelinksPerCampaign`, holds at least 2 unique enabled sitelink assets | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `conversion-tracking` | Error, and Warning for an empty month | Conversion tracking is on, the category is `Other`, and each month logs at least 1 conversion | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |

### Location targeting and the service area

`geo.missing` reads only the campaigns that are `enabled`, because a paused campaign serves no ads. A location the
locations export excludes is not a target, so it never satisfies the rule and it is never judged by the breadth rule.

`geo.broader-than-service-area` compares each target with `ComplianceOptions.ServiceAreaLocations`, without case and with
the ends trimmed. Without a declared service area the rule judges nothing: it gives one `Info` finding and the report
says so, because a service area is never guessed. Declare the places the organization serves to get the warnings.

### Sitelink assets

Two assets are one asset when their text and their final URL match, so two copies of one sitelink do not count twice.
Only `enabled` assets count. At account level every enabled asset counts, account level and campaign level together.
With `ComplianceOptions.SitelinksPerCampaign` each enabled campaign needs two, counting the account level assets for
every campaign.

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
| `campaigns.csv` | `Campaign ID`, `Campaign`, `Status` |
| `ad-groups.csv` | `Campaign ID`, `Ad group ID`, `Ad group` |
| `ads.csv` | `Campaign ID`, `Ad group ID`, `Ad ID`, `Ad type`, `Ad status` |
| `keywords.csv` | `Campaign ID`, `Ad group ID`, `Keyword`, `Quality Score` |
| `locations.csv` | `Campaign ID`, `Location setting`, `Location`, `Location type`, `Excluded` |
| `sitelinks.csv` | `Asset`, `Final URL`, `Status`; optional `Campaign` (one row per sitelink asset) |
| `performance.csv` | `Month`, `Impressions`, `Clicks`, `Conversions`, `Conversion tracking`, `Conversion category` |

- `Status` on a campaign: `enabled`, `paused` or `removed`.
- `Excluded` on a location: `true` or `false`.
- `Status` on a sitelink: `enabled`, `paused` or `removed`; `Final URL` starts with `http://` or `https://`.
- `Campaign` on a sitelink: the campaign name, or a blank cell for an account level asset.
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
