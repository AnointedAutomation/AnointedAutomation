# AnointedAutomation.DonationReceipts
Jesus is King ✝️

Per-gift receipt rules and household de-duplication for charitable gifts, with no runtime dependencies: the $250
written-acknowledgment rule, the exact IRS Publication 1771 "no goods or services" statement, the
intangible-religious-benefits statement, the goods-and-services statement with a good-faith value, typed compliance
findings, non-cash acknowledgments that describe property without valuing it, and a deterministic household resolver.
The model is checked at construction; `ReceiptBuilder` returns a receipt as data and `StatementBuilder` returns one
year-end statement per household. The $75 quid pro quo disclosure and the deductible split are computed in integer
minor units. HTML lands in a later issue of the epic.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.DonationReceipts`.

## Model

| Type | Members | Notes |
|---|---|---|
| `Organization` | `LegalName`, `Ein`, `Address`, `IsReligiousOrg`, `SignerName`, `SignerTitle` | `Ein` must match `NN-NNNNNNN`. |
| `PostalAddress` | `Line1`, `Line2`, `City`, `Region`, `PostalCode`, `CountryCode` | Free text, no geocoding. |
| `Donor` | `Id`, `DisplayName`, `FamilyName`, `Address`, `Emails`, `HouseholdId` | `Id` and `DisplayName` are required. |
| `GiftKind` | `None`, `Cash`, `Check`, `Card`, `Ach`, `NonCash` | Cash, Check, Card and Ach are the cash-type kinds. |
| `NonCashCategory` | `None`, `Vehicle`, `Securities`, `Property`, `Other` | Required for a non-cash gift. |
| `GiftBenefit` | `Description`, `FairMarketValueMinor`, `IsInsubstantial`, `IsIntangibleReligious` | What the donor received in return. |
| `Gift` | `Id`, `DonorId`, `Date`, `Kind`, `AmountMinor`, `Currency`, `Description`, `NonCashCategory`, `FundOrNote`, `Benefits` | A cash-type gift needs `AmountMinor`; a non-cash gift must not have one and needs `Description` and a category. |
| `ReceiptSeverity` | `None`, `Info`, `Warning`, `Error` | Same shape as `AnointedAutomation.SEO.SeoSeverity`. |
| `ReceiptFinding` | `Code`, `Severity`, `Message`, `SubjectId` | One machine-readable result. |
| `Receipt` | `ReceiptNumber`, `IssuedOn`, `OrganizationName`, `OrganizationEin`, `DonorId`, `DonorName`, `GiftId`, `GiftDate`, `AmountMinor`, `NonCashDescription`, `Acknowledgment`, `Path`, `Statement`, `QuidProQuoResult`, `Findings`, `ToJson()` | The acknowledgment as data; a non-cash receipt has a `NonCashDescription` and no amount. |
| `YearEndStatement` | `HouseholdId`, `Year`, `IssuedOn`, `OrganizationName`, `OrganizationEin`, `Members`, `Lines`, `CashTotalMinor`, `DeductibleTotalMinor`, `NonCashCount`, `ExcludedGiftCount`, `Findings`, `ToJson()` | One household's year as data; a non-cash gift has no dollar total. |
| `Household` | `Id`, `Primary`, `Members` | One statement recipient; `Primary` is the ordinal-smallest donor id. |
| `HouseholdMember` | `Donor`, `Reason` | Why the resolver joined the donor. |
| `HouseholdJoinReason` | `None`, `Primary`, `HouseholdId`, `SharedEmail`, `AddressAndFamilyName` | Reported per member. |
| `HouseholdOptions` | `GroupByAddress`, `MergeBySharedEmail`, `StripPlusTag`, `DoNotMerge` | Every setting is a required constructor argument. |
| `HouseholdResult` | `Households`, `Findings` | What `HouseholdResolver.Resolve` returns. |

Money is always integer minor units (`long AmountMinor`, USD cents when the currency is USD), never a floating point
number. Dates are `DateOnly`: a calendar date with no time zone. Unknown values are `null`, never `0`.

A constructor throws `ArgumentException` with a message that names the field, so an invalid model cannot exist:

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts;

PostalAddress address = new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
Donor donor = new Donor("donor-1", "Example Donor", "Donor", address, new List<string>(), null);
Gift gift = new Gift(
    "gift-1",
    donor.Id,
    new DateOnly(2026, 12, 1),
    GiftKind.Cash,
    12500L,
    "USD",
    null,
    NonCashCategory.None,
    "General fund",
    new List<GiftBenefit>());

Organization organization = new Organization("Example Charity", "12-3456789", address, false, "Example Signer", "Treasurer");
```

## Receipt rules

| Type | Members | Notes |
|---|---|---|
| `IrsRules` | `AcknowledgmentThresholdMinor` (25000), `QuidProQuoThresholdMinor` (7500) | The only place the thresholds appear. |
| `AcknowledgmentLevel` | `None`, `Recommended`, `Required` | `Required` at 250.00 or more, and for every non-cash gift. |
| `AcknowledgmentPolicy` | `For(Gift)` | Per gift, never per donor. |
| `ReceiptPath` | `None`, `Standard`, `QuidProQuo`, `NonCash` | Which rules produced the receipt. |
| `StatementTexts` / `StatementTexts.Pub1771` | `NoGoodsOrServices`, `IntangibleReligiousBenefits`, `GoodsOrServicesProvided`, `QuidProQuo` | One table, overridable per organization; no hidden default. |
| `QuidProQuo` | `Evaluate(Gift, StatementTexts, bool organizationIsReligious)` | The $75 disclosure and the deductible split. |
| `QuidProQuoResult` | `DisclosureRequired`, `PaymentMinor`, `BenefitValueMinor`, `DeductibleMinor`, `Statement`, `Findings` | Carried on `Receipt.QuidProQuoResult`; `Statement` is null when no disclosure is due. |
| `InsubstantialPolicy` | `IsInsubstantial(paymentMinor, benefitValueMinor)`, `LowCostArticleMaxMinor`, `MaxBenefitMinor`, `MaxPercentOfPaymentBasisPoints` | The caller passes the year's limits, because the IRS adjusts them every year. |
| `ReceiptOptions` | `Texts`, `Clock`, `Numbering`, `DonorFilingDeadline` | The texts, clock and numbering are required; a null deadline turns the timing finding off. |
| `ReceiptBuilder` | `Build(Organization, Donor, Gift, ReceiptOptions)` | Returns one `Receipt`. |
| `InMemoryReceiptNumbering` | `Next()` | Thread-safe prefix plus a zero-padded counter, for tests and one process run. |
| `MoneyFormat` | `Usd(long)` | `$1,234.56`, locale-free. |
| `IClock` / `FixedClock` | `Today()` | The only source of "today". |
| `IReceiptNumbering` | `Next()` | Assigns the receipt number; the kit never generates an id itself. |
| `IReceiptTemplate` | `RenderHtml`, `RenderText` | Renders a receipt; `Receipt` carries no HTML. |
| `IReceiptRenderer` / `RenderOptions` | `Render` | Turns rendered HTML into document bytes, for the optional PDF. |

```csharp
using System;
using AnointedAutomation.DonationReceipts;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;

ReceiptOptions options = new ReceiptOptions(
    StatementTexts.Pub1771,
    new FixedClock(new DateOnly(2027, 1, 15)),
    new InMemoryReceiptNumbering("R-", 1L),
    null);

Receipt receipt = ReceiptBuilder.Build(organization, donor, gift, options);

Console.WriteLine(receipt.Acknowledgment); // Recommended
Console.WriteLine(receipt.Statement);      // No goods or services were provided in exchange for this contribution.
Console.WriteLine(receipt.ToJson());
```

### What the rules encode

- **Acknowledgment level.** A gift of 250.00 or more needs a contemporaneous written acknowledgment, and exactly 250.00
  counts. A smaller cash gift is recommended but not required. Every non-cash gift is required, because the charity does
  not know how the donor will value the property, so it never assumes the gift is under the threshold. Acknowledgment is
  per gift; the library never combines gifts except through an explicit year-end statement.
- **No goods or services.** The default statement is exactly
  `No goods or services were provided in exchange for this contribution.`
- **Goods or services.** Whenever any substantial benefit was provided, the statement names the benefits and their
  summed good-faith value, including on a non-cash gift, which must never claim that nothing was provided. A cash-type
  gift with one routes to `ReceiptPath.QuidProQuo`; a non-cash gift keeps `ReceiptPath.NonCash` but still states the
  goods and services. A benefit that needs a value but has none is an `ArgumentException`, never an assumed price.
- **Quid pro quo disclosure.** A cash-type payment over 75.00 that came with a substantial benefit is a quid pro quo
  contribution, and exactly 75.00 is not over the threshold. The receipt then states the goods or services, a space,
  then the Publication 1771 disclosure, which names the payment, the good-faith value and the excess. The deductible
  part is `payment - benefit value`, never below zero, on every payment, because the donor subtracts the benefit even
  when no disclosure is due. A benefit worth more than the payment keeps the deduction at zero and adds the
  `qpq.benefit-exceeds-payment` Warning. Nothing in the rule is a constant the library picks: the insubstantial test is
  the caller's `InsubstantialPolicy` or the per-benefit `IsInsubstantial` flag.
- **Intangible religious benefits.** Only a religious organization, and only when every benefit is intangible and
  religious, gets the Publication 1771 intangible-religious-benefits statement. The same benefit at a non-religious
  organization is ordinary goods or services.
- **Non-cash gifts.** The receipt prints `{category}: {description}`, for example `Vehicle: 2012 sedan`, and never a
  value; there is no valuation field. The donor reports the value on IRS Form 8283.
- **Currency.** IRS thresholds are US dollar amounts, so a gift in any other currency is an `ArgumentException`.
- **Determinism.** The issue date comes from `IClock`, the number from `IReceiptNumbering`, and nothing in the output
  path reads the machine clock or a random value. The same inputs and clock produce byte-identical JSON.

### Findings

| Code | Severity | When |
|---|---|---|
| `receipt.missing-statement` | `Error` | The chosen statement text is empty or whitespace. |
| `receipt.timing` | `Warning` | The issue date is after `ReceiptOptions.DonorFilingDeadline`, when the caller sets it (off by default). |

`receipt.org-ein-invalid` and `receipt.amount-mismatch` are not emitted: an invalid EIN is rejected by the
`Organization` constructor, so it is an argument error before a receipt exists, and one gift has one amount, so nothing
can mismatch. Findings are sorted by code.

## Non-cash gifts

IRS Publication 526 puts the value of donated property on the donor: a charity describes the property but does not
appraise it. A non-cash `Gift` therefore must not have `AmountMinor` and must have a `Description` and a
`NonCashCategory` (a construction error otherwise). `ReceiptBuilder.Build` prints the description as
`"{category}: {description}"`, for example `Vehicle: 2012 sedan`, gives the receipt `AmountMinor = null`, and its JSON
output contains no dollar sign. The categories (`Vehicle`, `Securities`, `Property`, `Other`) only describe what kind
of property was given; this library never values it.

The donor reports the value on the form the IRS asks for:

- [IRS Form 8283, Noncash Charitable Contributions](https://www.irs.gov/forms-pubs/about-form-8283)
- [IRS Form 8283-V, Payment Voucher for Filing Fee](https://www.irs.gov/forms-pubs/about-form-8283-v) (vehicles, boats
  and airplanes over the threshold)

```csharp
Gift piano = new Gift(
    "gift-2",
    donor.Id,
    new DateOnly(2026, 11, 4),
    GiftKind.NonCash,
    null,
    "USD",
    "A used upright piano",
    NonCashCategory.Property,
    null,
    new List<GiftBenefit>());

ReceiptOptions options = new ReceiptOptions(
    StatementTexts.Pub1771,
    new FixedClock(new DateOnly(2027, 1, 15)),
    new InMemoryReceiptNumbering("R-", 1L),
    null);

Receipt receipt = ReceiptBuilder.Build(organization, donor, piano, options);
// receipt.NonCashDescription == "Property: A used upright piano"
// receipt.AmountMinor is null
```

## Households

`HouseholdResolver.Resolve(donors, options)` groups donors so a couple, a family or a shared email receives one
statement, while every member and its gifts stay identifiable. It is pure and deterministic: the same donors and
options produce the same households, members and findings in the same order, whatever order the input arrives in.

Grouping runs over donor ids sorted ordinally, in this order:

1. The same explicit `Donor.HouseholdId`.
2. The same email address, when `MergeBySharedEmail` is true (trimmed, case-insensitive; a plus tag in the local part
   is ignored only when `StripPlusTag` is true, so `a+x@example.com` matches `a@example.com`).
3. The same normalized postal address and the same family name, when `GroupByAddress` is true (each address field is
   trimmed, upper-cased and its runs of whitespace collapsed; a name alone never merges donors).

Every option is required, and both grouping switches are normally passed as `false` unless the organization wants
that match:

```csharp
HouseholdOptions options = new HouseholdOptions(
    groupByAddress: false,
    mergeBySharedEmail: true,
    stripPlusTag: false,
    doNotMerge: new List<(string, string)> { ("donor-1", "donor-2") });

HouseholdResult result = HouseholdResolver.Resolve(donors, options);
foreach (Household household in result.Households)
{
    // household.Id: the primary donor's explicit household id, or "hh-" and the primary donor id.
    // household.Primary: the ordinal-smallest donor id in the household.
    foreach (HouseholdMember member in household.Members)
    {
        // member.Donor, member.Reason
    }
}
```

`HouseholdResult.Findings` reports what staff should review:

| Code | Severity | Meaning |
|---|---|---|
| `household.shared-email` | Warning | Two donors were joined because they share an email; confirm they are one household. Subject is the household id. |
| `household.do-not-merge-honored` | Info | A join was skipped because the pair is listed in `DoNotMerge`. |

## Year-end statements

`StatementBuilder.Build(organization, donors, gifts, year, options)` returns one `YearEndStatement` per household, so a
couple or a family files one document. `HouseholdResolver` decides the households and the builder fills them. IRS
Publication 1771 allows one acknowledgment to cover several gifts when it states what each gift needs, and every line
carries that statement.

| Type | Members | Notes |
|---|---|---|
| `StatementBuilder` | `Build(Organization, IEnumerable<Donor>, IEnumerable<Gift>, int, StatementOptions)` | One statement per household, ordered by household id. |
| `StatementOptions` | `Texts`, `Clock`, `Households`, `DonorFilingDeadline` | Everything is required except the deadline. |
| `StatementLine` | `DonorId`, `GiftId`, `GiftDate`, `Kind`, `AmountMinor`, `NonCashDescription`, `DeductibleMinor`, `Acknowledgment`, `Statement` | One gift; `DeductibleMinor` is null for a non-cash gift. |
| `MemberTotals` | `DonorId`, `CashTotalMinor`, `DeductibleTotalMinor`, `NonCashCount` | One donor's part of the statement. |
| `YearEndStatement` | `HouseholdId`, `Year`, `IssuedOn`, `OrganizationName`, `OrganizationEin`, `Members`, `Lines`, `CashTotalMinor`, `DeductibleTotalMinor`, `NonCashCount`, `ExcludedGiftCount`, `Findings`, `ToJson()` | One household's year as data. |

What the builder encodes:

- **Year choice.** A gift belongs to the calendar year of its own date, so a gift given on 31 December stays in that
  year. Gifts outside the year are left out and counted in `ExcludedGiftCount`, never moved and never an error.
- **Order.** Lines are ordered by gift date, then gift id, and statements by household id, so the same inputs always
  print the same document.
- **Totals.** `CashTotalMinor` sums the cash-type payments, `DeductibleTotalMinor` sums each line's deductible part
  (the payment less any goods or services), and `NonCashCount` counts the non-cash gifts. A non-cash gift has no
  dollar total, because only the donor values the property.
- **One currency.** The gifts of one household must share one currency, and it must be US dollars. Anything else is an
  `ArgumentException` that names both currencies, or the gift whose currency is not USD.
- **Shared rules.** Each line reuses the acknowledgment rules of a receipt, so a gift is judged one way whether it is
  acknowledged alone or in a year-end statement.

| Code | Severity | When |
|---|---|---|
| `statement.gift-missing-statement` | `Error` | A line's goods-or-services statement is empty. |
| `statement.no-gifts` | `Info` | The household has no gifts in the year; the statement is still issued with no lines. |
| `statement.over-250-without-acknowledgment` | `Warning` | A required line is issued after `StatementOptions.DonorFilingDeadline`, when the caller sets it (off by default). |

### Statement JSON

The statement serializes with the same settings as a receipt: camelCase names, two-space indentation, enums as
camelCase strings, dates as `yyyy-MM-dd` and integer minor units.

```json
{
  "householdId": "hh-donor-1",
  "year": 2026,
  "issuedOn": "2027-01-15",
  "organizationName": "Example Charity",
  "organizationEin": "12-3456789",
  "members": [
    { "donorId": "donor-1", "cashTotalMinor": 70000, "deductibleTotalMinor": 66000, "nonCashCount": 1 }
  ],
  "lines": [
    {
      "donorId": "donor-1",
      "giftId": "g0002",
      "giftDate": "2026-03-01",
      "kind": "cash",
      "amountMinor": 10000,
      "nonCashDescription": null,
      "deductibleMinor": 6000,
      "acknowledgment": "recommended",
      "statement": "In exchange for this contribution, the organization provided A concert ticket with a good-faith estimated value of $40.00."
    }
  ],
  "cashTotalMinor": 70000,
  "deductibleTotalMinor": 66000,
  "nonCashCount": 1,
  "excludedGiftCount": 0,
  "findings": []
}
```

```csharp
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Rules;
using AnointedAutomation.DonationReceipts.Statements;

StatementOptions statementOptions = new StatementOptions(
    StatementTexts.Pub1771,
    new FixedClock(new DateOnly(2027, 1, 15)),
    new HouseholdOptions(false, false, false, new List<(string, string)>()),
    null);

IReadOnlyList<YearEndStatement> statements = StatementBuilder.Build(organization, donors, gifts, 2026, statementOptions);
Console.WriteLine(statements[0].ToJson());
```

## Parity with the npm package

The npm package `@anointedautomation/anointed-donation-receipts` is a port, not a redesign: the same rules, field
names, finding codes and output bytes for the shared fixtures in
`dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures/`, so one charity can run the same rules from a .NET back
office or a Node service.

| Area | .NET | npm | Same result |
|---|---|---|---|
| Model | `Organization`, `Donor`, `Gift`, `GiftBenefit` | `Organization`, `Donor`, `Gift`, `GiftBenefit` | One object argument, the same validation messages as a `TypeError` |
| Enums | `GiftKind`, `NonCashCategory`, `ReceiptSeverity`, `AcknowledgmentLevel`, `ReceiptPath`, `HouseholdJoinReason` | The same six, as frozen value objects | JSON values are the camelCase of the .NET member |
| Money | `AmountMinor` (`long`), `MoneyFormat.Usd` | `amountMinor` (integer `Number`), `MoneyFormat.usd` | `$1,234.56`, integer arithmetic only |
| Dates | `DateOnly` | A `YYYY-MM-DD` string checked against the real calendar | The same text |
| Thresholds | `IrsRules` | `IrsRules` | 25000 and 7500 minor units |
| Statement texts | `StatementTexts.Pub1771` (#830 adds `TokenReplacer`) | `StatementTexts.pub1771`, `TokenReplacer` | The same sentences and `{description}`, `{value}` and `{payment}` tokens |
| Receipt | `ReceiptBuilder.Build` | `ReceiptBuilder.build` | The same path, level, statement, findings and `toJson()` bytes |
| Quid pro quo | `QuidProQuo.Evaluate`, `QuidProQuoResult` | `QuidProQuo.evaluate`, `QuidProQuoResult` | The same split, disclosure and warning |
| Insubstantial test | `InsubstantialPolicy` | `InsubstantialPolicy` | The same integer test, with the caller's yearly limits |
| Households | `HouseholdResolver.Resolve` | `HouseholdResolver.resolve` | The same households, members, reasons and findings |
| Statements | `StatementBuilder.Build`, `YearEndStatement` | `StatementBuilder.build`, `YearEndStatement` | The same lines, order, totals and findings |
| Templates | `IReceiptTemplate` (the classes wait for #830) | `ReceiptTemplate`, `StatementTemplate`, `TemplateSections`, `PassThroughHtmlRenderer`, `htmlEncode` | The HTML and text stored in the shared fixtures, byte for byte |
| JSON | `ToJson()`, two spaces, enums as camelCase strings | `toJson()`, the same writer | The same bytes, including `\uXXXX` escaping |

The npm side already renders the stored `receipt.html`, `receipt.txt`, `statement-<householdId>.html` and `.txt`
files. Until #830 and #831 land, the .NET side compares the data files and the fixture matrix records those two
issues, so no stored byte is read by neither stack.

## Legal note

This library formats acknowledgments; it is not tax or legal advice. Check your own wording and thresholds against the
IRS guidance:

- [IRS Publication 1771, Charitable Contributions: Substantiation and Disclosure Requirements](https://www.irs.gov/publications/p1771)
- [IRS Publication 526, Charitable Contributions](https://www.irs.gov/publications/p526)
- [IRS Form 8283, Noncash Charitable Contributions](https://www.irs.gov/forms-pubs/about-form-8283)
