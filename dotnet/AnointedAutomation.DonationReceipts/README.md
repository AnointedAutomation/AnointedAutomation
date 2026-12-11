# AnointedAutomation.DonationReceipts
Jesus is King ✝️

Models, validation and the pluggable interfaces for written acknowledgments of charitable gifts, with no runtime
dependencies. This release is the shared skeleton: the model in both .NET and npm, checked at construction, plus the
clock, numbering, template and renderer seams the later issues fill in. Receipt rules, quid pro quo disclosure,
households, templates and year-end statements are not in this release.

MIT licensed. Targets net10.0. Installs with `dotnet add package AnointedAutomation.DonationReceipts`.

## Model

| Type | Members | Notes |
|---|---|---|
| `Organization` | `LegalName`, `Ein`, `Address`, `IsReligiousOrg`, `SignerName`, `SignerTitle` | `Ein` must match `NN-NNNNNNN`. |
| `PostalAddress` | `Line1`, `Line2`, `City`, `Region`, `PostalCode`, `CountryCode` | Free text, no geocoding. |
| `Donor` | `Id`, `DisplayName`, `FamilyName`, `Address`, `Emails`, `HouseholdId` | `Id` and `DisplayName` are required. |
| `GiftKind` | `None`, `Cash`, `Check`, `Card`, `Ach`, `NonCash` | Cash, Check, Card and Ach are the cash-type kinds. |
| `NonCashCategory` | `None`, `Vehicle`, `Securities`, `Property`, `Other` | Required for a non-cash gift. |
| `GiftBenefit` | `Description`, `FairMarketValueMinor`, `IsInsubstantial` | What the donor received in return. |
| `Gift` | `Id`, `DonorId`, `Date`, `Kind`, `AmountMinor`, `Currency`, `Description`, `NonCashCategory`, `FundOrNote`, `Benefits` | A cash-type gift needs `AmountMinor`; a non-cash gift must not have one and needs `Description` and a category. |
| `ReceiptSeverity` | `None`, `Info`, `Warning`, `Error` | Same shape as `AnointedAutomation.SEO.SeoSeverity`. |
| `ReceiptFinding` | `Code`, `Severity`, `Message`, `SubjectId` | One machine-readable result. |
| `Receipt`, `YearEndStatement` | none yet | Placeholders; their members land in a later issue of the epic. |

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

## Interfaces

| Type | Purpose |
|---|---|
| `IClock` / `FixedClock` | The only source of "today". `FixedClock` always answers the date it was created with. |
| `IReceiptNumbering` | Assigns the next receipt number; the kit never generates an id itself. |
| `IReceiptTemplate` | Renders one receipt as HTML and as plain text. |
| `IReceiptRenderer` / `RenderOptions` | Turns rendered HTML into document bytes, for the optional PDF. |

## Legal note

This library formats acknowledgments; it is not tax or legal advice. Check your own wording and thresholds against the
IRS guidance:

- [IRS Publication 1771, Charitable Contributions: Substantiation and Disclosure Requirements](https://www.irs.gov/publications/p1771)
- [IRS Publication 526, Charitable Contributions](https://www.irs.gov/publications/p526)
