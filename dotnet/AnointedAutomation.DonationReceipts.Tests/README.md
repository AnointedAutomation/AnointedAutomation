# AnointedAutomation.DonationReceipts tests
Jesus is King ✝️

The tests of `AnointedAutomation.DonationReceipts` run against one shared fixture set that the npm package
`@anointedautomation/anointed-donation-receipts` reads too, so a change that makes the two stacks disagree fails on the
side that moved.

## Where the fixtures live

Every case is one folder under `Fixtures/`:

```text
Fixtures/<case-name>/input.json        the clock, the numbering, the organization, the donors and the gifts
Fixtures/<case-name>/receipt.json      a receipt case: the exact JSON
Fixtures/<case-name>/receipt.html      a receipt case: the exact HTML
Fixtures/<case-name>/receipt.txt       a receipt case: the exact text
Fixtures/<case-name>/statements.json   a statement case: every statement, as an array
Fixtures/<case-name>/statement-<householdId>.html  a statement case: the exact HTML
Fixtures/<case-name>/statement-<householdId>.txt   a statement case: the exact text
Fixtures/<case-name>/households.json   a household case: the resolved households and findings
```

`input.json` carries `kind` (`receipt`, `statement` or `household`), `clock`, `numbering`, `organization`, `address`,
`donors` and `gifts`, plus `year` for a statement case and `householdOptions` when a case turns a merge rule on. Gifts
are numbered by gift id, so the order the caller hands them over never changes a receipt number.

`Fixtures/**` is marked `-text` in the root `.gitattributes`, so the expected files keep the line endings they were
reviewed with. There is no regenerate script: an expected file changes only through a reviewed edit.

`statement-2000-gifts` stores only its `statements.json`. Its input is a fixed loop in `GeneratedInput.cs` (gift `g0001`
to `g2000`, amount `1000 + i`), so a whole giving year is proved without committing a 2,000-entry file.

Snapshots of the stock template live in `Snapshots/` and are compared byte for byte by `TemplateTests`.

## Every case

| Case | Kind | What it proves |
|---|---|---|
| `amount-24999` | receipt | 249.99 is below the acknowledgment threshold, so the level is Recommended. |
| `amount-25000` | receipt | Exactly 250.00 is Required, because the rule is "250 or more". |
| `amount-25001` | receipt | 250.01 is Required. |
| `qpq-7499` | receipt | A payment of 74.99 needs no quid pro quo disclosure. |
| `qpq-7500` | receipt | A payment of exactly 75.00 needs no disclosure. |
| `qpq-7501` | receipt | One cent over 75.00 needs the disclosure and the deductible split. |
| `qpq-100-with-40-ticket` | receipt | A 100.00 payment with a 40.00 ticket leaves 60.00 deductible and prints both statements. |
| `qpq-benefit-exceeds-payment` | receipt | A benefit worth more than the payment leaves nothing deductible, never a negative amount. |
| `qpq-insubstantial-only` | receipt | An insubstantial benefit is ignored, so the gift stays on the standard path. |
| `religious-intangible` | receipt | Only a religious organization with only intangible religious benefits gets that statement. |
| `noncash-vehicle` | receipt | A non-cash gift is described (`Vehicle: 2012 sedan`) and never valued; no dollar sign appears. |
| `household-shared-email` | household | Two donors that share an email are one household, with the shared-email finding. |
| `household-address` | household | The same normalized address and family name merge; a name alone never does. |
| `household-do-not-merge` | household | A `doNotMerge` pair stays apart and the skipped join is reported. |
| `statement-year-boundary` | statement | 2025-12-31 is left out of the 2026 statement, reported, and not counted. |
| `statement-leap-day` | statement | 2024-02-29 belongs to 2024. |
| `statement-five-gifts` | statement | Five gifts, one non-cash and one quid pro quo, give the expected lines, totals and statements. |
| `statement-2000-gifts` | statement | A 2,000-gift year produces one statement with 2,000 lines. |
| `unicode-names` | receipt | A donor named `José Ñúñez 李雷` is encoded in the HTML exactly as `.NET` and Node agree. |

## Rule to fixture map

| Rule | Source | Fixture case(s) |
|---|---|---|
| Acknowledgment required at 250.00 or more | IRS Publication 1771, "Written acknowledgment" | `amount-25000`, `amount-25001` |
| Acknowledgment not required under 250.00 | IRS Publication 1771, "Written acknowledgment" | `amount-24999` |
| The acknowledgment states whether goods or services were provided | IRS Publication 1771, "Written acknowledgment" | `amount-25000`, `amount-24999`, `statement-five-gifts` |
| Goods or services are described with a good-faith value | IRS Publication 1771, "Written acknowledgment" | `qpq-100-with-40-ticket`, `statement-five-gifts` |
| Intangible religious benefits need their own statement | IRS Publication 1771, "Written acknowledgment" | `religious-intangible` |
| Quid pro quo disclosure over 75.00 | IRS Publication 1771, "Quid pro quo contributions" | `qpq-7501`, `qpq-100-with-40-ticket` |
| No disclosure at 75.00 or less | IRS Publication 1771, "Quid pro quo contributions" | `qpq-7500`, `qpq-7499` |
| The deductible part is the payment minus the benefit value, never below zero | IRS Publication 1771, "Quid pro quo contributions" | `qpq-100-with-40-ticket`, `qpq-benefit-exceeds-payment` |
| An insubstantial benefit is not goods or services | IRS Publication 1771, "Written acknowledgment" | `qpq-insubstantial-only` |
| Non-cash gifts are described, never valued | IRS Publication 526, "Noncash Contributions" | `noncash-vehicle`, `statement-five-gifts` |
| Households merge by explicit id, shared email, then address and family name | This kit's household rules | `household-shared-email`, `household-address` |
| A `doNotMerge` pair is never merged | This kit's household rules | `household-do-not-merge` |
| A statement covers one calendar year | IRS Publication 1771; this kit's statement rules | `statement-year-boundary`, `statement-leap-day` |
| A statement repeats each gift's acknowledgment wording | IRS Publication 1771, "Written acknowledgment" | `statement-five-gifts`, `statement-2000-gifts` |
| The same input always produces the same bytes | This kit's determinism rule | every case, through `DeterminismTests` |

## What the tests prove

`FixtureMatrixTests` runs every case and compares each committed file with the produced text, ordinally, and fails when
one expected byte is changed. `DeterminismTests` builds every case twice and again from reversed donor and gift order.
`TemplateTests` compares the four template snapshots byte for byte and checks that a markup-laden donor name and token
value are encoded and that no document points at anything outside itself.
