# @anointedautomation/anointed-donation-receipts
Jesus is King ✝️

Written acknowledgments of charitable gifts for Node 20+, with no runtime dependencies: the $250 written-acknowledgment
rule, the exact IRS Publication 1771 statements, the quid pro quo deductible split over $75, descriptions of non-cash
gifts without a value, household de-duplication, HTML and plain-text templates and year-end giving statements. It is the
npm port of `AnointedAutomation.DonationReceipts`, writes the same JSON, and is checked against the same test vectors.

MIT licensed. Node 20+. Installs with `npm install @anointedautomation/anointed-donation-receipts`.

## Quick start

```js
import {
  Donor,
  FixedClock,
  Gift,
  GiftBenefit,
  GiftKind,
  HtmlReceiptTemplate,
  InMemoryReceiptNumbering,
  NonCashCategory,
  Organization,
  PostalAddress,
  ReceiptBuilder,
  StatementTexts,
  TemplateSections,
} from "@anointedautomation/anointed-donation-receipts";

const address = new PostalAddress({
  line1: "1 Example Way",
  line2: null,
  city: "Exampleville",
  region: "EX",
  postalCode: "00000",
  countryCode: "US",
});

const organization = new Organization({
  legalName: "Example Charity",
  ein: "12-3456789",
  address,
  isReligiousOrg: false,
  signerName: null,
  signerTitle: null,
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
  benefits: [],
});

const receipt = ReceiptBuilder.build(organization, donor, gift, {
  texts: StatementTexts.Pub1771,
  clock: new FixedClock({ today: "2027-01-15" }),
  numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
  donorFilingDeadline: null,
});

const template = new HtmlReceiptTemplate({ sections: TemplateSections.Default, language: "en" });

console.log(receipt.amountMinor);   // 12500
console.log(receipt.acknowledgment); // "recommended"
console.log(receipt.statement);     // "No goods or services were provided in exchange for this contribution."
console.log(template.renderText(receipt));
console.log(receipt.toJson());
```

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

Every constructor takes one object argument. Money is always an integer number of minor units (`amountMinor`, USD cents
when the currency is USD), checked with `Number.isSafeInteger`, never a fractional number. Dates are `YYYY-MM-DD`
calendar strings, checked against the real calendar. Unknown values are `null`, never `0`.

A constructor throws a `TypeError` with the same message the .NET package throws, so an invalid model cannot exist.

## Receipt rules

| Export | Notes |
|---|---|
| `IrsRules.AcknowledgmentThresholdMinor` | 25000: the $250 contemporaneous written acknowledgment. |
| `IrsRules.QuidProQuoThresholdMinor` | 7500: the $75 quid pro quo disclosure, tested on the full payment. |
| `AcknowledgmentLevel` | `None`, `Recommended`, `Required`; `Required` at $250 or more and for every non-cash gift. |
| `acknowledgmentFor(gift)` | The level for one gift, never for a donor. |
| `ReceiptPath` | `None`, `Standard`, `QuidProQuo`, `NonCash`: which rule path produced the receipt. |
| `StatementTexts` / `StatementTexts.Pub1771` | `noGoodsOrServices`, `intangibleReligiousBenefits`, `goodsOrServicesProvided`, `quidProQuo`: one table, overridable per organization, no hidden default. |
| `ReceiptBuilder.build(organization, donor, gift, options)` | Returns one `Receipt`; `options` carries `texts`, `clock`, `numbering` and an optional `donorFilingDeadline`. |
| `InMemoryReceiptNumbering` | `{ prefix: "R-", start: 1 }` yields `R-000001`, `R-000002`, ... |
| `usd(minor)` | `$1,234.56`, built from integer arithmetic, locale-free. |
| `Receipt` | `receiptNumber`, `issuedOn`, `organizationName`, `organizationEin`, `donorId`, `donorName`, `giftId`, `giftDate`, `amountMinor`, `nonCashDescription`, `acknowledgment`, `path`, `statement`, `quidProQuoResult`, `findings`, `toJson()`. |
| `escapeHtml(value)` | Escapes `&`, `<`, `>`, `"` and `'`, and every code point from 160 to 255 as a numeric reference, exactly like `System.Net.WebUtility.HtmlEncode`. |
| `quidProQuoFor(gift, reportableBenefits, texts)` | The quid pro quo split for one payment, or `null` when no disclosure is required. |
| `QuidProQuoResult` | `paymentMinor`, `benefitValueMinor`, `deductibleMinor`, `disclosure`, `deductibleText()`. |
| `HtmlReceiptTemplate` | `renderHtml(document)`, `renderText(document)` for a `Receipt` or a `YearEndStatement`: the stock layout, byte-identical per document. |
| `TemplateSections` / `TemplateSections.Default` | The header and footer HTML fragments, with `{organizationName}`, `{organizationEin}`, `{signerName}`, `{signerTitle}` and `{issuedOn}` tokens. |
| `TokenReplacer.replace(template, values)` | Substitutes `{name}` tokens in one pass and throws on an unknown token. |
| `PassThroughHtmlRenderer.render(html)` | The reference renderer: the HTML as UTF-8 `Uint8Array`, nothing added. |

### What the rules encode

- **Acknowledgment level.** A gift of $250 or more needs a contemporaneous written acknowledgment, and exactly $250
  counts. A smaller cash gift is recommended but not required. Every non-cash gift is required, because the charity does
  not know how the donor will value the property.
- **No goods or services.** The default statement is exactly
  `No goods or services were provided in exchange for this contribution.`
- **Goods or services.** Whenever any substantial benefit was provided, the statement names the benefits and their
  summed good-faith value, including on a non-cash gift. A benefit that needs a value but has none is a `TypeError`,
  never an assumed price.
- **Intangible religious benefits.** Only a religious organization, and only when every benefit is intangible and
  religious, gets the Publication 1771 intangible-religious-benefits statement.
- **Currency.** IRS thresholds are US dollar amounts, so a gift in any other currency is a `TypeError`.
- **Determinism.** The issue date comes from the clock, the number from the numbering, and nothing in the output path
  reads the machine clock or a random value.

### Quid pro quo

A payment over $75 made partly as a gift and partly for goods or services carries the disclosure and the split: the
deductible part is the payment minus the good-faith value of what the donor received. The $75 test uses the full
payment, not the deductible part, and exactly $75 needs no disclosure.

```js
import { GiftBenefit } from "@anointedautomation/anointed-donation-receipts";

const ticketGift = new Gift({
  ...gift,
  id: "gift-ticket",
  amountMinor: 10000,
  benefits: [new GiftBenefit({ description: "A concert ticket", fairMarketValueMinor: 4000, isInsubstantial: false, isIntangibleReligious: false })],
});

const receipt = ReceiptBuilder.build(organization, donor, ticketGift, options);

console.log(receipt.path);                          // "quidProQuo"
console.log(receipt.quidProQuoResult.deductibleMinor); // 6000
console.log(receipt.quidProQuoResult.disclosure);
// "The amount of the contribution deductible for federal income tax purposes is limited to the excess of
//  $100.00 over the value of goods or services provided, $40.00."
```

An insubstantial benefit (`isInsubstantial: true`) is ignored by every rule, and no finding is raised for it.

### Findings

| Code | Severity | When |
|---|---|---|
| `receipt.missing-statement` | `Error` | The chosen statement text is empty or whitespace. |
| `receipt.timing` | `Warning` | The issue date is after `donorFilingDeadline`, when the caller sets it (off by default). |
| `statement.gift-outside-year` | `Info` | A receipt is dated outside the year of the statement; it is reported and left out of the total. |
| `statement.duplicate-receipt` | `Error` | The same receipt number appears twice in one statement. |
| `household.shared-email` | `Warning` | Two donors were joined because they share an email. |
| `household.do-not-merge-honored` | `Info` | A join was skipped because the pair is in `doNotMerge`. |

Findings are sorted by code, so the same input always produces the same order.

## Non-cash gifts

IRS Publication 526 puts the value of donated property on the donor: a charity describes the property but does not
appraise it. A non-cash `Gift` must not have `amountMinor` and must have a `description` and a `nonCashCategory`. The
receipt prints `"{category}: {description}"`, for example `Vehicle: 2012 sedan`, has `amountMinor: null`, and its JSON
contains no dollar sign.

## Households

`HouseholdResolver.resolve(donors, options)` groups donors so a couple, a family or a shared email receives one
statement. Grouping runs over donor ids sorted ordinally: the same explicit `householdId`, then the same email when
`mergeBySharedEmail` is true (trimmed, case-insensitive; a plus tag is ignored only when `stripPlusTag` is true), then
the same normalized address and family name when `groupByAddress` is true. A name alone never merges donors, and a
`doNotMerge` pair is always kept apart.

```js
import { HouseholdOptions, HouseholdResolver } from "@anointedautomation/anointed-donation-receipts";

const result = HouseholdResolver.resolve([donor, spouse], new HouseholdOptions({
  groupByAddress: false,
  mergeBySharedEmail: true,
  stripPlusTag: false,
  doNotMerge: [],
}));

for (const household of result.households) {
  // household.id ("hh-" and the primary donor id, or the explicit household id)
  // household.primary, household.members (member.donor, member.reason)
}
```

## Year-end statements

`YearEndStatementBuilder.build(organization, donor, receipts, year)` sums the cash gifts of one donor in one calendar
year, lists every gift in the year (ordered by gift date, then receipt number) with the statement that gift carries,
counts the non-cash gifts apart without valuing them, and reports anything staff should review. A donor with no gift in
the year is a `TypeError`: there is no statement to build.

```js
import { YearEndStatementBuilder } from "@anointedautomation/anointed-donation-receipts";

const statement = YearEndStatementBuilder.build(organization, donor, [receipt], 2026);

console.log(statement.totalCashMinor);  // 12500
console.log(statement.nonCashGiftCount); // 0
console.log(statement.statement);
console.log(statement.toJson());
```

## Templates, sections and the optional renderer

`HtmlReceiptTemplate` renders a receipt or a year-end statement as a self-contained HTML document and as plain text,
with every value escaped. It points at no script, stylesheet, font or image, prints with `@media print`, and reads no
clock, so the same document always renders the same bytes. A caller with its own wording implements the same methods
or passes its own `TemplateSections`:

```js
import { HtmlReceiptTemplate, TemplateSections } from "@anointedautomation/anointed-donation-receipts";

const sections = new TemplateSections({
  header: "<h1>{organizationName}</h1>\n<p>Theology of the gift</p>\n",
  footer: "<p>Questions? Ask {signerName}, {signerTitle}. EIN {organizationEin}</p>\n",
});

const template = new HtmlReceiptTemplate({ sections, language: "en" });
const html = template.renderHtml(receipt);
const text = template.renderText(statement);
```

The header and footer may carry `{organizationName}`, `{organizationEin}`, `{signerName}`, `{signerTitle}` and
`{issuedOn}`; every value is escaped and an unknown token throws. `TemplateSections.Default` holds the shipped sections
and a caller passes it explicitly, so no document is laid out by a default nobody chose. `TokenReplacer.replace`
substitutes the tokens, and `PassThroughHtmlRenderer.render(html)` returns the HTML as UTF-8 bytes for a caller that
stores or emails the document. A PDF needs your own engine, because this package has no rendering dependency: pass the
HTML to the renderer you already use.

```js
const html = template.renderHtml(receipt);
await writeReceiptPdf(html); // your renderer, for example Playwright, WeasyPrint or a hosted service
```

## Shared fixtures with the .NET package

`Receipt.toJson()` and `YearEndStatement.toJson()` write the same bytes as the .NET package: camelCase names in
declaration order, two-space indentation, a line feed, enum values as camelCase strings and dates as `YYYY-MM-DD`, and
the HTML is byte identical too. Both test suites read one fixture set,
`dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures/`, where each case folder holds an `input.json` and the exact
`receipt.json`, `receipt.html`, `receipt.txt`, `statements.json`, `statement-<householdId>.html`,
`statement-<householdId>.txt` or `households.json` the run must produce. A change that makes the stacks disagree fails
on the side that moved.

## .NET and JS parity

| Rule | .NET | JS |
|---|---|---|
| Build one receipt | `ReceiptBuilder.Build` | `ReceiptBuilder.build` |
| Build one statement | `YearEndStatementBuilder.Build` | `YearEndStatementBuilder.build` |
| Resolve households | `HouseholdResolver.Resolve` | `HouseholdResolver.resolve` |
| Quid pro quo split | `QuidProQuoRules.Evaluate` | `quidProQuoFor` |
| Thresholds | `IrsRules` | `IrsRules` |
| Statement wording | `StatementTexts` / `.Pub1771` | `StatementTexts` / `.Pub1771` |
| Money | `MoneyFormat.Usd` | `usd` |
| Template | `HtmlReceiptTemplate` | `HtmlReceiptTemplate` |
| Sections | `TemplateSections` | `TemplateSections` |
| Tokens | `TokenReplacer.Replace` | `TokenReplacer.replace` |
| Pass-through renderer | `PassThroughHtmlRenderer` | `PassThroughHtmlRenderer` |
| Statement line | `YearEndLine` | `YearEndLine` |
| Household types | `Household`, `HouseholdMember`, `HouseholdJoinReason`, `HouseholdResult` | the same names in camelCase |

## Examples

The `examples/` folder holds two runnable programs: `node examples/receipt.mjs` prints one acknowledgment as HTML and
text, and `node examples/statement.mjs` prints year-end statements for the household. Both use fictional data only.

## Legal note

This library formats acknowledgments; it is not tax or legal advice. Check your own wording and thresholds against the
IRS guidance:

- [IRS Publication 1771, Charitable Contributions: Substantiation and Disclosure Requirements](https://www.irs.gov/pub/irs-pdf/p1771.pdf)
- [IRS Publication 526, Charitable Contributions](https://www.irs.gov/publications/p526)
- [IRS Form 8283, Noncash Charitable Contributions](https://www.irs.gov/forms-pubs/about-form-8283)
