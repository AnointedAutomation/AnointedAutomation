# @anointedautomation/anointed-donation-receipts
Jesus is King ✝️

Donation receipt rules for Node 20+, with no runtime dependencies. The kit decides what an acknowledgment must say for
IRS Publication 1771, keeps money in integer minor units, describes non-cash property without valuing it, groups donors
into households, writes one year-end statement per household and renders the HTML and plain text a donor receives. It is
a port of `AnointedAutomation.DonationReceipts`, so one charity can run the same rules from a .NET back office or a Node
service and get the same receipts.

MIT licensed. Node 20+. Not on npm yet: clone the repository and import `src/index.js` from
`js/anointed-donation-receipts`.

```bash
git clone https://github.com/AnointedAutomation/AnointedAutomation.git
cd AnointedAutomation/js/anointed-donation-receipts
node --test test/*.test.js
```

## Deprecation notice

Support for Node.js 20 will be removed by 2027-03-31. Upgrade to Node.js 22 or newer before then.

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

Money is an integer `Number` checked with `Number.isSafeInteger`. Dates are `YYYY-MM-DD` calendar strings checked
against the real calendar. Unknown values are `null`, never `0`. A gift in a currency other than USD is a `TypeError`,
because the IRS thresholds are US dollar amounts. Every constructor throws a `TypeError` with the same message as the
.NET package.

## Legal note

This kit formats acknowledgments; it is not tax or legal advice, and it does not file anything. Check your own wording,
thresholds and records against the IRS guidance linked at the end of this page, and against your own counsel.

## Quick start

The runnable examples are `examples/receipt.mjs` and `examples/statement.mjs`. Run them from
`js/anointed-donation-receipts`:

```bash
node examples/receipt.mjs
node examples/statement.mjs
```

They print one receipt as HTML, one line each for the quid pro quo and non-cash receipts, and one year-end statement as
text. Every value is fictional. The four cases below are the code they run.

### A cash receipt

```js
import {
  Donor, FixedClock, Gift, GiftKind, InMemoryReceiptNumbering, NonCashCategory, Organization,
  PostalAddress, ReceiptBuilder, ReceiptOptions, ReceiptTemplate, StatementTexts,
} from "../src/index.js";

const address = new PostalAddress({
  line1: "1 Example Way",
  line2: null,
  city: "Exampleville",
  region: "EX",
  postalCode: "00000",
  countryCode: "US",
});

const organization = new Organization({
  legalName: "Example Community Fellowship",
  ein: "00-0000000",
  address,
  isReligiousOrg: false,
  signerName: "Alex Example",
  signerTitle: "Treasurer",
});

const pat = new Donor({
  id: "donor-1",
  displayName: "Pat Example",
  familyName: "Example",
  address,
  emails: ["pat@example.com"],
  householdId: "household-1",
});

const sam = new Donor({
  id: "donor-2",
  displayName: "Sam Example",
  familyName: "Example",
  address,
  emails: ["sam@example.com"],
  householdId: "household-1",
});

const cash = new Gift({
  id: "g-cash",
  donorId: pat.id,
  date: "2026-12-01",
  kind: GiftKind.Cash,
  amountMinor: 25000,
  currency: "USD",
  description: null,
  nonCashCategory: NonCashCategory.None,
  fundOrNote: "General fund",
  benefits: [],
});

const options = new ReceiptOptions({
  texts: StatementTexts.pub1771,
  clock: new FixedClock({ today: "2027-01-15" }),
  numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
  donorFilingDeadline: null,
});

const receipt = ReceiptBuilder.build(organization, pat, cash, options);
console.log(receipt.acknowledgment); // required
console.log(receipt.statement);      // No goods or services were provided in exchange for this contribution.

const template = new ReceiptTemplate();
console.log(template.renderHtml(receipt));
```

### A quid pro quo receipt

```js
import { GiftBenefit, MoneyFormat } from "../src/index.js";

const quidProQuo = new Gift({
  id: "g-quid-pro-quo",
  donorId: sam.id,
  date: "2026-06-01",
  kind: GiftKind.Card,
  amountMinor: 10000,
  currency: "USD",
  description: null,
  nonCashCategory: NonCashCategory.None,
  fundOrNote: "Spring benefit",
  benefits: [new GiftBenefit({
    description: "A concert ticket",
    fairMarketValueMinor: 4000,
    isInsubstantial: false,
    isIntangibleReligious: false,
  })],
});

const receipt = ReceiptBuilder.build(organization, sam, quidProQuo, options);
console.log(receipt.statement);
// In exchange for this contribution, the organization provided A concert ticket with a good-faith estimated value of
// $40.00. The amount of the contribution deductible for federal income tax purposes is limited to the excess of
// $100.00 over the value of goods or services provided, $40.00.
console.log(MoneyFormat.usd(receipt.quidProQuoResult.deductibleMinor)); // $60.00
```

### A non-cash receipt

```js
const piano = new Gift({
  id: "g-non-cash",
  donorId: sam.id,
  date: "2026-09-15",
  kind: GiftKind.NonCash,
  amountMinor: null,
  currency: "USD",
  description: "A used upright piano",
  nonCashCategory: NonCashCategory.Property,
  fundOrNote: null,
  benefits: [],
});

const receipt = ReceiptBuilder.build(organization, sam, piano, options);
console.log(receipt.nonCashDescription); // Property: A used upright piano
// receipt.amountMinor is null, and the JSON carries no dollar sign.
```

### A year-end statement

```js
import { HouseholdOptions, StatementBuilder, StatementOptions, StatementTemplate } from "../src/index.js";

const statements = StatementBuilder.build(organization, [pat, sam], [cash, quidProQuo, piano], 2026, new StatementOptions({
  texts: StatementTexts.pub1771,
  clock: new FixedClock({ today: "2027-01-15" }),
  numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
  households: new HouseholdOptions({
    groupByAddress: false,
    mergeBySharedEmail: false,
    stripPlusTag: false,
    doNotMerge: [],
  }),
  donorFilingDeadline: null,
}));

const statementTemplate = new StatementTemplate();
console.log(statementTemplate.renderText(statements[0]));
```

## Households

`HouseholdResolver.resolve(donors, options)` groups donors so a couple, a family or a shared email receives one
statement, while every member and its gifts stay identifiable. Grouping runs over donor ids sorted ordinally: the same
explicit `householdId` first, then a shared email when `mergeBySharedEmail` is on (a plus tag is ignored only when
`stripPlusTag` is on), then the same normalized postal address and the same family name when `groupByAddress` is on. A
name alone never merges donors, and `doNotMerge` pairs always stay apart. The household id is the primary donor's
explicit id, or `hh-` and the primary donor id.

```js
import { HouseholdOptions, HouseholdResolver } from "../src/index.js";

const result = HouseholdResolver.resolve([pat, sam], new HouseholdOptions({
  groupByAddress: false,
  mergeBySharedEmail: true,
  stripPlusTag: false,
  doNotMerge: [["donor-1", "donor-2"]],
}));

for (const household of result.households) {
  console.log(household.id, household.members.map((member) => member.reason));
}
```

`household.shared-email` (warning) reports a join by email, and `household.do-not-merge-honored` (info) reports a pair
that stayed apart.

## Templates

`Receipt` and `YearEndStatement` carry data, never markup. `ReceiptTemplate` renders one receipt as the whole HTML
document and as the plain text of the email body; `StatementTemplate` does the same for a year-end statement.
`TemplateSections` holds the shared head, organization header and footer, `TokenReplacer` fills `{description}`,
`{value}` and `{payment}` in your own statement wording, and `htmlEncode` (with `escapeHtml` as its older name) escapes
text the same way the .NET package does.

```js
import { ReceiptTemplate, StatementTemplate } from "../src/index.js";

const template = new ReceiptTemplate();
const html = template.renderHtml(receipt);
const text = template.renderText(receipt);

const statementTemplate = new StatementTemplate();
const statementHtml = statementTemplate.renderHtml(statements[0]);
const statementText = statementTemplate.renderText(statements[0]);
```

A template decides wording and layout only, so it prints `receipt.statement` as it is: that sentence is what the IRS
rules decided.

## Wiring a PDF renderer

The kit ships no PDF engine. `PassThroughHtmlRenderer.render(html)` returns the rendered document as the UTF-8 bytes a
file or an HTTP body needs, with no byte order mark and no newline added, so any PDF or print service you already use
can take it:

```js
import { PassThroughHtmlRenderer, ReceiptTemplate } from "../src/index.js";

const bytes = PassThroughHtmlRenderer.render(new ReceiptTemplate().renderHtml(receipt));
// Hand `bytes` to your PDF engine here (a headless browser, a print service, a writer on the server).
console.log(bytes.length);
```

## Determinism

The issue date comes from the clock you pass, the receipt number from your numbering, and nothing in the output path
reads the machine clock, a random value or the locale. The same inputs and clock produce byte-identical output:
camelCase names, two-space indentation, enums as camelCase strings, dates as `YYYY-MM-DD`, integer minor units and
`\uXXXX` escapes for every non-ASCII or HTML-sensitive character. `addDays`, `isCalendarDate` and `yearOf` are the only
date helpers, and none of them reads the clock. `test/determinism.test.js` builds every shared case twice, reverses the
input order and scans the source for ambient time, randomness and locale formatting.

## Parity with the .NET package

The npm kit is a port, not a redesign: the same rules, the same field names, the same finding codes and severities, and
the same output bytes for the shared fixtures. `test/parity.test.js` and `test/fixtures.test.js` read
`dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures/` and compare every produced file byte for byte.

| Area | .NET | npm | Same result |
|---|---|---|---|
| Model and validation | `Organization`, `Donor`, `Gift`, `GiftBenefit` | `Organization`, `Donor`, `Gift`, `GiftBenefit` | One object argument, camelCase fields, a `TypeError` with the same message |
| Enums | `GiftKind`, `NonCashCategory`, `ReceiptSeverity`, `AcknowledgmentLevel`, `ReceiptPath`, `HouseholdJoinReason` | The same six, as frozen value objects | JSON values are the camelCase of the .NET member |
| Money | `long AmountMinor`, `MoneyFormat.Usd` | Integer `Number` checked with `Number.isSafeInteger`, `MoneyFormat.usd`, `usd` | `$1,234.56`, integer arithmetic only |
| Dates | `DateOnly` | A `YYYY-MM-DD` string checked by `isCalendarDate` | The same text |
| Thresholds | `IrsRules` | `IrsRules` | 25000 and 7500 minor units |
| Statement texts | `StatementTexts.Pub1771` | `StatementTexts.pub1771` | The same four sentences and tokens |
| Receipt | `ReceiptBuilder.Build` | `ReceiptBuilder.build` | The same path, level, statement, findings and JSON bytes |
| Quid pro quo | `QuidProQuo.Evaluate`, `QuidProQuoResult` | `QuidProQuo.evaluate`, `QuidProQuoResult` | The same split, disclosure and warning |
| Insubstantial test | `InsubstantialPolicy` | `InsubstantialPolicy` | The same integer test, with the caller's yearly limits |
| Households | `HouseholdResolver.Resolve` | `HouseholdResolver.resolve` | The same households, members, reasons and findings |
| Statements | `StatementBuilder.Build`, `YearEndStatement` | `StatementBuilder.build`, `YearEndStatement` | The same lines, order and totals |
| Templates | `IReceiptTemplate` | `ReceiptTemplate`, `StatementTemplate` | The same stored HTML and text in the shared fixtures |
| Renderer | `IReceiptRenderer` | `PassThroughHtmlRenderer` | UTF-8 bytes with no byte order mark |
| JSON | `ToJson()`, two spaces | `toJsonText` and `toJson()`, the same writer | The same bytes, including `\uXXXX` escaping |

## Exports

The model: `Organization`, `PostalAddress`, `Donor`, `Gift`, `GiftKind`, `NonCashCategory`, `GiftBenefit`, `isCashType`,
`ReceiptFinding`, `ReceiptSeverity`, `Receipt`.

The rules: `IrsRules`, `AcknowledgmentPolicy`, `AcknowledgmentLevel`, `ReceiptPath`, `StatementTexts`, `QuidProQuo`,
`QuidProQuoResult`, `InsubstantialPolicy`, `evaluateReceiptRules`, `ReceiptRuleResult`.

Building and rendering: `ReceiptBuilder`, `ReceiptOptions`, `InMemoryReceiptNumbering`, `FixedClock`, `ReceiptTemplate`,
`StatementBuilder`, `StatementOptions`, `StatementLine`, `YearEndStatement`, `StatementTemplate`, `TemplateSections`,
`TokenReplacer`, `PassThroughHtmlRenderer`, `htmlEncode`, `escapeHtml`.

Households and helpers: `Household`, `HouseholdMember`, `HouseholdJoinReason`, `HouseholdOptions`, `HouseholdResolver`,
`HouseholdResult`, `MoneyFormat`, `usd`, `toJsonText`, `addDays`, `isCalendarDate`, `yearOf`.

## Links

- [IRS Publication 1771, Charitable Contributions: Substantiation and Disclosure Requirements (PDF)](https://www.irs.gov/pub/irs-pdf/p1771.pdf)
- [IRS Publication 526, Charitable Contributions (PDF)](https://www.irs.gov/pub/irs-pdf/p526.pdf)
- [Charitable organizations: substantiation and disclosure requirements](https://www.irs.gov/charities-non-profits/charitable-organizations/charitable-organizations-substantiation-and-disclosure-requirements)

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
