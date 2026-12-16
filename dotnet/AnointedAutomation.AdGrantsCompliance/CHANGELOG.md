# Changelog: AnointedAutomation.AdGrantsCompliance

## 1.0.0

First release. An offline linter for the Google Ad Grants program policy: it reads the CSV exports a person downloads
from Google Ads, builds an account snapshot and reports each problem with the policy page it cites and the date that
page was checked. No API, no OAuth, no network, no changes to the account.

- Imports: `ReportSet` and `SnapshotBuilder` read the eight exports by column name through `ColumnMap`, with
  `ColumnOverrides` for a localized export. `AccountSnapshotBuilder` reads the earlier seven-file column set. A `--` or
  an empty cell is unknown data, never zero, and a file that cannot be read is an `AdGrantsCsvException` naming the
  report, the column and the row.
- Rules, each with a policy source and a confidence: `ctr.monthly-below-5` (a warning for a month under 5 percent),
  `ctr.two-consecutive-months` (an error for two calendar months in a row under it; an account of Smart campaigns only
  is exempt), `quality-score` (unconfirmed: 1 and 2 by default), `single-word-keyword` (the ten documented exceptions plus
  configured brand and medical terms, compared in one normalized form), `geo-targeting`,
  `structure.ad-groups-per-campaign`, `structure.ads-per-ad-group` (unconfirmed, warning), `sitelinks`,
  `conversion.none`, `conversion.zero-month` (the current month is a warning) and `conversion.non-qualifying`.
- Results: `ComplianceLinter` returns a `ComplianceReport` of `AdGrantsFinding` values, never an exception for a normal
  outcome. Every finding carries the rule id, the severity, the confidence, the policy URL and `verifiedOn`.
  `ComplianceReportWriter` writes text or JSON, with LF line endings and one trailing newline.
- Options: `ComplianceOptions` holds the Quality Score threshold, the sitelink minimum, the two ads
  switches, brand and medical terms, the account creation date, the clock (no default), the conversion to click ratio
  and the non-qualifying terms. A value outside its range is refused before a run starts.
- Policy dates: `PolicySources.VerifiedOn` is 2026-12-09 for the three cited pages, and the test suite fails when a
  citation is more than 180 days older than the release date.
- Fixtures: invented accounts under the test project (`compliant`, one per rule id, one boundary per rule id, and
  `messy-mixed`) with a rule coverage matrix in the README.
