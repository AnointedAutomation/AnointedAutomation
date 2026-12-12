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
| `input.json` | The models the stack must build: `kind`, `clock`, `numbering`, `donorFilingDeadline`, `organization`, `donors`, `gifts` for a receipt, or `householdOptions` and `donors` for households. |
| `receipt.json` | The expected receipt JSON of a `receipt` case, compared byte for byte. |
| `households.txt` | The expected household listing of a `households` case, compared byte for byte. |

`households.txt` is one line per household, `id:primaryId|memberId=JoinReason` for every member in order, then one
line per finding, `[Severity] code: message (subjectId)`. An example:

```
hh-donor-a:donor-a|donor-a=Primary|donor-b=SharedEmail
[Warning] household.shared-email: Donors donor-a and donor-b share the email a@example.com; review the household. (hh-donor-a)
```

Money is integer minor units and dates are calendar dates in the file, so no case depends on a locale, a time zone or
the machine clock. `dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures/**` is marked `-text` in the root
`.gitattributes`, so git never changes a line end in an expected file.

There is no regenerate script. An expected file changes only through a reviewed edit, and an edit of one byte makes
`FixtureMatrixTests.MutatedExpected_Fails` fail, which shows the comparison is exact.

## Rule coverage

| Rule | Source | Fixture case(s) | Key value the case asserts |
|---|---|---|---|
| Written acknowledgment at $250: 250.00 and above needs one, below is recommended | IRS Publication 1771 | `amount-24999`, `amount-25000`, `amount-25001` | `recommended`, `required`, `required` |
| Written acknowledgment contents: organization name and EIN, donor name, gift date, amount, statement | IRS Publication 1771 | `amount-25000` | the whole `receipt.json` |
| Statement that no goods or services were provided | IRS Publication 1771 | `amount-25000`, `qpq-insubstantial-only` | `No goods or services were provided in exchange for this contribution.` |
| Goods or services statement with a good-faith value | IRS Publication 1771 | `qpq-100-with-40-ticket` | `$40.00` |
| Intangible religious benefits statement, religious organization only | IRS Publication 1771 | `religious-intangible` | `The only goods or services provided ... were intangible religious benefits.` |
| Quid pro quo routing when the donor received a substantial benefit | IRS Publication 1771 | `qpq-7499`, `qpq-7500`, `qpq-7501`, `qpq-100-with-40-ticket` | `path: quidProQuo` |
| A benefit value above the payment is stated as it is, never clamped | IRS Publication 1771 | `qpq-benefit-exceeds-payment` | `$150.00` on a `$100.00` gift |
| A non-cash gift is described by category and text, and never valued | IRS Publication 526 | `noncash-vehicle` | `Vehicle: 2012 sedan`, `amountMinor: null` |
| Donors that share an email are one household, with a warning to review | Household resolver | `household-shared-email` | one household, `household.shared-email` |
| Donors with the same normalized address and family name are one household | Household resolver | `household-address` | one household, no finding |
| A `doNotMerge` pair stays apart even when it shares an email | Household resolver | `household-do-not-merge` | two households, `household.do-not-merge-honored` |
| A gift given on 31 December is acknowledged on 1 January of the next year | Calendar | `year-boundary` | gift `2026-12-31`, issued `2027-01-01` |
| A gift given on a leap day keeps its date | Calendar | `leap-day` | `2028-02-29` |
| Names outside ASCII are escaped in JSON and never lost | Serialization | `unicode-names` | `Jos\u00E9 \u00D1\u00FA\u00F1ez \u674E\u96F7` |
| The same input always produces the same bytes | Determinism | every case, built twice and shuffled | `DeterminismTests` |

## Cases

`amount-24999` 249.99 cash with no benefit. `amount-25000` and `amount-25001` are the same gift at the threshold and
one cent above it. `qpq-7499`, `qpq-7500` and `qpq-7501` are payments of 74.99, 75.00 and 75.01 with a 40.00 concert
ticket, the three payments around the $75 disclosure threshold. `qpq-100-with-40-ticket` is a 100.00 payment with the
same ticket, so 60.00 is the deductible part. `qpq-benefit-exceeds-payment` gives a signed book worth 150.00 for a
100.00 payment. `qpq-insubstantial-only` gives a 2.00 bookmark marked insubstantial, so no disclosure is owed.
`religious-intangible` is a church gift whose only return was a religious ceremony with no fair market value.
`noncash-vehicle` is a donated 2012 sedan. `unicode-names` uses the donor name `José Ñúñez 李雷`. `leap-day` and
`year-boundary` hold the two calendar edge dates. `household-shared-email`, `household-address` and
`household-do-not-merge` cover the three grouping rules.

## Rules that wait for a later issue

These rules are named in the epic but the rules that fill them are not merged yet, so no expected file can store
them. They are listed here so the gap is visible rather than silent.

| Rule | Why there is no fixture yet |
|---|---|
| The $75 quid pro quo disclosure text and the deductible split | `QuidProQuoResult` is a placeholder and `Receipt.QuidProQuoResult` is null. The three `qpq-75*` cases already store the receipt the stack builds today, so the rule that lands changes exactly three expected files. |
| Benefit value above the payment, and the deductible part it produces | The split lands with `QuidProQuoResult`; `qpq-benefit-exceeds-payment` stores today's statement. |
| Year-end statements, including a 2,000 gift year | `YearEndStatement` is a placeholder. `DeterminismTests.TwoThousandGiftYear_IsIdenticalAndNumbered` builds the 2,000 gift year from a fixed loop and checks that two builds agree and the numbering runs from `R-000001` to `R-002000`, so the scale is covered without a 2,000 entry file. |

## Determinism

`DeterminismTests` builds every case twice and compares the bytes, then builds every case with its donors and gifts
shuffled by `new Random(42)` in test code only. `SourceGuardTests` fails if any source file of the package contains
`DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `Environment.TickCount`, `Guid.NewGuid` or `new Random`. No test
uses the network.
