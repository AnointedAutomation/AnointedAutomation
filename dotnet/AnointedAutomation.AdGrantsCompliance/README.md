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
| `geo-targeting` | Error, and Warning for a broad target | Each campaign uses the presence setting and targets cities or a region | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `structure.ad-groups-per-campaign` | Error | Each enabled campaign holds at least 2 enabled ad groups; a Smart or Performance Max campaign is not checked | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |
| `structure.ads-per-ad-group` | Warning, unconfirmed | Each enabled ad group holds at least 2 enabled ads (the rule can be switched off, and one enabled responsive search ad satisfies it by default) | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |
| `sitelinks` | Error | The account holds at least 2 unique sitelink assets | [Account management policy](https://support.google.com/nonprofits/answer/117827) |
| `conversion-tracking` | Error, and Warning for an empty month | Conversion tracking is on, the category is `Other`, and each month logs at least 1 conversion | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) |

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

`AnointedAutomation.AdGrantsCompliance.Reporting` adds three renderers that take the report and the rules that ran:

- `TextRenderer.Render(report, rules)` writes one plain line per finding, then the counts.
- `MarkdownRenderer.Render(report, rules)` writes a plain-language checklist, one section per rule in rule id order, with
  what the policy says (`AdGrantsRule.PolicySummary`), why it matters (`AdGrantsRule.WhyItMatters`), the findings, the
  source URL with the verified date, and a note when the rule is unconfirmed.
- `SarifRenderer.Render(report, rules)` writes a SARIF 2.1.0 log for code scanning.

`Baseline.Write(report)` writes the fingerprints of the error and warning findings, sorted ordinally.
`Baseline.Parse(json).Apply(report, out int suppressed)` removes the findings a baseline lists before you render, so a
monthly check reports only what is new.

## Scope

Compliance only. Budget, bid and keyword optimization, the Google Ads API, OAuth, uploads and changes to an account are
out of scope, and this kit is not legal advice or a guarantee of program status.

## The command line gate

`AnointedAutomation.AdGrantsCompliance.Cli` ships the `adgrants-lint` dotnet tool:

```
adgrants-lint <folder> [--format text|markdown|json|sarif] [--fail-on error|warning]
                      [--baseline file] [--write-baseline file] [--options file.json]
                      [--map Type=file]... [--help]
```

It reads the exports of the folder, writes the report to standard output, and exits 0 when the gate passes, 1 on findings
at or above `--fail-on`, and 2 for invalid arguments or an unreadable file. The folder holds `campaigns.csv` (Campaign),
`ad-groups.csv` (AdGroup), `ads.csv` (Ad), `keywords.csv` (Keyword), `sitelinks.csv` (SitelinkAsset), `conversions.csv`
(Conversion), `monthly.csv` (MonthlyAccountStats) and `locations.csv` (Location), matched without regard to case. `--map`
reads a report from another file name, and an absent report is not loaded.
