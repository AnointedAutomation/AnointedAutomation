# AnointedAutomation.DonationReceipts
Jesus is King ✝️

IRS-compliant charitable giving receipts and year-end statements for .NET, with no runtime dependencies: the $250
written-acknowledgment rule, the exact IRS Publication 1771 "no goods or services" statement, the
intangible-religious-benefits statement, the goods-and-services statement with a good-faith value, the quid pro quo
deductible split over $75, typed compliance findings, non-cash acknowledgments that describe property without valuing
it, a deterministic household resolver, HTML and plain-text templates, an optional pluggable PDF renderer, and year-end
giving statements. The model is checked at construction; `ReceiptBuilder` returns a receipt as data and a template
renders it. The npm package `@anointedautomation/anointed-donation-receipts` writes the same JSON and is checked
against the same vectors.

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
| `YearEndLine` | `ReceiptNumber`, `GiftDate`, `AmountMinor`, `NonCashDescription`, `Statement` | One gift on a year-end statement; it repeats the receipt, it does not replace it. |
| `YearEndStatement` | `Year`, `OrganizationName`, `OrganizationEin`, `DonorId`, `DonorName`, `Lines`, `TotalCashMinor`, `NonCashGiftCount`, `Statement`, `Findings`, `ToJson()` | One donor's year as data, built by `YearEndStatementBuilder`. |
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
| `ReceiptOptions` | `Texts`, `Clock`, `Numbering`, `DonorFilingDeadline` | The texts, clock and numbering are required; a null deadline turns the timing finding off. |
| `ReceiptBuilder` | `Build(Organization, Donor, Gift, ReceiptOptions)` | Returns one `Receipt`. |
| `InMemoryReceiptNumbering` | `Next()` | Thread-safe prefix plus a zero-padded counter, for tests and one process run. |
| `MoneyFormat` | `Usd(long)` | `$1,234.56`, locale-free. |
| `IClock` / `FixedClock` | `Today()` | The only source of "today". |
| `IReceiptNumbering` | `Next()` | Assigns the receipt number; the kit never generates an id itself. |
| `IReceiptTemplate` | `RenderHtml`, `RenderText` (receipt overloads and year-end statement overloads) | Renders a receipt or a statement; the document carries no HTML. |
| `IReceiptRenderer` / `RenderOptions` | `Render` | Turns rendered HTML into document bytes, for the optional PDF. |
| `HtmlReceiptTemplate` | `HtmlReceiptTemplate(TemplateSections, string language)`, `RenderHtml`, `RenderText` | The stock layout; both forms print the same data in the same order. |
| `TemplateSections` / `TemplateSections.Default` | `Header`, `Footer` | The rewordable header and footer, with `{organizationName}`, `{organizationEin}`, `{signerName}`, `{signerTitle}` and `{issuedOn}` tokens. |
| `PassThroughHtmlRenderer` | `Render(string, RenderOptions)` | The reference renderer: the HTML as UTF-8 bytes, nothing added. |
| `ReceiptDocument` | `Html`, `Text`, `Render`, `Utf8` | Turns a receipt into a document: HTML, text, renderer bytes or UTF-8 bytes. |
| `YearEndStatementBuilder` | `Build(Organization, Donor, IReadOnlyList<Receipt>, int)` | Returns one `YearEndStatement`. |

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
| `statement.gift-outside-year` | `Info` | A receipt is dated outside the year of a statement; it is reported and left out of the total. |
| `statement.duplicate-receipt` | `Error` | The same receipt number appears twice in one statement. |

`receipt.org-ein-invalid` and `receipt.amount-mismatch` are not emitted: an invalid EIN is rejected by the
`Organization` constructor, so it is an argument error before a receipt exists, and one gift has one amount, so nothing
can mismatch. Findings are sorted by code, so the same input always produces the same order.

### Quid pro quo

A payment over $75 made partly as a gift and partly for goods or services carries the disclosure and the split: the
deductible part is the payment minus the good-faith value of what the donor received, never below zero. The $75 test
uses the full payment, not the deductible part, and exactly $75.00 needs no disclosure. The result is data, not prose:

```csharp
Gift ticketGift = new Gift(
    "gift-ticket",
    donor.Id,
    new DateOnly(2026, 12, 1),
    GiftKind.Cash,
    10000L,
    "USD",
    null,
    NonCashCategory.None,
    null,
    new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) });

Receipt receipt = ReceiptBuilder.Build(organization, donor, ticketGift, options);

// receipt.Path == ReceiptPath.QuidProQuo
// receipt.QuidProQuoResult.PaymentMinor == 10000
// receipt.QuidProQuoResult.BenefitValueMinor == 4000
// receipt.QuidProQuoResult.DeductibleMinor == 6000
// receipt.QuidProQuoResult.DeductibleText() == "$60.00"
// receipt.Statement == "In exchange for this contribution, the organization provided A concert ticket with a
//   good-faith estimated value of $40.00."
```

An insubstantial benefit (`IsInsubstantial = true`) is ignored by every rule and no finding is raised for it; the
token-item judgment stays the caller's explicit setting, never the library's guess.

### Templates and the optional renderer

`Receipt` carries no markup. `HtmlReceiptTemplate` prints a receipt or a year-end statement as a self-contained HTML
document and as plain text, both in the same order, with every value escaped; it names no script, stylesheet, font or
image, prints with `@media print`, and reads no clock, culture or random value, so the same document renders the same
bytes. The template takes the caller's `TemplateSections` and a language code such as `en` or `en-US`, so no document
is laid out by a default nobody chose. The header and footer are rewordable and may carry `{organizationName}`,
`{organizationEin}`, `{signerName}`, `{signerTitle}` and `{issuedOn}`; every value is escaped and an unknown token is an
`ArgumentException`. The body and the goods-or-services statement are fixed, because they carry the legal text. A caller
with its own layout implements `IReceiptTemplate` instead.

A PDF needs a renderer, because this package has no rendering dependency: implement `IReceiptRenderer` over the engine
you already use and pass it with `RenderOptions`. `ReceiptDocument` holds that seam:

```csharp
using AnointedAutomation.DonationReceipts.Rendering;
using AnointedAutomation.DonationReceipts.Templates;

HtmlReceiptTemplate template = new HtmlReceiptTemplate(TemplateSections.Default, "en");
string html = ReceiptDocument.Html(receipt, template);
string text = ReceiptDocument.Text(receipt, template);

// The reference renderer, for a caller that stores or emails the HTML without a PDF engine.
byte[] utf8 = new PassThroughHtmlRenderer().Render(html, new RenderOptions("Receipt " + receipt.ReceiptNumber));

// A PDF needs the caller's engine: implement IReceiptRenderer over it.
// byte[] pdf = ReceiptDocument.Render(receipt, template, myPdfRenderer, new RenderOptions("Receipt " + receipt.ReceiptNumber));
```

## Year-end statements

`YearEndStatementBuilder.Build(organization, donor, receipts, year)` sums one donor's cash gifts in one calendar year,
lists every gift in the year and the statement that gift carries, counts the non-cash gifts apart without valuing them,
and reports what staff should review. The lines are ordered by gift date and then receipt number, so the statement does
not depend on the order the receipts arrive in. A donor with no gift in the year is an `ArgumentException`: there is no
statement to build.

```csharp
using AnointedAutomation.DonationReceipts.Statements;

YearEndStatement statement = YearEndStatementBuilder.Build(organization, donor, receipts, 2026);

Console.WriteLine(statement.TotalCashMinor);  // 27500
Console.WriteLine(statement.NonCashGiftCount); // 0
foreach (YearEndLine line in statement.Lines)
{
    Console.WriteLine(line.GiftDate + " " + line.ReceiptNumber + " " + line.Statement);
}

Console.WriteLine(statement.Statement);
// "This statement lists the gifts Example Donor made to Example Charity during 2026. Each line states what, if
//  anything, was provided in exchange for that gift."
```

A statement repeats each gift's acknowledgment wording, so a donor has one document to file; it does not replace the
per-gift receipt. A gift in another year is reported as `statement.gift-outside-year` and left out of the total, and a
repeated receipt number is `statement.duplicate-receipt` with both lines kept, because hiding a line would hide a gift.

## Shared fixtures with the npm package

`dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures/` holds one folder per case: an `input.json` with the clock,
the numbering, the organization, the donors and the gifts, and the exact files the run must produce (`receipt.json`,
`receipt.html`, `receipt.txt`, `statements.json`, `statement-{householdId}.html` and `.txt`, or `households.json`). The
.NET tests and the npm tests both read that one set, so the two stacks cannot drift apart without a test failing on the
side that moved. `Fixtures/**` is marked `-text` in `.gitattributes`, so the expected bytes never change with a checkout,
and there is no regenerate script: an expected file changes only through a reviewed edit. `AnointedAutomation.DonationReceipts.Tests/README.md`
maps every IRS rule to the case that proves it.

`Snapshots/` holds the four committed template documents (a cash receipt, a quid pro quo receipt, a non-cash receipt and
a year-end statement, each as HTML and text) that `TemplateTests` compares byte for byte.

The runnable example lives in `dotnet/examples/AnointedAutomation.DonationReceipts.Example/`; it prints one
acknowledgment as HTML and one statement as text from fictional data only, and the quick start above is its code.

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

## Legal note

This library formats acknowledgments; it is not tax or legal advice. Check your own wording and thresholds against the
IRS guidance:

- [IRS Publication 1771, Charitable Contributions: Substantiation and Disclosure Requirements](https://www.irs.gov/publications/p1771)
- [IRS Publication 526, Charitable Contributions](https://www.irs.gov/publications/p526)
- [IRS Form 8283, Noncash Charitable Contributions](https://www.irs.gov/forms-pubs/about-form-8283)
