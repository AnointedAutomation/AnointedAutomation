# @anointedautomation/anointed-donation-receipts
Jesus is King ✝️

The shared model for written acknowledgments of charitable gifts, with no runtime dependencies: organizations, donors,
gifts, gift benefits, the enums that describe them and a fixed clock. This release is the skeleton the later packages
fill in. Receipt rules, quid pro quo disclosure, households, templates and year-end statements are not in this release.

MIT licensed. Node 20+. Installs with `npm install @anointedautomation/anointed-donation-receipts`.

## Model

| Export | Fields | Notes |
|---|---|---|
| `Organization` | `legalName`, `ein`, `address`, `isReligiousOrg`, `signerName`, `signerTitle` | `ein` must match `NN-NNNNNNN`. |
| `PostalAddress` | `line1`, `line2`, `city`, `region`, `postalCode`, `countryCode` | Free text, no geocoding. |
| `Donor` | `id`, `displayName`, `familyName`, `address`, `emails`, `householdId` | `id` and `displayName` are required. |
| `GiftKind` | `None`, `Cash`, `Check`, `Card`, `Ach`, `NonCash` | Cash, Check, Card and Ach are the cash-type kinds. |
| `NonCashCategory` | `None`, `Vehicle`, `Securities`, `Property`, `Other` | Required for a non-cash gift. |
| `GiftBenefit` | `description`, `fairMarketValueMinor`, `isInsubstantial`, `isIntangibleReligious` | What the donor received in return; an intangible religious benefit only counts as one at a religious organization. |
| `Gift` | `id`, `donorId`, `date`, `kind`, `amountMinor`, `currency`, `description`, `nonCashCategory`, `fundOrNote`, `benefits` | A cash-type gift needs `amountMinor`; a non-cash gift must not have one and needs `description` and a category. |
| `ReceiptSeverity` | `None`, `Info`, `Warning`, `Error` | Same shape as `SeoSeverity` in `@anointedautomation/anointed-seo`. |
| `ReceiptFinding` | `code`, `severity`, `message`, `subjectId` | One machine-readable result. |
| `FixedClock` | `today()` | The only source of "today". |

Every constructor takes one object argument. Money is always an integer number of minor units (`amountMinor`, USD
cents when the currency is USD), checked with `Number.isSafeInteger`, never a fractional number. Dates are `YYYY-MM-DD`
calendar strings, checked against the real calendar. Unknown values are `null`, never `0`.

A constructor throws a `TypeError` with the same message the .NET package throws, so an invalid model cannot exist:

```js
import { Donor, Gift, GiftBenefit, GiftKind, NonCashCategory, Organization, PostalAddress } from "@anointedautomation/anointed-donation-receipts";

const address = new PostalAddress({
  line1: "1 Example Way",
  line2: null,
  city: "Exampleville",
  region: "EX",
  postalCode: "00000",
  countryCode: "US",
});

const donor = new Donor({ id: "donor-1", displayName: "Example Donor", familyName: "Donor", address, emails: [], householdId: null });

const gift = new Gift({
  id: "gift-1",
  donorId: donor.id,
  date: "2026-12-01",
  kind: GiftKind.Cash,
  amountMinor: 12500,
  currency: "USD",
  description: null,
  nonCashCategory: NonCashCategory.None,
  fundOrNote: "General fund",
  benefits: [new GiftBenefit({ description: "A dinner", fairMarketValueMinor: 2500, isInsubstantial: true, isIntangibleReligious: false })],
});

const organization = new Organization({ legalName: "Example Charity", ein: "12-3456789", address, isReligiousOrg: false, signerName: null, signerTitle: null });
```

## Legal note

This library formats acknowledgments; it is not tax or legal advice. Check your own wording and thresholds against the
IRS guidance:

- [IRS Publication 1771, Charitable Contributions: Substantiation and Disclosure Requirements](https://www.irs.gov/publications/p1771)
- [IRS Publication 526, Charitable Contributions](https://www.irs.gov/publications/p526)
