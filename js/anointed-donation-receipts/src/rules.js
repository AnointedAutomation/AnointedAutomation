// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { GiftKind, ReceiptFinding } from "./models.js";
import { usd } from "./money.js";
import { TokenReplacer } from "./token-replacer.js";

/**
 * The dollar thresholds the IRS sets for charitable acknowledgments and disclosures. They are legal facts rather
 * than tunables, so they live here as named constants and no rule guesses at them.
 */
export const IrsRules = Object.freeze({
  /** The amount at or above which a donor needs a written acknowledgment: 250.00 US dollars in minor units. */
  acknowledgmentThresholdMinor: 25000,

  /** The payment over which a quid pro quo contribution must be disclosed: 75.00 US dollars in minor units. */
  quidProQuoThresholdMinor: 7500,
});

/**
 * How much a gift needs a written acknowledgment. `none` is the undetermined value and
 * {@link AcknowledgmentPolicy} never returns it.
 */
export const AcknowledgmentLevel = Object.freeze({
  None: "none",
  Recommended: "recommended",
  Required: "required",
});

/**
 * Which rule path produced a receipt. `none` is the undetermined value and the builder never returns it.
 */
export const ReceiptPath = Object.freeze({
  None: "none",
  Standard: "standard",
  QuidProQuo: "quidProQuo",
  NonCash: "nonCash",
});

let pub1771Texts = null;

/**
 * The statement texts a receipt can carry, in one table. The library hides no default: the caller passes a table in
 * {@link ReceiptOptions}, and {@link StatementTexts.pub1771} is the wording IRS Publication 1771 prints.
 */
export class StatementTexts {
  /**
   * @param {{
   *   noGoodsOrServices: string,
   *   intangibleReligiousBenefits: string,
   *   goodsOrServicesProvided: string,
   *   quidProQuo: string,
   * }} fields The four statement texts.
   * @throws {TypeError} A text is missing.
   */
  constructor(fields) {
    if (fields === null || typeof fields !== "object") {
      throw new TypeError("StatementTexts needs its four texts.");
    }

    const names = ["noGoodsOrServices", "intangibleReligiousBenefits", "goodsOrServicesProvided", "quidProQuo"];
    for (const name of names) {
      if (typeof fields[name] !== "string") {
        throw new TypeError(`StatementTexts ${name} is required.`);
      }
    }

    this.noGoodsOrServices = fields.noGoodsOrServices;
    this.intangibleReligiousBenefits = fields.intangibleReligiousBenefits;
    this.goodsOrServicesProvided = fields.goodsOrServicesProvided;
    this.quidProQuo = fields.quidProQuo;
    Object.freeze(this);
  }

  /**
   * The default table, quoted from IRS Publication 1771. The same instance is returned every time.
   *
   * @returns {StatementTexts} The Publication 1771 wording.
   */
  static get pub1771() {
    if (pub1771Texts === null) {
      pub1771Texts = new StatementTexts({
        noGoodsOrServices: "No goods or services were provided in exchange for this contribution.",
        intangibleReligiousBenefits: "The only goods or services provided in exchange for this contribution were intangible religious benefits.",
        goodsOrServicesProvided: "In exchange for this contribution, the organization provided {description} with a good-faith estimated value of {value}.",
        quidProQuo: "The amount of the contribution deductible for federal income tax purposes is limited to the excess of {payment} over the value of goods or services provided, {value}.",
      });
    }

    return pub1771Texts;
  }
}

/**
 * The outcome of the quid pro quo rules for one cash gift: whether IRS Publication 1771 requires a written
 * disclosure, how much of the payment the donor may deduct, the exact disclosure text and the findings.
 */
export class QuidProQuoResult {
  /**
   * @param {{
   *   disclosureRequired: boolean,
   *   paymentMinor: number,
   *   benefitValueMinor: number,
   *   deductibleMinor: number,
   *   statement: string | null,
   *   findings: import("./models.js").ReceiptFinding[],
   * }} fields The rule outcome.
   */
  constructor(fields) {
    this.disclosureRequired = fields.disclosureRequired;
    this.paymentMinor = fields.paymentMinor;
    this.benefitValueMinor = fields.benefitValueMinor;
    this.deductibleMinor = fields.deductibleMinor;
    this.statement = fields.statement;
    this.findings = Object.freeze([...fields.findings]);
    Object.freeze(this);
  }

  /** @returns {object} The result in the member order the .NET serializer writes. */
  toJSON() {
    return {
      disclosureRequired: this.disclosureRequired,
      paymentMinor: this.paymentMinor,
      benefitValueMinor: this.benefitValueMinor,
      deductibleMinor: this.deductibleMinor,
      statement: this.statement,
      findings: this.findings,
    };
  }
}

/**
 * Decides whether one gift needs a written acknowledgment. The answer is per gift, never per donor: the library does
 * not combine gifts outside an explicit year-end statement.
 */
export const AcknowledgmentPolicy = Object.freeze({
  /**
   * Returns `required` for a cash gift of 250.00 dollars or more and for every non-cash gift, and `recommended` for a
   * smaller cash gift.
   *
   * @param {import("./models.js").Gift} gift The gift to judge.
   * @returns {"recommended"|"required"} The level for this gift.
   * @throws {TypeError} A cash-type gift has no amount, so its level cannot be judged.
   */
  for(gift) {
    if (gift.kind === GiftKind.NonCash) {
      return AcknowledgmentLevel.Required;
    }

    if (gift.amountMinor === null || gift.amountMinor === undefined) {
      throw new TypeError(`Gift ${gift.id} has no amount, so its acknowledgment level cannot be judged.`);
    }

    return gift.amountMinor >= IrsRules.acknowledgmentThresholdMinor
      ? AcknowledgmentLevel.Required
      : AcknowledgmentLevel.Recommended;
  },
});

/**
 * The quid pro quo rule: a payment that is partly a gift and partly for goods or services is disclosed in writing
 * when it is over 75.00, and the deductible part is the payment less the good-faith value of what the donor received.
 * IRS Publication 1771. Integer minor units only.
 */
export const QuidProQuo = Object.freeze({
  /**
   * Computes the disclosure and the deductible split for one gift.
   *
   * @param {import("./models.js").Gift} gift The cash-type gift to judge.
   * @param {StatementTexts} texts The statement table that holds the disclosure sentence.
   * @param {boolean} organizationIsReligious True when an intangible religious benefit is not goods or services.
   * @returns {QuidProQuoResult} The disclosure decision, the deductible split and the findings.
   * @throws {TypeError} The gift is not cash-type, or a benefit that needs a value has none.
   */
  evaluate(gift, texts, organizationIsReligious) {
    validateQuidProQuoArguments(gift, texts);

    const paymentMinor = gift.amountMinor;
    const { benefitValueMinor, hasSubstantialBenefit } = sumReportableBenefits(gift, organizationIsReligious);
    const disclosureRequired = hasSubstantialBenefit && paymentMinor > IrsRules.quidProQuoThresholdMinor;
    const deductibleMinor = Math.max(0, paymentMinor - benefitValueMinor);
    const findings = quidProQuoFindings(gift, paymentMinor, benefitValueMinor);
    const statement = disclosureStatement(texts, disclosureRequired, paymentMinor, benefitValueMinor);

    return new QuidProQuoResult({
      disclosureRequired,
      paymentMinor,
      benefitValueMinor,
      deductibleMinor,
      statement,
      findings,
    });
  },
});

/**
 * Throws unless the statement texts are present and the gift is cash-type with an amount.
 *
 * @param {import("./models.js").Gift} gift The gift.
 * @param {StatementTexts} texts The statement table.
 */
function validateQuidProQuoArguments(gift, texts) {
  if (!(texts instanceof StatementTexts)) {
    throw new TypeError("QuidProQuo.evaluate needs statement texts.");
  }

  if (gift.kind === GiftKind.NonCash || gift.amountMinor === null || gift.amountMinor === undefined) {
    throw new TypeError(`Gift ${gift.id} quid pro quo needs a cash-type gift with amountMinor.`);
  }
}

/**
 * Sums the good-faith value of the benefits that count as goods or services.
 *
 * @param {import("./models.js").Gift} gift The cash-type gift.
 * @param {boolean} organizationIsReligious True when an intangible religious benefit is not goods or services.
 * @returns {{benefitValueMinor: number, hasSubstantialBenefit: boolean}} The total and whether any benefit counts.
 * @throws {TypeError} A substantial benefit has no fair market value.
 */
function sumReportableBenefits(gift, organizationIsReligious) {
  let benefitValueMinor = 0;
  let hasSubstantialBenefit = false;
  for (const benefit of gift.benefits) {
    if (benefit.isInsubstantial) {
      continue;
    }
    if (organizationIsReligious && benefit.isIntangibleReligious) {
      continue;
    }
    if (benefit.fairMarketValueMinor === null || benefit.fairMarketValueMinor === undefined) {
      throw new TypeError(`Gift ${gift.id} benefit '${benefit.description}' needs fairMarketValueMinor.`);
    }

    benefitValueMinor += benefit.fairMarketValueMinor;
    hasSubstantialBenefit = true;
  }

  return { benefitValueMinor, hasSubstantialBenefit };
}

/**
 * Builds the quid pro quo findings: one warning when the benefit value exceeds the payment.
 *
 * @param {import("./models.js").Gift} gift The gift.
 * @param {number} paymentMinor The payment.
 * @param {number} benefitValueMinor The benefit value.
 * @returns {import("./models.js").ReceiptFinding[]} The findings.
 */
function quidProQuoFindings(gift, paymentMinor, benefitValueMinor) {
  const findings = [];
  if (benefitValueMinor > paymentMinor) {
    findings.push(new ReceiptFinding({
      code: "qpq.benefit-exceeds-payment",
      severity: "warning",
      message: `Gift ${gift.id} benefit value ${usd(benefitValueMinor)} exceeds the payment ${usd(paymentMinor)}, so the deductible amount is zero.`,
      subjectId: gift.id,
    }));
  }
  return findings;
}

/**
 * Fills the disclosure sentence when disclosure is required, otherwise returns null.
 *
 * @param {StatementTexts} texts The statement table.
 * @param {boolean} disclosureRequired Whether disclosure is required.
 * @param {number} paymentMinor The payment.
 * @param {number} benefitValueMinor The benefit value.
 * @returns {string | null} The statement, or null.
 */
function disclosureStatement(texts, disclosureRequired, paymentMinor, benefitValueMinor) {
  if (!disclosureRequired) {
    return null;
  }
  return new TokenReplacer({
    payment: usd(paymentMinor),
    value: usd(benefitValueMinor),
  }).replace(texts.quidProQuo);
}

/**
 * The caller's test for a benefit of insubstantial value. The IRS adjusts those limits every year, so the library
 * ships no dollar amounts and never guesses: the caller passes the three values of the year it is filing in.
 */
export class InsubstantialPolicy {
  static #FULL_PERCENT_BASIS_POINTS = 10000;

  /**
   * @param {{
   *   lowCostArticleMaxMinor: number,
   *   maxBenefitMinor: number,
   *   maxPercentOfPaymentBasisPoints: number,
   * }} fields The limits of one tax year.
   * @throws {TypeError} A limit is not an integer, or the basis points are outside 0 to 10000.
   * @throws {RangeError} A limit is negative.
   */
  constructor(fields) {
    for (const name of ["lowCostArticleMaxMinor", "maxBenefitMinor"]) {
      if (!Number.isSafeInteger(fields[name])) {
        throw new TypeError(`InsubstantialPolicy ${name} must be an integer number of minor units.`);
      }
      if (fields[name] < 0) {
        throw new RangeError("The limits of an insubstantial benefit cannot be negative.");
      }
    }
    if (!Number.isInteger(fields.maxPercentOfPaymentBasisPoints)
      || fields.maxPercentOfPaymentBasisPoints < 0
      || fields.maxPercentOfPaymentBasisPoints > InsubstantialPolicy.#FULL_PERCENT_BASIS_POINTS) {
      throw new RangeError("The share of the payment is expressed in basis points from 0 to 10000.");
    }

    this.lowCostArticleMaxMinor = fields.lowCostArticleMaxMinor;
    this.maxBenefitMinor = fields.maxBenefitMinor;
    this.maxPercentOfPaymentBasisPoints = fields.maxPercentOfPaymentBasisPoints;
    Object.freeze(this);
  }

  /**
   * True when the benefit is insubstantial: at most the low-cost article limit, or at most both the benefit cap and
   * the allowed share of the payment. The share is integer arithmetic, so no rounding creeps in.
   *
   * @param {number} paymentMinor The whole payment in integer minor units.
   * @param {number} benefitValueMinor The good-faith value of the benefit in integer minor units.
   * @returns {boolean} True when no disclosure is needed for the benefit.
   * @throws {RangeError} A value is negative.
   */
  isInsubstantial(paymentMinor, benefitValueMinor) {
    if (!Number.isSafeInteger(paymentMinor) || !Number.isSafeInteger(benefitValueMinor)) {
      throw new TypeError("An insubstantial test needs integer minor units.");
    }
    if (paymentMinor < 0) {
      throw new RangeError("A payment cannot be negative.");
    }
    if (benefitValueMinor < 0) {
      throw new RangeError("A benefit value cannot be negative.");
    }

    if (benefitValueMinor <= this.lowCostArticleMaxMinor) {
      return true;
    }

    const full = InsubstantialPolicy.#FULL_PERCENT_BASIS_POINTS;
    const shareMinor = Math.floor(paymentMinor / full) * this.maxPercentOfPaymentBasisPoints
      + ((paymentMinor % full) * this.maxPercentOfPaymentBasisPoints) / full;

    return benefitValueMinor <= this.maxBenefitMinor && benefitValueMinor <= shareMinor;
  }
}

/**
 * What the shared receipt rules decided for one gift: the path, the acknowledgment level, the exact statement and the
 * non-cash description.
 */
export class ReceiptRuleResult {
  /**
   * @param {{
   *   path: string,
   *   acknowledgment: string,
   *   statement: string,
   *   nonCashDescription: string | null,
   * }} fields The decision.
   */
  constructor(fields) {
    this.path = fields.path;
    this.acknowledgment = fields.acknowledgment;
    this.statement = fields.statement;
    this.nonCashDescription = fields.nonCashDescription;
    Object.freeze(this);
  }
}

/** The category names as the .NET enum prints them, because a receipt says "Vehicle: 2012 sedan". */
const NON_CASH_NAMES = Object.freeze({
  vehicle: "Vehicle",
  securities: "Securities",
  property: "Property",
  other: "Other",
});

/**
 * Judges one gift against IRS Publication 1771 and Publication 526. Both the receipt builder and the statement
 * builder read the decisions from here, so one gift is judged one way.
 *
 * @param {import("./models.js").Organization} organization The charity that received the gift.
 * @param {import("./models.js").Gift} gift The gift to judge.
 * @param {StatementTexts} texts The statement table.
 * @returns {ReceiptRuleResult} The path, level, statement and non-cash description of the gift.
 * @throws {TypeError} A benefit that needs a value has none.
 */
export function evaluateReceiptRules(organization, gift, texts) {
  const reportable = reportableBenefits(organization, gift);
  const statement = statementFor(organization, gift, reportable, texts);
  let nonCashDescription = null;
  if (gift.kind === GiftKind.NonCash) {
    const categoryName = NON_CASH_NAMES[gift.nonCashCategory];
    if (categoryName === undefined) {
      throw new TypeError(`Gift ${gift.id} non-cash category ${gift.nonCashCategory} is not a NonCashCategory value.`);
    }
    nonCashDescription = `${categoryName}: ${gift.description}`;
  }

  return new ReceiptRuleResult({
    path: pathFor(gift, reportable),
    acknowledgment: AcknowledgmentPolicy.for(gift),
    statement,
    nonCashDescription,
  });
}

/**
 * The benefits that count as goods or services: substantial, and at a religious organization not an intangible
 * religious benefit, which IRS Publication 1771 does not treat as goods or services.
 *
 * @param {import("./models.js").Organization} organization The charity that received the gift.
 * @param {import("./models.js").Gift} gift The gift to judge.
 * @returns {import("./models.js").GiftBenefit[]} The benefits that need a statement.
 */
function reportableBenefits(organization, gift) {
  const benefits = [];
  for (const benefit of gift.benefits) {
    if (benefit.isInsubstantial) {
      continue;
    }
    if (organization.isReligiousOrg && benefit.isIntangibleReligious) {
      continue;
    }
    benefits.push(benefit);
  }

  return benefits;
}

/**
 * Chooses the rule path: property, quid pro quo, or the standard no-benefits receipt.
 *
 * @param {import("./models.js").Gift} gift The gift.
 * @param {import("./models.js").GiftBenefit[]} reportable The reportable benefits.
 * @returns {string} The path.
 */
function pathFor(gift, reportable) {
  if (gift.kind === GiftKind.NonCash) {
    return ReceiptPath.NonCash;
  }
  return reportable.length > 0 ? ReceiptPath.QuidProQuo : ReceiptPath.Standard;
}

/**
 * Chooses and fills the one statement the acknowledgment carries.
 *
 * @param {import("./models.js").Organization} organization The charity that received the gift.
 * @param {import("./models.js").Gift} gift The gift.
 * @param {import("./models.js").GiftBenefit[]} reportable The reportable benefits.
 * @param {StatementTexts} texts The statement table.
 * @returns {string} The statement.
 * @throws {TypeError} A reportable benefit has no value.
 */
function statementFor(organization, gift, reportable, texts) {
  if (reportable.length > 0) {
    const descriptions = [];
    let valueMinor = 0;
    for (const benefit of reportable) {
      if (benefit.fairMarketValueMinor === null || benefit.fairMarketValueMinor === undefined) {
        throw new TypeError(`Gift ${gift.id} benefit '${benefit.description}' needs fairMarketValueMinor.`);
      }
      descriptions.push(benefit.description);
      valueMinor += benefit.fairMarketValueMinor;
    }

    return new TokenReplacer({
      description: descriptions.join(", "),
      value: usd(valueMinor),
    }).replace(texts.goodsOrServicesProvided);
  }

  if (organization.isReligiousOrg && gift.benefits.length > 0
    && gift.benefits.every((benefit) => benefit.isIntangibleReligious)) {
    return texts.intangibleReligiousBenefits;
  }

  return texts.noGoodsOrServices;
}
