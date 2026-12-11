# AnointedAutomation.DonationReceipts
Jesus is King ✝️

Per-gift receipt rules for charitable gifts, with no runtime dependencies: the $250 written-acknowledgment rule, the
exact IRS Publication 1771 "no goods or services" statement, the intangible-religious-benefits statement, the
goods-and-services statement with a good-faith value, and typed compliance findings. `ReceiptBuilder` returns a receipt
as data; HTML, the deductible split, households and year-end statements land in later issues of the epic.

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
| `Receipt` | `ReceiptNumber`, `IssuedOn`, `OrganizationName`, `OrganizationEin`, `DonorId`, `DonorName`, `GiftId`, `GiftDate`, `AmountMinor`, `NonCashDescription`, `Acknowledgment`, `Path`, `Statement`, `QuidProQuoResult`, `Findings`, `ToJson()` | The acknowledgment as data. |
| `YearEndStatement` | none yet | Placeholder; its members land in a later issue of the epic. |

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
- **Intangible religious benefits.** Only a religious organization, and only when every benefit is intangible and
  religious, gets the Publication 1771 intangible-religious-benefits statement. The same benefit at a non-religious
  organization is ordinary goods or services.
- **Non-cash gifts.** The receipt describes the property and never values it; there is no valuation field.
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

## Legal note

This library formats acknowledgments; it is not tax or legal advice. Check your own wording and thresholds against the
IRS guidance:

- [IRS Publication 1771, Charitable Contributions: Substantiation and Disclosure Requirements](https://www.irs.gov/publications/p1771)
- [IRS Publication 526, Charitable Contributions](https://www.irs.gov/publications/p526)
