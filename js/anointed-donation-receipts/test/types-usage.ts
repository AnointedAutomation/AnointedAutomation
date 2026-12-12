// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * A small program written against the published declarations. The workflow type-checks it with
 * `npx --yes typescript@5 tsc --noEmit --strict test/types-usage.ts index.d.ts`, so a declaration that drifts from the
 * package fails the build instead of failing a reader.
 */
import {
  Donor,
  FixedClock,
  Gift,
  GiftBenefit,
  GiftKind,
  HouseholdOptions,
  HouseholdResolver,
  HouseholdResult,
  HtmlReceiptTemplate,
  InMemoryReceiptNumbering,
  NonCashCategory,
  Organization,
  PassThroughHtmlRenderer,
  PostalAddress,
  Receipt,
  ReceiptBuilder,
  StatementTexts,
  TemplateSections,
  TokenReplacer,
  YearEndStatement,
  YearEndStatementBuilder,
  acknowledgmentFor,
  quidProQuoFor,
  usd,
} from "../index";

const address: PostalAddress = new PostalAddress({
  line1: "1 Example Way",
  line2: null,
  city: "Exampleville",
  region: "EX",
  postalCode: "00000",
  countryCode: "US",
});

const organization: Organization = new Organization({
  legalName: "Example Community Fellowship",
  ein: "00-0000000",
  address,
  isReligiousOrg: false,
  signerName: "Pat Example",
  signerTitle: "Treasurer",
});

const donor: Donor = new Donor({
  id: "donor-1",
  displayName: "Pat Example",
  familyName: "Example",
  address,
  emails: ["pat@example.com"],
  householdId: "hh-example",
});

const benefit: GiftBenefit = new GiftBenefit({
  description: "A concert ticket",
  fairMarketValueMinor: 4000,
  isInsubstantial: false,
  isIntangibleReligious: false,
});

const gift: Gift = new Gift({
  id: "gift-1",
  donorId: donor.id,
  date: "2026-12-01",
  kind: GiftKind.Cash,
  amountMinor: 12500,
  currency: "USD",
  description: null,
  nonCashCategory: NonCashCategory.None,
  fundOrNote: "General fund",
  benefits: [benefit],
});

const receipt: Receipt = ReceiptBuilder.build(organization, donor, gift, {
  texts: StatementTexts.Pub1771,
  clock: new FixedClock({ today: "2027-01-15" }),
  numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
  donorFilingDeadline: null,
});

const statement: YearEndStatement = YearEndStatementBuilder.build(organization, donor, [receipt], 2026);

const template: HtmlReceiptTemplate = new HtmlReceiptTemplate({
  sections: TemplateSections.Default,
  language: "en",
});
const custom: HtmlReceiptTemplate = new HtmlReceiptTemplate({
  sections: new TemplateSections({ header: "<h1>{organizationName}</h1>\n", footer: "<p>EIN {organizationEin}</p>\n" }),
  language: "en-US",
});

const html: string = template.renderHtml(receipt);
const statementHtml: string = custom.renderHtml(statement);
const text: string = template.renderText(statement);
const bytes: Uint8Array = PassThroughHtmlRenderer.render(html);
const replaced: string = TokenReplacer.replace("{organizationName}", { organizationName: "Example" });

const options: HouseholdOptions = new HouseholdOptions({
  groupByAddress: false,
  mergeBySharedEmail: false,
  stripPlusTag: false,
  doNotMerge: [["donor-1", "donor-2"]],
});
const households: HouseholdResult = HouseholdResolver.resolve([donor], options);

console.log(
  html.length,
  statementHtml.length,
  text.length,
  bytes.length,
  replaced,
  households.households.length,
  usd(receipt.amountMinor === null ? 0 : receipt.amountMinor),
  acknowledgmentFor(gift),
  quidProQuoFor(gift, gift.benefits, StatementTexts.Pub1771),
  statement.totalCashMinor,
);
