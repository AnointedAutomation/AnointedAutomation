// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Prints one cash receipt as HTML, then one line each for a quid pro quo receipt and a non-cash receipt, all from
 * fictional data. Run it from `js/anointed-donation-receipts` with `node examples/receipt.mjs`.
 */
import {
  Donor,
  FixedClock,
  Gift,
  GiftBenefit,
  GiftKind,
  InMemoryReceiptNumbering,
  MoneyFormat,
  NonCashCategory,
  Organization,
  PostalAddress,
  ReceiptBuilder,
  ReceiptOptions,
  ReceiptTemplate,
  StatementTexts,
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
  benefits: [new GiftBenefit({ description: "A concert ticket", fairMarketValueMinor: 4000, isInsubstantial: false, isIntangibleReligious: false })],
});

const nonCash = new Gift({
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

const options = new ReceiptOptions({
  texts: StatementTexts.pub1771,
  clock: new FixedClock({ today: "2027-01-15" }),
  numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
  donorFilingDeadline: null,
});

const template = new ReceiptTemplate();

console.log("== Cash receipt as HTML ==");
console.log(template.renderHtml(ReceiptBuilder.build(organization, pat, cash, options)));

console.log("== Quid pro quo receipt ==");
const quidProQuoReceipt = ReceiptBuilder.build(organization, sam, quidProQuo, options);
console.log(quidProQuoReceipt.statement);
console.log(`Deductible part: ${MoneyFormat.usd(quidProQuoReceipt.quidProQuoResult.deductibleMinor)}`);

console.log("== Non-cash receipt ==");
const nonCashReceipt = ReceiptBuilder.build(organization, sam, nonCash, options);
console.log(`Description: ${nonCashReceipt.nonCashDescription}`);
console.log(`Amount: ${nonCashReceipt.amountMinor === null ? "none, the donor values the property" : MoneyFormat.usd(nonCashReceipt.amountMinor)}`);
