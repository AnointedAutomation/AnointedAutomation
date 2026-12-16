# AnointedAutomation.GrantKit.Tests

Jesus is King ✝️

Tests for the offline grant kit. The project is xunit on net10.0 and runs without a network.

## Fixtures

`Fixtures/` holds invented data only. The EINs use the `12-34567xx` range, the addresses use `Example Street`, and the
organizations are named `Example Youth Mission` and `Example Small Church` (the shared two-program fixture uses
`Grace Table`).

- `bank/answers.json` is a schema-version 1 bank export. It holds an answer for each of the six tags
  (`mission`, `need`, `outcomes`, `sustainability`, `board`, `activities`), one answer with three versions, one retired
  answer and one answer of more than 250 words.
- `program-data/` holds the program data of the two organizations. `two-programs.json` is the shared fixture earlier
  tests read.
- `profiles/` holds the Candid-aligned profile of the two organizations.
- `templates/` holds the invented funder forms: `foundation-report.json`, `government-progress.json` (shared with the
  earlier renderer and mapper tests) and `faith-community-grant.yaml`.
- `golden/` holds the Markdown of every template and organization pair, reviewed once and committed, together with the
  renderer goldens from the earlier issues.

`EndToEndTests` loads the bank, loads the template (JSON or YAML), loads the profile and the program data, maps the
report and renders Markdown. `AnswerTrimmerTests` covers the trimmer, `DataPathTests`, `PathResolverTests` and
`TransformTests` cover the path grammar and transforms, `ReportMapperTests` covers the mapper, and `ReportTemplateTests`
and `YamlTemplateTests` cover the template model and loaders. `CoverageTests` keeps this table and the fixtures honest:
it fails when a finding code has no traited test or no row here, and when a fixture holds an email address or a phone
number.

## Finding coverage

| Finding code | Test(s) |
| --- | --- |
| path-not-found | ReportMapperTests.Map_OptionalMissingPath_PathNotFound; MapperTests.Map_OptionalPathMissing_ReportsPathNotFound |
| missing-required | ReportMapperTests.Map_MissingRequiredPath_FindingNamesFieldAndPath_RestRendered; ReportMapperTests.Map_RequiredTagWithoutAnswer_MissingRequired; MapperTests.Map_RequiredPathMissing_ReportsMissingRequired |
| type-mismatch | ReportMapperTests.Map_TypeMismatch_SumOnText_Finding; OrgProfileJsonTests.Load_WrongFieldType_ReportsTypeMismatch; MapperTests.Map_TransformOnText_ReportsTypeMismatch |
| over-limit | ReportMapperTests.Map_OverLimitBankAnswer_TrimmedAndRemovedListed; ReportMapperTests.Map_OverLimitDataText_NotTrimmed_Finding; MapperTests.Map_OverLimit_ReportsOverLimitWithCount |
| stale-answer | ReportMapperTests.Map_StaleAnswer_Finding; MapperTests.Map_StaleAnswer_ReportsStaleAnswer |
| ambiguous-bank-tag | ReportMapperTests.Map_AmbiguousTag_PicksLowestIdWithInfo |
| trim-impossible | AnswerTrimmerTests.Trim_Single300WordSentence_Limit250_FitsFalseWithFinding |
| profile-unknown-field | OrgProfileJsonTests.Load_UnknownField_KeptInExtra; OrgProfileTests.Load_UnknownField_InExtraWithInfoFinding |
| profile-invalid-ein | OrgProfileJsonTests.Load_InvalidEin_ReportsInvalidWithoutThrowing; OrgProfileTests.Load_BadEin_FindingNamesField |
| sensitive-excluded | OrgProfileTests.Map_DemographicsParentPath_ExcludedWithFinding; OrgProfileTests.Map_BareProfilePath_ExcludedWithFinding |

## Golden files

A golden file is output, not input: change a fixture, a template or the renderer only with a reviewed diff of every
golden file it touches. Two runs on the same inputs and the same clock must write the same bytes, and
`EndToEndTests.Pipeline_TwoRuns_ByteIdentical` proves it.
