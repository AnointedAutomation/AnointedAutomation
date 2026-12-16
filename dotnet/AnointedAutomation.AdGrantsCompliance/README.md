# AnointedAutomation.AdGrantsCompliance

Jesus is King ✝️

> **The policy pages change.** Every rule cites the page it comes from and the date that page was last checked
> (`2026-12-09` for this release). Re-verify the three pages before each release, as
> [Before each release](#before-each-release) says, and read the
> [open questions](#open-questions-in-the-policy-text) before you treat a finding as final.

An offline rules linter that keeps a nonprofit's Google Ad Grants account inside the program policy. It reads the CSV
exports a person downloads from Google Ads, builds an account snapshot and reports each problem with the policy page it
cites and the date that page was checked.

**Compliance only.** It does not optimize budgets, bids or keywords, it talks to no service, it changes no account, and
it is not legal advice or a guarantee of program status.

MIT licensed. Targets net10.0, with no runtime dependencies beyond the base class library. Installs with
`dotnet add package AnointedAutomation.AdGrantsCompliance`, and the `adgrants-lint` gate with
`dotnet tool install --global AnointedAutomation.AdGrantsCompliance.Cli`.

## Quick start

```csharp
using System;
using System.IO;
using AnointedAutomation.AdGrantsCompliance;
using AnointedAutomation.AdGrantsCompliance.Import;

ReportSet reports = new ReportSet();
string folder = "exports/ad-grants";
reports.Add(ReportType.Campaign, File.ReadAllText(Path.Combine(folder, "campaigns.csv")));
reports.Add(ReportType.AdGroup, File.ReadAllText(Path.Combine(folder, "ad-groups.csv")));
reports.Add(ReportType.Ad, File.ReadAllText(Path.Combine(folder, "ads.csv")));
reports.Add(ReportType.Keyword, File.ReadAllText(Path.Combine(folder, "keywords.csv")));
reports.Add(ReportType.Location, File.ReadAllText(Path.Combine(folder, "locations.csv")));
reports.Add(ReportType.SitelinkAsset, File.ReadAllText(Path.Combine(folder, "sitelinks.csv")));
reports.Add(ReportType.Conversion, File.ReadAllText(Path.Combine(folder, "conversions.csv")));
reports.Add(ReportType.MonthlyAccountStats, File.ReadAllText(Path.Combine(folder, "performance.csv")));

AccountSnapshot snapshot = SnapshotBuilder.FromReports(reports);

ComplianceOptions options = new ComplianceOptions
{
    accountCreated = new DateOnly(2020, 1, 1),
    clock = TimeProvider.System,
};

ComplianceReport report = new ComplianceLinter(options).Run(snapshot);
Console.Write(ComplianceReportWriter.ToText(report));
Console.Write(report.Passed); // false when any finding is an error
```

`ComplianceOptions.clock` has no default, because the current month decides whether an empty month is a warning or an
error. Supply it, or the linter refuses the run.

The same check from a shell, with the `adgrants-lint` dotnet tool:

```
dotnet tool install --global AnointedAutomation.AdGrantsCompliance.Cli
adgrants-lint exports/ad-grants --fail-on error --format markdown
```

The tool reads the exports of the folder, writes a text, Markdown, JSON or SARIF 2.1.0 report to standard output, and
exits 0 when the gate passes, 1 on findings at or above `--fail-on`, and 2 for invalid arguments or an unreadable export.
`--baseline` hides the findings a recorded baseline already lists, `--write-baseline` records one, `--options` reads
`ComplianceOptions` from a JSON file and `--map Type=file` reads a report from another file name. Its file names and
every option are in its
[README](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.AdGrantsCompliance.Cli/README.md);
the library path above uses the column map below.

## How to export each CSV from Google Ads

In Google Ads, open **Reports**, pick the report named below, add the listed columns, then **Download .csv**. The
importer finds the header row by the column names, so the title and totals rows a download adds are skipped. A `--` or
an empty cell is unknown data, never zero. Each column name below is the English header text; a localized export
supplies its own text through `ColumnOverrides`.

| File | Google Ads report | Columns |
|---|---|---|
| `campaigns.csv` | Campaigns | `Campaign`, `Campaign status`, `Campaign type` |
| `ad-groups.csv` | Ad groups | `Campaign`, `Ad group`, `Ad group status` |
| `ads.csv` | Ads | `Campaign`, `Ad group`, `Ad type`, `Ad status` |
| `keywords.csv` | Search keywords | `Campaign`, `Ad group`, `Keyword`, `Match type`, `Keyword status`, `Quality Score`, `Impr.`, `Clicks` |
| `locations.csv` | Locations | `Campaign`, `Location`, `Targeting` |
| `sitelinks.csv` | Assets, then Sitelinks | `Sitelink text`, `Final URL`, `Status`, and `Campaign` when the asset is not account level |
| `conversions.csv` | Conversions, then Conversion actions | `Conversion action`, `Category`, `Type`, `Status`, `Include in "Conversions"` |
| `performance.csv` | Campaigns, split by month | `Month`, `Impr.`, `Clicks`, `Conversions`, and `Campaign` for one row per campaign |

- `Campaign status`, `Ad group status`, `Keyword status`: `Enabled`, `Paused` or `Removed`.
- `Campaign type`: `Search`, `Smart`, `Display`, `Performance Max`, `Video`, `Shopping`, `Demand Gen` or `App`.
- `Ad type`: `Text`, `Responsive search ad`, `Responsive display ad` or any other text, which counts as `Other`.
- `Ad status`: `Enabled`, `Paused` or `Removed`.
- `Match type`: the export's match type, for example `Phrase`, `Exact` or `Broad`. A negative match type is skipped.
- `Quality Score`: 1 to 10, or `--` when the export has none.
- `Targeting`: `Targeted` or `Excluded`. Only a targeted location shows the ads.
- `Category`: the conversion action category, for example `Other`, `Purchase` or `Sign-up`.
- `Include in "Conversions"`: `Yes` or `No`.
- `Month`: `MMMM yyyy` (for example `November 2026`) or `yyyy-MM-dd`.

Every file is optional except `campaigns.csv`, because a snapshot needs one campaign. Leave a report out and its rule
goes quiet, so the report names the reports it read.

## Rules

Every finding carries the rule id, the severity, the policy page, the verification date and how well that page confirms
the rule. A rule the policy wording does not fully state is `Unconfirmed` and is a warning, so it never fails a gate on
its own.

| Rule id | Severity | Confidence | What it checks | Policy page | Verified |
|---|---|---|---|---|---|
| `ctr.monthly-below-5` | Warning | Confirmed | The account CTR is at least 5 percent each month, from that month's own clicks and impressions; a month without impressions has no rate and is skipped | [Account management policy](https://support.google.com/nonprofits/answer/117827) | 2026-12-09 |
| `ctr.two-consecutive-months` | Error | Confirmed | No two calendar months in a row under 5 percent CTR, which can deactivate the account | [Account management policy](https://support.google.com/nonprofits/answer/117827) | 2026-12-09 |
| `quality-score` | Error | **Unconfirmed** | No keyword has a Quality Score at or below the threshold (1 and 2 by default) | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) | 2026-12-09 |
| `single-word-keyword` | Error | Confirmed | No single-word keyword, except the ten documented words, the organization's own brand terms and approved medical conditions | [Single keyword policy](https://support.google.com/nonprofits/answer/7587473) | 2026-12-09 |
| `geo-targeting` | Error, and Warning for a broad target | Confirmed | Each campaign has a location target and uses the presence setting | [Account management policy](https://support.google.com/nonprofits/answer/117827) | 2026-12-09 |
| `geo.missing` | Error | Confirmed | Each enabled campaign targets specific locations and does not target every country | [Account management policy](https://support.google.com/nonprofits/answer/117827) | 2026-12-09 |
| `geo.broader-than-service-area` | Warning, and one Info finding when no service area is declared | Confirmed | Each targeted location of an enabled campaign is inside `ComplianceOptions.ServiceAreaLocations` | [Account management policy](https://support.google.com/nonprofits/answer/117827) | 2026-12-09 |
| `structure.ad-groups-per-campaign` | Error | Confirmed | Each enabled campaign holds at least 2 enabled ad groups; a Smart or Performance Max campaign is not checked | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) | 2026-12-09 |
| `structure.ads-per-ad-group` | Warning | **Unconfirmed** | Each enabled ad group holds at least 2 enabled ads, or one enabled responsive search ad | [Ad Grants policy compliance guide](https://support.google.com/nonprofits/answer/9314402) | 2026-12-09 |
| `sitelinks` | Error | Confirmed | The account holds at least 2 sitelink assets | [Account management policy](https://support.google.com/nonprofits/answer/117827) | 2026-12-09 |
| `sitelinks.minimum` | Error | Confirmed | The account, or each enabled campaign with `ComplianceOptions.SitelinksPerCampaign`, holds at least 2 unique enabled sitelink assets | [Account management policy](https://support.google.com/nonprofits/answer/117827) | 2026-12-09 |
| `conversion.none` | Error, and Warning for an account created before 2018-01-01 | Confirmed | At least one enabled conversion action is counted in Conversions | [Account management policy](https://support.google.com/nonprofits/answer/117827) | 2026-12-09 |
| `conversion.zero-month` | Error, and Warning for the current month | Confirmed | Every month records at least 1 conversion | [Account management policy](https://support.google.com/nonprofits/answer/117827) | 2026-12-09 |
| `conversion.non-qualifying` | Warning | Confirmed | A page view, visit, time-on-site or scroll action (matched by name or type) is filed in `Other` and kept out of Conversions, and conversions do not nearly equal clicks | [Account management policy](https://support.google.com/nonprofits/answer/117827) | 2026-12-09 |

The account CTR is always the month's clicks divided by its impressions, never the average of the campaign rates, because
the policy measures the account. The floor is the constant `CtrMonthlyBelowFiveRule.MinimumCtr` (0.05), not an option,
because it is the published policy number. An account with at least one enabled campaign whose enabled campaigns are all
Smart campaigns is exempt: the monthly rule gives one `Info` finding instead of warnings, and the consecutive rule stays
quiet. Paused and removed campaigns serve no ads, so they do not change the kind of account.

### The documented single-word exceptions

`charity`, `charities`, `donate`, `donation`, `ngo`, `ngos`, `nonprofit`, `nonprofits`, `volunteer`, `volunteering`.
The list lives in `SingleKeywordExceptions.Words`, and every comparison uses one normalized form, so `[Volunteer]` and
`+volunteer` are the word `volunteer`. Add the organization's own brand terms and approved medical conditions with
`ComplianceOptions.BrandTerms` and `ComplianceOptions.ApprovedMedicalTerms`.

### Conversions and the account creation date

`ComplianceOptions.accountCreated` is the date the account was created. The policy requires conversion tracking for an
account created on or after 2018-01-01, or for any account that uses conversion-based Smart Bidding. This kit does not
read the bidding strategy, so an account created before that date gets a warning with that note instead of an error.
When the date is not given the strictest rule applies, and an info finding says so.

## Rule coverage

The matrix below is read by `CoverageMatrixTests`: every rule id appears once, and every test it names exists.

| Rule id | Policy source | Verified | Confidence | Pass test | Fail test | Edge test |
|---|---|---|---|---|---|---|
| `ctr.monthly-below-5` | https://support.google.com/nonprofits/answer/117827 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-account-ctr)` | `Edge_ExpectedOutcome(edge-account-ctr)` |
| `ctr.two-consecutive-months` | https://support.google.com/nonprofits/answer/117827 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `TwoMonths_4_9_Then_4_8_GivesError` | `NonAdjacentMonths_NoError` |
| `quality-score` | https://support.google.com/nonprofits/answer/9314402 | 2026-12-09 | Unconfirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-quality-score)` | `Edge_ExpectedOutcome(edge-quality-score)` |
| `single-word-keyword` | https://support.google.com/nonprofits/answer/7587473 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-single-word-keyword)` | `Edge_ExpectedOutcome(edge-single-word-keyword)` |
| `geo-targeting` | https://support.google.com/nonprofits/answer/117827 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-geo-targeting)` | `Edge_ExpectedOutcome(edge-geo-targeting)` |
| `geo.missing` | https://support.google.com/nonprofits/answer/117827 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-geo.missing)` | `Edge_ExpectedOutcome(edge-geo.missing)` |
| `geo.broader-than-service-area` | https://support.google.com/nonprofits/answer/117827 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-geo.broader-than-service-area)` | `Edge_ExpectedOutcome(edge-geo.broader-than-service-area)` |
| `structure.ad-groups-per-campaign` | https://support.google.com/nonprofits/answer/9314402 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-structure-ad-groups-per-campaign)` | `Edge_ExpectedOutcome(edge-structure-ad-groups-per-campaign)` |
| `structure.ads-per-ad-group` | https://support.google.com/nonprofits/answer/9314402 | 2026-12-09 | Unconfirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-structure-ads-per-ad-group)` | `Edge_ExpectedOutcome(edge-structure-ads-per-ad-group)` |
| `sitelinks` | https://support.google.com/nonprofits/answer/117827 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-sitelinks)` | `Edge_ExpectedOutcome(edge-sitelinks)` |
| `sitelinks.minimum` | https://support.google.com/nonprofits/answer/117827 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-sitelinks.minimum)` | `Edge_ExpectedOutcome(edge-sitelinks.minimum)` |
| `conversion.none` | https://support.google.com/nonprofits/answer/117827 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-conversion-none)` | `Edge_ExpectedOutcome(edge-conversion-none)` |
| `conversion.zero-month` | https://support.google.com/nonprofits/answer/117827 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-conversion-zero-month)` | `Edge_ExpectedOutcome(edge-conversion-zero-month)` |
| `conversion.non-qualifying` | https://support.google.com/nonprofits/answer/117827 | 2026-12-09 | Confirmed | `Compliant_NoWarningsOrErrors` | `Fail_OnlyThatRuleFails(fail-conversion-non-qualifying)` | `Edge_ExpectedOutcome(edge-conversion-non-qualifying)` |

The accounts behind the tests are invented CSV folders under
`dotnet/AnointedAutomation.AdGrantsCompliance.Tests/Fixtures/Accounts`: `compliant`, one `fail-<rule id>` per rule,
one `edge-<rule id>` per rule, and `messy-mixed`, which breaks several rules at once.

## Options

`ComplianceOptions` holds the settings of one run. A value outside its range is refused when the linter is created, and
no option has a hidden fallback.

| Option | Default | What it does |
|---|---|---|
| `qualityScoreThreshold` | `2` | The highest Quality Score the rule reports, 1 to 10. |
| `minimumSitelinks` | `2` | The least number of sitelink assets, not negative. |
| `SitelinksPerCampaign` | `false` | Judge each enabled campaign on its own sitelink assets plus the account level ones. |
| `ServiceAreaLocations` | empty | The places the organization serves, compared without case and with the ends trimmed; empty gives one Info skip. |
| `requireTwoAdsPerAdGroup` | `true` | Report an enabled ad group with fewer than two enabled ads. |
| `treatRsaAsSatisfying` | `true` | Treat one enabled responsive search ad as satisfying the two ads rule. |
| `BrandTerms` | empty | The organization's own brand terms, allowed as single-word keywords. |
| `ApprovedMedicalTerms` | empty | Approved medical condition terms, allowed as single-word keywords. |
| `accountCreated` | `null` | The date the account was created, or null when unknown (strictest conversion rule, with an info note). |
| `clock` | `null` | The clock that names the current month. Required. |
| `conversionClickRatioWarning` | `0.9` | The conversions to clicks ratio at or above which a month warns, 0 to 1. |
| `NonQualifyingConversionTerms` | `NonQualifyingMetrics.Words` | The words that mark a conversion action as a non-qualifying metric. |

## Open questions in the policy text

These are the places where the cited pages do not settle the rule. The kit follows the reading below, marks the rule
`Unconfirmed` where the wording is second-hand, and says so in the finding.

- **Quality Score 1 and 2 versus above 3 (`quality-score`).** The compliance guide's prose says Quality Score 1 and 2
  are not permitted, while its automated-rule text says "above 3". The rule reports 1 and 2 by default;
  `ComplianceOptions.qualityScoreThreshold` moves the line.
- **Two ads per ad group (`structure.ads-per-ad-group`).** The compliance guide states the 2 ad groups per campaign
  minimum but not a 2 ads minimum; a Google FAQ and third-party summaries mention it, and a third-party summary says ad
  groups with an active responsive search ad were exempted after 2022. The rule is a warning,
  `ComplianceOptions.requireTwoAdsPerAdGroup` switches it off, and `treatRsaAsSatisfying` (default true) accepts one
  responsive search ad.
- **Sitelinks per account or per campaign (`sitelinks`).** The account management policy asks for sitelinks without
  saying whether the count is per account or per campaign. The kit counts every sitelink asset row of the export, which
  covers both readings; `ComplianceOptions.minimumSitelinks` changes the number.

## Policy sources

The kit cites these three pages, and each finding carries the URL and the date:

- Ad Grants policy compliance guide, https://support.google.com/nonprofits/answer/9314402
- Account management policy, https://support.google.com/nonprofits/answer/117827
- Single keyword policy, https://support.google.com/nonprofits/answer/7587473

All three were verified on `2026-12-09` (`PolicySources.VerifiedOn`).

## Before each release

1. Open the three pages listed above and read the rules they state.
2. Change any rule, message or default the pages have moved.
3. Move `PolicySources.VerifiedOn` to the day of the re-check.
4. Move the fixed clock date in `PolicyFreshnessTests.VerifiedOn_Within180Days` to the release date.
5. Run `dotnet test dotnet/AnointedAutomation.AdGrantsCompliance.Tests`. A citation more than 180 days old fails
   `PolicyFreshnessTests`, so a release cannot ship on a page nobody re-read.

## Report output

`ComplianceReportWriter.ToText(report)` writes a header, the counts, one line per finding with its source and a
`Policy sources` list. `ComplianceReportWriter.ToJson(report)` writes `passed`, `counts`, `findings` (each with
`ruleId`, `severity`, `confidence`, `message`, `subject`, `sourceUrl`, `verifiedOn`) and `policySources`. Both use LF
line endings and end with one newline, so the same account and the same clock give the same bytes.

`AnointedAutomation.AdGrantsCompliance.Reporting` adds three renderers that take the report and the rules that ran:

- `TextRenderer.Render(report, rules)` writes one plain line per finding, then the counts.
- `MarkdownRenderer.Render(report, rules)` writes a plain-language checklist, one section per rule in rule id order, with
  what the policy says (`AdGrantsRule.PolicySummary`), why it matters (`AdGrantsRule.WhyItMatters`), the findings, the
  source URL with the verified date, and a note when the rule is unconfirmed.
- `SarifRenderer.Render(report, rules)` writes a SARIF 2.1.0 log for code scanning.

`Baseline.Write(report)` writes the fingerprints of the error and warning findings, sorted ordinally.
`Baseline.Parse(json).Apply(report, out int suppressed)` removes the findings a baseline lists before you render, so a
monthly check reports only what is new.

## Scope and limits

- Compliance only: no budget, bid or keyword advice, no Google Ads API, no OAuth, no uploads, no changes to an account.
- No network: every check reads the CSV files you give it and the clock you supply.
- Not legal advice, and not a guarantee of program status. Google can change the policy at any time; the verified date
  tells you how current the reading is.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
