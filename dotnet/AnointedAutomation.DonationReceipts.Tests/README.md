# AnointedAutomation.DonationReceipts.Tests
Jesus is King ✝️

Tests for the donation receipt rules. This README also holds the coverage table for the shared fixtures of issue #833:
every IRS rule the epic names maps to at least one fixture case, so a reviewer can see what each expected byte proves.

Run them from `dotnet/` with
`dotnet test AnointedAutomation.DonationReceipts.Tests/AnointedAutomation.DonationReceipts.Tests.csproj --configuration Release`.

## Shared fixtures

`Fixtures/` holds one folder per case, copied next to the tests by the test project. The other stack reads the same
files by relative path, so one reviewed edit holds both stacks to the same bytes.

| File | Meaning |
|---|---|
| `input.json` | The models the stack must build: `kind`, `clock`, `numbering`, `donorFilingDeadline`, `organization`, `donors`, `gifts`, plus `year` and `householdOptions` for a `statement` case. |
| `receipt.json` | The expected receipt JSON of a `receipt` case, compared byte for byte. |
| `receipt.html` | The expected whole HTML document of a `receipt` case. |
| `receipt.txt` | The expected plain text of a `receipt` case, for the email body. |
| `statements.json` | The expected statement list of a `statement` case, one entry per household. |
| `statement-<householdId>.html` | The expected whole HTML document of one household's statement. |
| `statement-<householdId>.txt` | The expected plain text of one household's statement. |

Money is integer minor units and dates are calendar dates in the file, so no case depends on a locale, a time zone or
the machine clock. `dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures/**` is marked `-text` in the root
`.gitattributes`, so git never changes a line end in an expected file.

There is no regenerate script. An expected file changes only through a reviewed edit, and an edit of one byte makes
`FixtureMatrixTests.MutatedExpected_Fails` fail, which shows the comparison is exact.
`FixtureMatrixTests.Case_HasExactFileSet` fails if a case folder holds a file the loader does not know or misses one the
matrix names, so a stray fixture cannot be skipped. `FixtureMatrixTests.GitAttributes_KeepsFixturesExact` fails if the
`-text` rule above is removed.

## What this stack compares today

The .NET stack in this change compares every `receipt.json` it produces. The other expected files are reviewed and
stored now, and the comparison starts as soon as the issue that produces them lands, so the follow-up adds code and not
a new file format:

| Expected files | Cases | Compared when |
|---|---|---|
| `receipt.html`, `receipt.txt` | every `receipt` case | #830 renders them |
| `statements.json` | `statement-year-boundary`, `statement-leap-day`, `household-shared-email`, `household-address`, `household-do-not-merge`, `statement-2000-gifts` | #831 builds them |
| `statement-<householdId>.html`, `statement-<householdId>.txt` | the five stored `statement` cases | #830 renders them |

`FixtureMatrixTests.PendingOutputs_AreStored` proves every one of those files is present and not empty in the meantime,
and `FixtureMatrixTests.Readme_CoversEveryCase` fails if this table loses #830 or #831. No test claims to compare a
file the stack cannot produce.

`statement-2000-gifts` stores only `statements.json`: a 2,000 entry `input.json` would be noise, so `FixtureLoader`
builds its gifts from a fixed loop in test code (gift `g0001` to `g2000`, amount `1000 + i`, date `2026-01-01` plus
`(i - 1) % 365` days) and only the expected statement list is a fixture file. Its HTML and plain text would be 2,000
table rows, so those two outputs are covered by `statement-year-boundary` and `statement-leap-day` instead.
`DeterminismTests.StoredTwoThousandGiftStatements_AreComplete` checks the stored list itself: 2,000 gift lines,
`R-000001` to `R-002000` and `cashTotalMinor: 4001000`.

## Rule coverage

| Rule | Source | Fixture case(s) | Key value the case asserts |
|---|---|---|---|
| Written acknowledgment at $250: 250.00 and above needs one, below is recommended | IRS Publication 1771 | `amount-24999`, `amount-25000`, `amount-25001` | `recommended`, `required`, `required` |
| Written acknowledgment contents: organization name and EIN, donor name, gift date, amount, statement | IRS Publication 1771 | `amount-25000` | the whole `receipt.json`, `receipt.html` and `receipt.txt` |
| Statement that no goods or services were provided | IRS Publication 1771 | `amount-25000`, `qpq-insubstantial-only` | `No goods or services were provided in exchange for this contribution.` |
| Goods or services statement with a good-faith value | IRS Publication 1771 | `qpq-100-with-40-ticket` | `$40.00` |
| Intangible religious benefits statement, religious organization only | IRS Publication 1771 | `religious-intangible` | `The only goods or services provided ... were intangible religious benefits.` |
| Quid pro quo routing when the donor received a substantial benefit | IRS Publication 1771 | `qpq-100-with-40-ticket`, `qpq-benefit-exceeds-payment` | `path: quidProQuo` |
| A benefit value above the payment is stated as it is, never clamped | IRS Publication 1771 | `qpq-benefit-exceeds-payment` | `$150.00` on a `$100.00` gift, `deductibleMinor: 0` |
| The $75 quid pro quo disclosure, strictly over 75.00, with the deductible split | IRS Publication 1771 | `qpq-100-with-40-ticket`, `qpq-7499`, `qpq-7500`, `qpq-7501` | `disclosureRequired: true` with `deductibleMinor: 6000`; false at 74.99 and 75.00, true at 75.01 |
| An insubstantial benefit is neither disclosed nor subtracted | IRS Publication 1771 | `qpq-insubstantial-only` | `quidProQuoResult: null`, full deduction |
| A non-cash gift is described by category and text, and never valued | IRS Publication 526 | `noncash-vehicle`, `statement-leap-day` | `Vehicle: 2012 sedan`, `amountMinor: null`, `Property: A used upright piano` |
| Donors that share an email are one household | Household resolver | `household-shared-email` | one statement with two donor names and `cashTotalMinor: 35000` |
| Donors with the same normalized address and family name are one household | Household resolver | `household-address` | one statement with two donor names and `cashTotalMinor: 30000` |
| A `doNotMerge` pair stays apart even when it shares an email | Household resolver | `household-do-not-merge` | two statements, `hh-donor-a` and `hh-donor-b` |
| A gift given on 31 December is acknowledged on 1 January of the next year | Calendar | `statement-year-boundary` | gift `2025-12-31` absent, gift `2026-01-01` issued `2027-01-15` |
| A gift given on a leap day keeps its date | Calendar | `statement-leap-day` | `2028-02-29` |
| Names outside ASCII are escaped in JSON and never lost | Serialization | `unicode-names` | `Jos\u00E9 \u00D1\u00FA\u00F1ez \u674E\u96F7` in `receipt.json`, the same name in `receipt.html` and `receipt.txt` |
| A year-end statement holds every gift of the year per household, in date then id order, with each gift's own acknowledgment | IRS Publication 1771 | `statement-year-boundary`, `statement-leap-day` | one line `R-000001`, then two lines `R-000001` to `R-000002`, `cashTotalMinor`, `nonCashCount` |
| A gift outside the statement year is left out and counted, never moved into the year | IRS Publication 1771 | `Golden/statement-5-gifts.json`, `statement-year-boundary` | gift `2025-12-31` absent, `excludedGiftCount: 1` |
| A year of five gifts builds the reviewed statement document | IRS Publication 1771 | `Golden/statement-5-gifts.json` | `cashTotalMinor: 70000`, `deductibleTotalMinor: 66000` after the 40.00 ticket, `nonCashCount: 1` |
| One household of two donors gets one statement with a combined total | Household resolver | `StatementBuilderTests.Build_TwoDonorHousehold_OneStatementCombinedTotal` | one statement, two `Members`, `cashTotalMinor: 35000` |
| A household whose gifts mix currencies is an argument error naming both | IRS Publication 1771 | `StatementBuilderTests.Build_MixedCurrencies_Throws` | `mixes currencies EUR and USD` |
| A 2,000 gift year stays in sequence and matches its stored statement list | Determinism | `statement-2000-gifts` | `R-000001` to `R-002000`, `cashTotalMinor: 4001000` |
| The same input always produces the same bytes | Determinism | every case, built twice and shuffled | `DeterminismTests` |

## Cases

`amount-24999` 249.99 cash with no benefit. `amount-25000` and `amount-25001` are the same gift at the threshold and
one cent above it. `qpq-100-with-40-ticket` is a 100.00 payment with a 40.00 concert ticket, so 60.00 is the
deductible part and the statement carries the disclosure. `qpq-benefit-exceeds-payment` gives a signed book worth
150.00 for a 100.00 payment, so the deduction is zero and the receipt carries the `qpq.benefit-exceeds-payment`
Warning. `qpq-insubstantial-only` gives a 2.00 bookmark marked insubstantial, so no disclosure is owed.
`religious-intangible` is a church gift whose only return was a religious ceremony with no fair market value.
`noncash-vehicle` is a donated 2012 sedan. `unicode-names` uses the donor name `José Ñúñez 李雷`.

`household-shared-email`, `household-address` and `household-do-not-merge` are `statement` cases: each donor gives one
cash gift, so the expected `statements.json` shows one statement per household and the merge is proved by the statement
list, not by a separate listing format.

`statement-year-boundary` gives 300.00 on 2025-12-31 and 200.00 on 2026-01-01 for the year 2026, so the statement
holds one line, 200.00, and one `statement.gifts-outside-year` finding. `statement-leap-day` gives 500.00 on
2028-02-29 and a donated piano on 2028-03-01 for the year 2028, so the statement holds both lines, a 500.00 cash total
and one non-cash gift. `statement-2000-gifts` is the scale case, generated by a fixed loop.

`qpq-7499`, `qpq-7500` and `qpq-7501` are payments of 74.99, 75.00 and 75.01 with a 40.00 concert ticket, the three
payments around the $75 disclosure threshold. The first two carry the split without the disclosure sentence, because
75.00 is not over the threshold; 75.01 carries both sentences.

## Rules that wait for a later issue

The rules that are named in the epic but not merged yet are listed here so the gap is visible rather than silent.

| Rule | Why there is no fixture that proves it yet |
|---|---|
| The template output of a receipt or a statement | `receipt.html`, `receipt.txt` and the `statement-<householdId>.html` and `.txt` files are stored and reviewed, but #830 is the issue that renders them. |
| The stored statement list of the fixture cases | `StatementBuilder` builds a household's year (#831) and `Golden/statement-5-gifts.json` proves it, but the stored `statements.json` files keep the earlier field names, so the fixture harness still treats them as stored-only until a follow-up re-points them at the builder. `statement-2000-gifts` keeps its stored list complete meanwhile. |

## Determinism

`StatementBuilderTests` builds the same year twice and once with the gifts in reverse order, and compares the bytes, so
input order and repetition cannot change the document. `Golden/statement-5-gifts.json` is the reviewed copy of that
document: a changed byte fails `Build_FiveGifts_MatchesGolden`.

`DeterminismTests` builds every output this stack produces twice and compares the bytes, then builds every case with
its donors and gifts shuffled by `new Random(42)` in test code only. `SourceGuardTests` fails if any source file of the
package contains `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `Environment.TickCount`, `Guid.NewGuid` or
`new Random`. No test uses the network.
