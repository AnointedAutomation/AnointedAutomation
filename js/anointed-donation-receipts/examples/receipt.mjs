// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Prints one acknowledgment as HTML, then the same acknowledgment as plain text, from fictional data only. Run it with
 * `node examples/receipt.mjs`.
 */
import {
  Donor,
  FixedClock,
  Gift,
  GiftKind,
  HtmlReceiptTemplate,
  InMemoryReceiptNumbering,
  NonCashCategory,
  Organization,
  PostalAddress,
  ReceiptBuilder,
  StatementTexts,
  TemplateSections,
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

const donor = new Donor({
  id: "donor-1",
  displayName: "Pat Example",
  familyName: "Example",
  address,
  emails: ["pat@example.com"],
  householdId: "hh-example",
});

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

console.log(`== Acknowledgment ${receipt.receiptNumber} (HTML) ==`);
console.log(template.renderHtml(receipt));
console.log(`== Acknowledgment ${receipt.receiptNumber} (text) ==`);
console.log(template.renderText(receipt));
