# AnointedAutomation.GrantKit.Tests

Jesus is King ✝️

Tests for the offline grant kit. The project is xunit on net10.0 and runs without a network.

## Fixtures

`Fixtures/` holds invented data only. The EINs use the `12-34567xx` range, the addresses use `Example Street`, and the
organizations are named `Example Youth Mission` and `Example Small Church`.

- `bank/answers.json` is a schema-version 1 bank export. It holds an answer for each of the six tags
  (`mission`, `need`, `outcomes`, `sustainability`, `board`, `activities`), one answer with three versions, one retired
  answer and one answer of more than 250 words.
- `program-data/` holds the program data of the two organizations.
- `profiles/` holds the Candid-aligned profile of the two organizations.
- `templates/` holds three invented funder forms: `foundation-report.json`, `government-progress.json` and
  `faith-community-grant.yaml`.
- `golden/` holds the Markdown of every template and organization pair, reviewed once and committed.

`EndToEndTests` imports the bank, loads the template (JSON or YAML), loads the profile and the program data, maps the
report and renders Markdown. `CoverageTests` keeps this table and the fixtures honest: it fails when a finding code has
no traited test or no row here, and when a fixture holds an email address or a phone number.

## Finding coverage

| Finding code | Test(s) |
| --- | --- |
| path-not-found | ReportMapperTests.Map_OptionalMissingPath_PathNotFound |
| missing-required | ReportMapperTests.Map_MissingRequiredPath_FindingNamesFieldAndPath_RestRendered; ReportMapperTests.Map_RequiredTagWithoutAnswer_MissingRequired |
| type-mismatch | ReportMapperTests.Map_TypeMismatch_SumOnText_Finding |
| over-limit | ReportMapperTests.Map_OverLimitBankAnswer_TrimmedAndRemovedListed; ReportMapperTests.Map_OverLimitDataText_NotTrimmed_Finding |
| stale-answer | ReportMapperTests.Map_StaleAnswer_Finding |
| ambiguous-bank-tag | ReportMapperTests.Map_AmbiguousTag_PicksLowestIdWithInfo |
| trim-impossible | AnswerTrimmerTests.Trim_SingleLongSentence_FitsFalseWithFinding |

## Golden files

A golden file is output, not input: change a fixture, a template or the renderer only with a reviewed diff of every
golden file it touches. Two runs on the same inputs and the same clock must write the same bytes, and
`EndToEndTests.Pipeline_TwoRuns_ByteIdentical` proves it.
