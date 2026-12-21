# AnointedAutomation.DonationReceipts
Jesus is King ✝️

Per-gift donation receipt rules and household de-duplication for .NET, with no runtime dependencies. The library decides
what an acknowledgment must say for IRS Publication 1771, keeps money in integer minor units, describes non-cash property
without valuing it, groups donors into households and writes one year-end statement per household. A receipt is data;
your template and your PDF engine turn it into the document a donor keeps.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.DonationReceipts`.

## What it covers

| Rule | Kind | IRS source |
|---|---|---|
| A written acknowledgment at 250.00 or more, and for every non-cash gift | Threshold | Publication 1771, Written acknowledgment |
| The exact "no goods or services" statement | Statement | Publication 1771, Written acknowledgment |
| Goods or services named with a good-faith value | Statement | Publication 1771, Written acknowledgment |
| Quid pro quo disclosure for a cash payment over 75.00 | Disclosure | Publication 1771, Quid pro quo contributions |
| The deductible part, payment less any goods or services | Calculation | Publication 1771; Publication 526 |
| Intangible religious benefits at a religious organization | Statement | Publication 1771, Written acknowledgment |
| A non-cash gift described by category and description, never valued | Record | Publication 526, Contributions of property |
| The date the acknowledgment is issued | Timing | Publication 1771, Written acknowledgment |
| One statement for a household, with every gift and its own statement | Grouping | Publication 1771, Written acknowledgment |
| A year-end statement carrying cash, deductible and non-cash totals | Statement | Publication 1771, Written acknowledgment |

The types behind those rules:

| Area | Types |
|---|---|
| Model | `Organization`, `PostalAddress`, `Donor`, `Gift`, `GiftKind`, `NonCashCategory`, `GiftBenefit` |
| Findings | `ReceiptFinding`, `ReceiptSeverity` |
| Rules | `IrsRules`, `AcknowledgmentPolicy`, `AcknowledgmentLevel`, `ReceiptPath`, `StatementTexts`, `QuidProQuo`, `QuidProQuoResult`, `InsubstantialPolicy` |
| Receipt | `ReceiptBuilder`, `ReceiptOptions`, `Receipt`, `InMemoryReceiptNumbering`, `MoneyFormat` |
| Households | `Household`, `HouseholdMember`, `HouseholdJoinReason`, `HouseholdOptions`, `HouseholdResolver`, `HouseholdResult` |
| Statements | `StatementBuilder`, `StatementOptions`, `StatementLine`, `MemberTotals`, `YearEndStatement` |
| Your own pieces | `IClock` / `FixedClock`, `IReceiptNumbering`, `IReceiptTemplate`, `IReceiptRenderer` / `RenderOptions` |

Every constructor throws `ArgumentException` with a message that names the field, so an invalid model cannot exist. Money
is always integer minor units (`long AmountMinor`, USD cents when the currency is USD), never a floating point number.
Dates are `DateOnly`. Unknown values are `null`, never `0`. A gift in a currency other than USD is refused, because the
IRS thresholds are US dollar amounts.

## Legal note

This library formats acknowledgments; it is not tax or legal advice, and it does not file anything. Check your own
wording, thresholds and records against the IRS guidance linked at the end of this page, and against your own counsel.

## Quick start

The runnable example is `dotnet/examples/AnointedAutomation.DonationReceipts.Example`. Run it from `dotnet/`:

```bash
dotnet run --project examples/AnointedAutomation.DonationReceipts.Example
```

It prints one receipt as HTML and one year-end statement as text. Every value is fictional. The four cases below are the
code it runs.

### A cash receipt

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;

PostalAddress address = new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
Organization organization = new Organization(
    "Example Community Fellowship", "00-0000000", address, false, "Alex Example", "Treasurer");
Donor pat = new Donor(
    "donor-1", "Pat Example", "Example", address, new List<string> { "pat@example.com" }, "household-1");
Donor sam = new Donor(
    "donor-2", "Sam Example", "Example", address, new List<string> { "sam@example.com" }, "household-1");
Gift cash = new Gift(
    "g-cash", pat.Id, new DateOnly(2026, 12, 1), (GiftKind.Cash, 25000L, "USD"),
    (null, NonCashCategory.None), "General fund", new List<GiftBenefit>());

ReceiptOptions options = new ReceiptOptions(
    StatementTexts.Pub1771,
    new FixedClock(new DateOnly(2027, 1, 15)),
    new InMemoryReceiptNumbering("R-", 1L),
    null);

Receipt receipt = ReceiptBuilder.Build(organization, pat, cash, options);
Console.WriteLine(receipt.Acknowledgment); // Required
Console.WriteLine(receipt.Statement);      // No goods or services were provided in exchange for this contribution.
```

### A quid pro quo receipt

A cash-type payment over 75.00 that came with goods or services carries the Publication 1771 disclosure and the
deductible split:

```csharp
Gift quidProQuo = new Gift(
    "g-quid-pro-quo", sam.Id, new DateOnly(2026, 6, 1), (GiftKind.Card, 10000L, "USD"),
    (null, NonCashCategory.None), "Spring benefit",
    new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) });

Receipt receipt = ReceiptBuilder.Build(organization, sam, quidProQuo, options);
Console.WriteLine(receipt.Statement);
// In exchange for this contribution, the organization provided A concert ticket with a good-faith estimated value of
// $40.00. The amount of the contribution deductible for federal income tax purposes is limited to the excess of
// $100.00 over the value of goods or services provided, $40.00.
Console.WriteLine(receipt.QuidProQuoResult.DeductibleMinor); // 6000
```

### A non-cash receipt

A non-cash gift has no amount and is never valued by the charity:

```csharp
Gift piano = new Gift(
    "g-non-cash", sam.Id, new DateOnly(2026, 9, 15), (GiftKind.NonCash, null, "USD"),
    ("A used upright piano", NonCashCategory.Property), null, new List<GiftBenefit>());

Receipt receipt = ReceiptBuilder.Build(organization, sam, piano, options);
Console.WriteLine(receipt.NonCashDescription); // Property: A used upright piano
// receipt.AmountMinor is null, and the JSON carries no dollar sign.
```

### A year-end statement

```csharp
using AnointedAutomation.DonationReceipts.Statements;

StatementOptions statementOptions = new StatementOptions(
    StatementTexts.Pub1771,
    new FixedClock(new DateOnly(2027, 1, 15)),
    new HouseholdOptions(false, false, false, new List<(string, string)>()),
    null);

IReadOnlyList<YearEndStatement> statements = StatementBuilder.Build(
    organization, new List<Donor> { pat, sam }, new List<Gift> { cash, quidProQuo, piano }, 2026, statementOptions);
Console.WriteLine(statements[0].ToJson());
```

## Households

`HouseholdResolver.Resolve(donors, options)` groups donors so a couple, a family or a shared email receives one
statement, while every member and its gifts stay identifiable. It is pure and deterministic: the same donors and options
produce the same households, members and findings in the same order, whatever order the input arrives in.

Grouping runs over donor ids sorted ordinally, in this order:

1. The same explicit `Donor.HouseholdId`.
2. The same email address, when `MergeBySharedEmail` is true (trimmed, case-insensitive; a plus tag is ignored only when
   `StripPlusTag` is true, so `a+x@example.com` matches `a@example.com`).
3. The same normalized postal address and the same family name, when `GroupByAddress` is true (each address field is
   trimmed, upper-cased and its runs of whitespace collapsed; a name alone never merges donors).

```csharp
HouseholdOptions householdOptions = new HouseholdOptions(
    groupByAddress: false,
    mergeBySharedEmail: true,
    stripPlusTag: false,
    doNotMerge: new List<(string, string)> { ("donor-1", "donor-2") });

HouseholdResult result = HouseholdResolver.Resolve(donors, householdOptions);
foreach (Household household in result.Households)
{
    // household.Id is the primary donor's explicit household id, or "hh-" and the primary donor id.
    foreach (HouseholdMember member in household.Members)
    {
        // member.Donor and member.Reason
    }
}
```

`household.shared-email` (Warning) reports a join by email, and `household.do-not-merge-honored` (Info) reports a pair
that stayed apart. A `DoNotMerge` pair is never joined, even when an email matches.

## Templates and PDF

`Receipt` and `YearEndStatement` carry data, never markup. `IReceiptTemplate` turns one receipt or one year-end
statement into HTML for the document and plain text for the email body:

```csharp
using AnointedAutomation.DonationReceipts.Abstractions;

public sealed class MyReceiptTemplate : IReceiptTemplate
{
    public string RenderHtml(Receipt receipt)
    {
        return "<h1>" + receipt.OrganizationName + "</h1><p>" + receipt.Statement + "</p>";
    }

    public string RenderText(Receipt receipt)
    {
        return receipt.ReceiptNumber + " " + receipt.DonorName + " " + receipt.Statement;
    }

    public string RenderHtml(YearEndStatement statement)
    {
        return "<h1>" + statement.OrganizationName + "</h1><p>Year-end giving statement for " + statement.Year + "</p>";
    }

    public string RenderText(YearEndStatement statement)
    {
        return statement.HouseholdId + " " + statement.Year + " " + statement.OrganizationName;
    }
}
```

### Stock template

The stock `HtmlReceiptTemplate` turns one `Receipt` or one `YearEndStatement` into a complete HTML document and the
plain text of an email body. Its header and footer come from `TemplateSections(header, footer)`, and both sections
support the tokens `{organizationName}`, `{organizationEin}`, `{signerName}`, `{signerTitle}` and `{issuedOn}`. The
signer values come from the `Organization` that built the receipt or statement, and a null signer renders as an empty
string only in the token. A token value that carries markup is HTML-encoded before it reaches the page, so a donor name
or organization name cannot inject HTML; an unknown token throws instead of rendering blank. `TemplateSections` rejects
a null header or footer. The pass-through `PassThroughHtmlRenderer` returns the rendered HTML as UTF-8 bytes with no
byte order mark, ready for a PDF engine wired through `IReceiptRenderer`.

The example's `ExampleReceiptTemplate` is a complete small template; copy it as a starting point. A template decides
wording and layout only, so it must print `Receipt.Statement` as it is: that sentence is what the IRS rules decided.
The npm kit ships ready-made `ReceiptTemplate` and `StatementTemplate` classes; the .NET package takes your
implementation.

## Wiring a PDF renderer

The package ships no PDF engine, so bring your own through `IReceiptRenderer`:

```csharp
using System;
using AnointedAutomation.DonationReceipts.Abstractions;

public sealed class PdfReceiptRenderer : IReceiptRenderer
{
    public byte[] Render(string html, RenderOptions options)
    {
        // Hand the HTML to your engine here (QuestPDF, a headless browser, a print service) and return the bytes.
        throw new NotSupportedException("Connect your PDF engine here.");
    }
}
```

Build the receipt, render it with your `IReceiptTemplate`, then pass the HTML to the renderer with the document title in
`RenderOptions`. Nothing in the library reads a file, the network or the clock while it renders.

## Determinism

The issue date comes from the `IClock` you pass, the receipt number from the `IReceiptNumbering` you pass, and nothing in
the output path reads the machine clock, a random value or the locale. The same inputs and clock produce byte-identical
JSON: camelCase names, two-space indentation, enums as camelCase strings, dates as `yyyy-MM-dd` and integer minor units.
The stored fixtures under `dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures` are built twice and compared byte
for byte by the test suite.

## Parity with the npm package

`@anointedautomation/anointed-donation-receipts` is a port, not a redesign: the same rules, field names, finding codes
and output bytes for the shared fixtures, so one charity can run the same rules from a .NET back office or a Node
service.

| Area | .NET | npm | Same result |
|---|---|---|---|
| Model | `Organization`, `Donor`, `Gift`, `GiftBenefit` | `Organization`, `Donor`, `Gift`, `GiftBenefit` | One object argument, the same validation messages as a `TypeError` |
| Enums | `GiftKind`, `NonCashCategory`, `ReceiptSeverity`, `AcknowledgmentLevel`, `ReceiptPath`, `HouseholdJoinReason` | The same six, as frozen value objects | JSON values are the camelCase of the .NET member |
| Money | `long AmountMinor`, `MoneyFormat.Usd` | Integer `Number` checked with `Number.isSafeInteger`, `MoneyFormat.usd` | `$1,234.56`, integer arithmetic only |
| Dates | `DateOnly` | A `YYYY-MM-DD` string checked against the real calendar | The same text |
| Thresholds | `IrsRules` | `IrsRules` | 25000 and 7500 minor units |
| Receipt | `ReceiptBuilder.Build` | `ReceiptBuilder.build` | The same path, level, statement, findings and JSON bytes |
| Quid pro quo | `QuidProQuo.Evaluate` | `QuidProQuo.evaluate` | The same split, disclosure and warning |
| Households | `HouseholdResolver.Resolve` | `HouseholdResolver.resolve` | The same households, members, reasons and findings |
| Statements | `StatementBuilder.Build` | `StatementBuilder.build` | The same lines, order and totals |
| Templates | `IReceiptTemplate` | `ReceiptTemplate`, `StatementTemplate` | The same stored HTML and text in the shared fixtures |
| Renderer | `IReceiptRenderer` | `PassThroughHtmlRenderer` | UTF-8 bytes with no byte order mark |

## Links

- [IRS Publication 1771, Charitable Contributions: Substantiation and Disclosure Requirements (PDF)](https://www.irs.gov/pub/irs-pdf/p1771.pdf)
- [IRS Publication 526, Charitable Contributions (PDF)](https://www.irs.gov/pub/irs-pdf/p526.pdf)
- [Charitable organizations: substantiation and disclosure requirements](https://www.irs.gov/charities-non-profits/charitable-organizations/charitable-organizations-substantiation-and-disclosure-requirements)

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue:
[https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
