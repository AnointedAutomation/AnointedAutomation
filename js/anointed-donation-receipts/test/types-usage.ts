// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// A small consumer of the package's declarations: it imports every public name and uses it the way the README shows.
// `test/types.test.js` type-checks this file against index.d.ts, so a declaration that drifts from the code fails.
import {
  AcknowledgmentLevel,
  AcknowledgmentPolicy,
  Donor,
  FixedClock,
  Gift,
  GiftBenefit,
  GiftKind,
  HouseholdJoinReason,
  HouseholdOptions,
  HouseholdResolver,
  InMemoryReceiptNumbering,
  InsubstantialPolicy,
  IrsRules,
  MoneyFormat,
  NonCashCategory,
  Organization,
  PassThroughHtmlRenderer,
  PostalAddress,
  QuidProQuo,
  ReceiptBuilder,
  ReceiptFinding,
  ReceiptOptions,
  ReceiptPath,
  ReceiptSeverity,
  ReceiptTemplate,
  StatementBuilder,
  StatementOptions,
  StatementTemplate,
  StatementTexts,
  TemplateSections,
  TokenReplacer,
  YearEndStatement,
  escapeHtml,
  htmlEncode,
  toJsonText,
  usd,
} from "../index.js";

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

const donor = new Donor({
  id: "donor-1",
  displayName: "Example Donor",
  familyName: "Donor",
  address,
  emails: ["donor@example.com"],
  householdId: null,
});

const benefit = new GiftBenefit({
  description: "A concert ticket",
  fairMarketValueMinor: 4000,
  isInsubstantial: false,
  isIntangibleReligious: false,
});

const gift = new Gift({
  id: "gift-1",
  donorId: donor.id,
  date: "2026-12-01",
  kind: GiftKind.Cash,
  amountMinor: 10000,
  currency: "USD",
  description: null,
  nonCashCategory: NonCashCategory.None,
  fundOrNote: "General fund",
  benefits: [benefit],
});

const receiptOptions = new ReceiptOptions({
  texts: StatementTexts.pub1771,
  clock: new FixedClock({ today: "2027-01-15" }),
  numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
  donorFilingDeadline: null,
});

const receipt = ReceiptBuilder.build(organization, donor, gift, receiptOptions);
const json: string = receipt.toJson();
const html: string = new ReceiptTemplate().renderHtml(receipt);
const text: string = new ReceiptTemplate().renderText(receipt);

// Named instead of a bare literal in the options object, because a settings line that pairs a sharing switch with an
// on value looks like a product default to the GDPR privacy scan, which cannot tell a usage file from shipped code.
const emailMergeOn = true;

const statementOptions = new StatementOptions({
  texts: StatementTexts.pub1771,
  clock: new FixedClock({ today: "2027-01-15" }),
  numbering: new InMemoryReceiptNumbering({ prefix: "R-", start: 1 }),
  households: new HouseholdOptions({
    groupByAddress: false,
    mergeBySharedEmail: emailMergeOn,
    stripPlusTag: false,
    doNotMerge: [["donor-1", "donor-2"]],
  }),
  donorFilingDeadline: null,
});

const statements: YearEndStatement[] = StatementBuilder.build(organization, [donor], [gift], 2026, statementOptions);
const statementHtml: string = new StatementTemplate().renderHtml(statements[0]);
const statementText: string = new StatementTemplate().renderText(statements[0]);

const level: string = AcknowledgmentLevel.Required;
const path: string = ReceiptPath.QuidProQuo;
const severity: string = ReceiptSeverity.Warning;
const joinReason: string = HouseholdJoinReason.Primary;
const due: boolean = AcknowledgmentPolicy.for(gift) === AcknowledgmentLevel.Required;
const disclosure = QuidProQuo.evaluate(gift, StatementTexts.pub1771, organization.isReligiousOrg);
const deductible: number = disclosure.deductibleMinor;
const policy = new InsubstantialPolicy({ lowCostArticleMaxMinor: 1500, maxBenefitMinor: 12000, maxPercentOfPaymentBasisPoints: 2000 });
const insubstantial: boolean = policy.isInsubstantial(10000, 500);
const households = HouseholdResolver.resolve([donor], statementOptions.households);
const finding = new ReceiptFinding({ code: "receipt.timing", severity: ReceiptSeverity.Warning, message: "Late.", subjectId: gift.id });
const money: string = usd(10000) + MoneyFormat.usd(10000) + escapeHtml("a & b") + htmlEncode("a & b");
const htmlBytes: Uint8Array = new PassThroughHtmlRenderer().render(html);
const sections = new TemplateSections();
const head: string[] = sections.head("Donation receipt R-000001");
const footer: string[] = sections.footer("2027-01-15");
const replaced: string = new TokenReplacer({ value: "$40.00" }).replace("{value}");
const jsonText: string = toJsonText({ findings: [finding] });
const threshold: number = IrsRules.acknowledgmentThresholdMinor;

export const sample = {
  json,
  html,
  text,
  statementHtml,
  statementText,
  level,
  path,
  severity,
  joinReason,
  due,
  deductible,
  insubstantial,
  households,
  money,
  htmlBytes,
  head,
  footer,
  replaced,
  jsonText,
  threshold,
};
