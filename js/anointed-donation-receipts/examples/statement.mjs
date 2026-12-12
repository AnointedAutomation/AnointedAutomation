// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Prints one year-end statement as text, from fictional data. Run it from `js/anointed-donation-receipts` with
 * `node examples/statement.mjs`.
 */
import {
  Donor,
  FixedClock,
  Gift,
  GiftKind,
  HouseholdOptions,
  InMemoryReceiptNumbering,
  NonCashCategory,
  Organization,
  PostalAddress,
  StatementBuilder,
  StatementOptions,
  StatementTemplate,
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

const gifts = [
  new Gift({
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
  }),
  new Gift({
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
  }),
  new Gift({
    id: "g-carried",
    donorId: pat.id,
    date: "2025-12-31",
    kind: GiftKind.Check,
    amountMinor: 1000,
    currency: "USD",
    description: null,
    nonCashCategory: NonCashCategory.None,
    fundOrNote: null,
    benefits: [],
  }),
];

const options = new StatementOptions({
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
});

const statements = StatementBuilder.build(organization, [pat, sam], gifts, 2026, options);
const template = new StatementTemplate();

console.log("== Year-end statement as text ==");
console.log(template.renderText(statements[0]));
