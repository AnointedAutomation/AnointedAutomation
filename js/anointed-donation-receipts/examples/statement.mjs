// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Prints one household's year-end giving statement as plain text, from fictional data only. Run it with
 * `node examples/statement.mjs`.
 */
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
  YearEndStatementBuilder,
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
  signerName: "Pat Example",
  signerTitle: "Treasurer",
});

const pat = new Donor({ id: "donor-1", displayName: "Pat Example", familyName: "Example", address, emails: [], householdId: "hh-example" });
const sam = new Donor({ id: "donor-2", displayName: "Sam Example", familyName: "Example", address, emails: [], householdId: "hh-example" });

const options = {
  texts: StatementTexts.Pub1771,
  clock: new FixedClock({ today: "2027-01-15" }),
  numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
  donorFilingDeadline: null,
};

const gifts = [
  new Gift({
    id: "gift-1", donorId: pat.id, date: "2026-03-01", kind: GiftKind.Cash, amountMinor: 12500, currency: "USD",
    description: null, nonCashCategory: NonCashCategory.None, fundOrNote: "General fund", benefits: [],
  }),
  new Gift({
    id: "gift-2", donorId: pat.id, date: "2026-09-12", kind: GiftKind.Cash, amountMinor: 10000, currency: "USD",
    description: null, nonCashCategory: NonCashCategory.None, fundOrNote: null,
    benefits: [new GiftBenefit({ description: "A concert ticket", fairMarketValueMinor: 4000, isInsubstantial: false, isIntangibleReligious: false })],
  }),
];

const piano = new Gift({
  id: "gift-3", donorId: sam.id, date: "2026-11-04", kind: GiftKind.NonCash, amountMinor: null, currency: "USD",
  description: "A used upright piano", nonCashCategory: NonCashCategory.Property, fundOrNote: null, benefits: [],
});

const patReceipts = gifts.map((gift) => ReceiptBuilder.build(organization, pat, gift, options));
const samReceipts = [ReceiptBuilder.build(organization, sam, piano, options)];
const template = new HtmlReceiptTemplate({ sections: TemplateSections.Default, language: "en" });

for (const statement of [
  YearEndStatementBuilder.build(organization, pat, patReceipts, 2026),
  YearEndStatementBuilder.build(organization, sam, samReceipts, 2026),
]) {
  console.log(`== Year-end statement for ${statement.donorName} (text) ==`);
  console.log(template.renderText(statement));
}
