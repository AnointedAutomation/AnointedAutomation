# @anointedautomation/anointed-donation-receipts
Jesus is King ✝️

Donation receipt rules for Node 20+, with no runtime dependencies: the $250 written-acknowledgment rule, the exact IRS
Publication 1771 statements, the $75 quid pro quo disclosure and the deductible split, non-cash acknowledgments that
describe property without valuing it, a deterministic household resolver, year-end statements, and HTML and plain text
templates. It is a port of `AnointedAutomation.DonationReceipts`, so one charity can run the same rules from a .NET back
office or a Node service and get the same receipts.

MIT licensed. Node 20+. Not on npm yet: clone the repository and import `src/index.js` from
`js/anointed-donation-receipts`.

```bash
git clone https://github.com/AnointedAutomation/AnointedAutomation.git
cd AnointedAutomation/js/anointed-donation-receipts
node --test test/*.test.js
```

## Parity with the .NET package

The npm kit is a port, not a redesign: the same rules, the same field names, the same finding codes and severities, and
the same output bytes for the shared fixtures. One reviewed fixture folder holds both stacks to one answer.
`test/parity.test.js` reads `dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures/` and compares every produced file
byte for byte.

| Area | .NET | npm | Same result |
|---|---|---|---|
| Model and validation | `Organization`, `Donor`, `Gift`, `GiftBenefit` | `Organization`, `Donor`, `Gift`, `GiftBenefit` | One object argument, camelCase fields, a `TypeError` with the same message |
| Enums | `GiftKind`, `NonCashCategory`, `ReceiptSeverity`, `AcknowledgmentLevel`, `ReceiptPath`, `HouseholdJoinReason` | The same six, as frozen value objects | JSON values are the camelCase of the .NET member, so `NonCash` is `"nonCash"` |
| Money | `long AmountMinor`, `MoneyFormat.Usd` | Integer `Number` checked with `Number.isSafeInteger`, `MoneyFormat.usd` | `$1,234.56`, integer arithmetic only |
| Dates | `DateOnly` | A `YYYY-MM-DD` string checked against the real calendar | The same text |
| Thresholds | `IrsRules` | `IrsRules` | 25000 and 7500 minor units |
| Statement texts | `StatementTexts.Pub1771` | `StatementTexts.pub1771` | The same four sentences and `{description}`, `{value}`, `{payment}` tokens |
| Receipt | `ReceiptBuilder.Build` | `ReceiptBuilder.build` | The same path, level, statement, findings and `toJson()` bytes |
| Quid pro quo | `QuidProQuo.Evaluate`, `QuidProQuoResult` | `QuidProQuo.evaluate`, `QuidProQuoResult` | The same split, disclosure and Warning |
| Insubstantial test | `InsubstantialPolicy` | `InsubstantialPolicy` | The same integer test, with the caller's yearly limits |
| Households | `HouseholdResolver.Resolve` | `HouseholdResolver.resolve` | The same households, members, reasons and findings |
| Statements | `StatementBuilder.Build`, `YearEndStatement` | `StatementBuilder.build`, `YearEndStatement` | The same lines, order, totals and findings |
| Templates | `IReceiptTemplate` only; #830 adds the template and section classes | `ReceiptTemplate`, `StatementTemplate`, `TemplateSections`, `TokenReplacer`, `htmlEncode` | The HTML and text stored in the shared fixtures, byte for byte |
| HTML pass-through | `PassThroughHtmlRenderer` | `PassThroughHtmlRenderer.render` | The rendered document as the same UTF-8 bytes in a `Uint8Array`, unchanged |
| JSON | `ToJson()`, two spaces, enums as camelCase strings | `toJson()`, the same writer | The same bytes, including `\uXXXX` escaping |

Two things a reviewer should know:

- **Templates.** The shared fixtures store `receipt.html`, `receipt.txt`, `statement-<householdId>.html` and
  `.txt`. The .NET package builds the receipt and the statement as data and leaves rendering to
  `IReceiptTemplate`, which lands with #830; the npm kit already renders those stored files, so the comparison is against
  the reviewed fixtures rather than a .NET implementation.
- **Statement JSON.** The stored `statements.json` files carry the household, its donors, its signer and one numbered
  line per gift (`receiptNumber`, `path`). The .NET `YearEndStatement.ToJson()` still writes its in-memory field set
  (`members`, `deductibleTotalMinor`, `excludedGiftCount`); #831 is the issue that aligns the .NET writer with the
  stored files. The npm kit follows the stored files, because they are the reviewed cross-stack contract, and keeps the
  member totals, the deductible total and the excluded-gift count as properties.

## Receipts

```js
import {
  Donor, FixedClock, Gift, GiftKind, InMemoryReceiptNumbering, NonCashCategory, Organization,
  PostalAddress, ReceiptBuilder, ReceiptOptions, ReceiptTemplate, StatementTexts,
} from "@anointedautomation/anointed-donation-receipts";

const address = new PostalAddress({
  line1: "1 Example Way", line2: null, city: "Exampleville", region: "EX", postalCode: "00000", countryCode: "US",
});

const organization = new Organization({ legalName: "Example Charity", ein: "12-3456789", address, isReligiousOrg: false, signerName: null, signerTitle: null });
const donor = new Donor({ id: "donor-1", displayName: "Example Donor", familyName: "Donor", address, emails: [], householdId: null });
const gift = new Gift({
  id: "g0001", donorId: donor.id, date: "2026-12-01", kind: GiftKind.Cash, amountMinor: 25000, currency: "USD",
  description: null, nonCashCategory: NonCashCategory.None, fundOrNote: null, benefits: [],
});

const options = new ReceiptOptions({
  texts: StatementTexts.pub1771,
  clock: new FixedClock({ today: "2027-01-15" }),
  numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
  donorFilingDeadline: null,
});

const receipt = ReceiptBuilder.build(organization, donor, gift, options);
console.log(receipt.acknowledgment); // required
console.log(receipt.statement);      // No goods or services were provided in exchange for this contribution.
console.log(receipt.toJson());

const template = new ReceiptTemplate();
const html = template.renderHtml(receipt);
const text = template.renderText(receipt);
```

### What the rules encode

- **Acknowledgment level.** A gift of 250.00 or more needs a contemporaneous written acknowledgment, and exactly 250.00
  counts. A smaller cash gift is recommended. Every non-cash gift is required, because the charity does not know how the
  donor will value the property.
- **No goods or services.** The default statement is exactly
  `No goods or services were provided in exchange for this contribution.`
- **Goods or services.** Any substantial benefit makes the statement name every benefit and their summed good-faith
  value, including on a non-cash gift, which must never claim that nothing was provided. A cash-type gift with one takes
  the `quidProQuo` path.
- **Quid pro quo disclosure.** A cash payment over 75.00 with a substantial benefit states the goods or services, a
  space, then the Publication 1771 disclosure naming the payment, the value and the excess. Exactly 75.00 is not over
  the threshold.
- **Deductible split.** The deductible part is the payment less the summed benefit value, never below zero, on every
  payment. A benefit worth more than the payment keeps the deduction at zero and adds the `qpq.benefit-exceeds-payment`
  Warning.
- **Intangible religious benefits.** Only a religious organization, and only when every benefit is intangible and
  religious, gets the Publication 1771 intangible-religious-benefits statement.
- **Non-cash gifts.** The receipt prints `{category}: {description}`, for example `Vehicle: 2012 sedan`, and never a
  value. An unknown category is a `TypeError`, never a raw value printed on the receipt. The donor reports the value on
  IRS Form 8283.
- **Numbering.** `InMemoryReceiptNumbering` takes the prefix and the first number, hands out one number per
  acknowledgment and pads it to six digits. It never assumes where a sequence starts.
- **Currency.** The IRS thresholds are US dollar amounts, so a gift in any other currency is a `TypeError`.

## Households

```js
import { HouseholdOptions, HouseholdResolver } from "@anointedautomation/anointed-donation-receipts";

const result = HouseholdResolver.resolve([donor], new HouseholdOptions({
  groupByAddress: false,
  mergeBySharedEmail: true,
  stripPlusTag: false,
  doNotMerge: [["donor-1", "donor-2"]],
}));

for (const household of result.households) {
  console.log(household.id, household.primary.id, household.members.map((member) => member.reason));
}
```

Grouping runs over donor ids sorted ordinally: the same explicit `householdId` first, then a shared email when
`mergeBySharedEmail` is on (a plus tag is ignored only when `stripPlusTag` is on), then the same normalized postal
address and family name when `groupByAddress` is on. A name alone never merges donors, and `doNotMerge` pairs always stay
apart. The household id is the primary donor's explicit id, or `hh-` and the primary donor id.

## Year-end statements

```js
import { StatementBuilder, StatementOptions, StatementTemplate } from "@anointedautomation/anointed-donation-receipts";

const statements = StatementBuilder.build(organization, [donor], [gift], 2026, new StatementOptions({
  texts: StatementTexts.pub1771,
  clock: new FixedClock({ today: "2027-01-15" }),
  numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
  households: new HouseholdOptions({ groupByAddress: false, mergeBySharedEmail: false, stripPlusTag: false, doNotMerge: [] }),
  donorFilingDeadline: null,
}));

const template = new StatementTemplate();
console.log(statements[0].toJson());
console.log(template.renderHtml(statements[0]));
```

- A gift belongs to the calendar year of its own date. A gift outside the year is left out, counted in
  `excludedGiftCount` and reported as `statement.gifts-outside-year` (Info). A gift given on 31 December stays in the
  year it was given, and a leap day keeps its date.
- Lines are ordered by gift date, then gift id. Statements are ordered by household id. Receipt numbers are assigned
  per household as it is built (households in primary donor id order) and then line by line, so a year of statements
  numbers every gift once.
- `cashTotalMinor` sums the cash payments, `deductibleTotalMinor` sums each line's deductible part, and
  `nonCashCount` counts the property gifts, which have no dollar total.
- The gifts of one household must share one currency, and it must be US dollars. Anything else is a `TypeError` that
  names both currencies, or the gift whose currency is not USD.

## Findings

| Code | Severity | When |
|---|---|---|
| `receipt.missing-statement` | error | The chosen statement text is empty or whitespace. |
| `receipt.timing` | warning | The issue date is after `donorFilingDeadline`, when the caller sets it (off by default). |
| `qpq.benefit-exceeds-payment` | warning | A benefit is worth more than the payment, so the deduction is zero. |
| `household.shared-email` | warning | Two donors were joined because they share an email. |
| `household.do-not-merge-honored` | info | A join was skipped because `doNotMerge` lists the pair. |
| `statement.gift-missing-statement` | error | A line's goods-or-services statement is empty. |
| `statement.gifts-outside-year` | info | The household's gifts include some outside the statement year. |
| `statement.no-gifts` | info | The household has no gifts in the year; the statement is still issued. |
| `statement.over-250-without-acknowledgment` | warning | A required line is issued after `donorFilingDeadline`. |

An ordinary audit outcome is a typed finding, never an exception. A bad argument throws, with a message that names the
field.

## Output

`Receipt.toJson()` and `YearEndStatement.toJson()` write the same bytes as the .NET serializer: camelCase names,
two-space indentation, a line feed, enums as camelCase strings, dates as `YYYY-MM-DD`, integer minor units, and every
non-ASCII or HTML-sensitive character as a `\uXXXX` escape with upper-case hex digits.

The templates produce the whole HTML document (print-ready, with an embedded stylesheet) and the plain text of the email
body. `PassThroughHtmlRenderer.render(html)` turns a rendered document into the UTF-8 bytes a file or an HTTP body
needs, with no byte order mark and no newline added; `htmlEncode` is the #830 name for `escapeHtml`, and both write the
same text. Text is HTML-encoded as `System.Net.WebUtility.HtmlEncode` does: `&`, `<`, `>`, `"` and `'` become entities, and
every character from 160 to 255 becomes a numeric entity, so `José Ñúñez 李雷` prints as
`Jos&#233; &#209;&#250;&#241;ez 李雷`.

## Determinism

The issue date comes from the clock the caller passes, the receipt number from the caller's numbering, and nothing in
the output path reads the machine clock, a random value or the locale. The same inputs and clock produce byte-identical
output. `test/determinism.test.js` builds every shared case twice, reverses the input order and scans the source for
`Date.now`, `Math.random`, `new Date()` and `toLocale`.

## Types

`index.d.ts` declares every export. `test/types-usage.ts` imports the whole public API, and `test/types.test.js`
type-checks it with `tsc --noEmit --strict` under TypeScript 5. The test fails when no compiler can be found, so a
machine without one cannot pass on a weaker check. The CI workflow
(`.github/workflows/js-anointed-donation-receipts.yml`) runs `npx --yes --package typescript@5 tsc --noEmit --strict`
as its own step, over `test/types-usage.ts` and `index.d.ts`, and `npm test` uses an installed compiler, a compiler on the path, or the same `npx` command.

## Legal note

This library formats acknowledgments; it is not tax or legal advice. Check your own wording and thresholds against the
IRS guidance:

- [IRS Publication 1771, Charitable Contributions: Substantiation and Disclosure Requirements](https://www.irs.gov/publications/p1771)
- [IRS Publication 526, Charitable Contributions](https://www.irs.gov/publications/p526)
- [IRS Form 8283, Noncash Charitable Contributions](https://www.irs.gov/forms-pubs/about-form-8283)
