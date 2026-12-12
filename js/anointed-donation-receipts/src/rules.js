// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { GiftKind } from "./models.js";
import { usd } from "./money.js";

/**
 * The dollar thresholds the IRS sets, matching AnointedAutomation.DonationReceipts.Rules.IrsRules. They are legal facts
 * rather than tunables, so they are named constants and no rule guesses at them.
 */
export const IrsRules = Object.freeze({
  /** The amount at or above which a donor needs a contemporaneous written acknowledgment: 250.00 dollars. */
  AcknowledgmentThresholdMinor: 25000,
  /** The payment over which a quid pro quo contribution must be disclosed: 75.00 dollars, tested on the full payment. */
  QuidProQuoThresholdMinor: 7500,
});

/** How much a gift needs a written acknowledgment. "none" is the undetermined value and is never returned. */
export const AcknowledgmentLevel = Object.freeze({
  None: "none",
  Recommended: "recommended",
  Required: "required",
});

/** Which rule path produced a receipt. "none" is the undetermined value and is never returned. */
export const ReceiptPath = Object.freeze({
  None: "none",
  Standard: "standard",
  QuidProQuo: "quidProQuo",
  NonCash: "nonCash",
});

/**
 * The statement texts a receipt can carry. The library hides no default: the caller passes a table, and
 * StatementTexts.Pub1771 is the wording IRS Publication 1771 prints.
 */
export class StatementTexts {
  /**
   * @param {{ noGoodsOrServices: string, intangibleReligiousBenefits: string, goodsOrServicesProvided: string, quidProQuo: string }} fields
   */
  constructor(fields) {
    for (const key of ["noGoodsOrServices", "intangibleReligiousBenefits", "goodsOrServicesProvided", "quidProQuo"]) {
      if (typeof fields[key] !== "string") {
        throw new TypeError(`StatementTexts ${key} is required.`);
      }
    }
    this.noGoodsOrServices = fields.noGoodsOrServices;
    this.intangibleReligiousBenefits = fields.intangibleReligiousBenefits;
    this.goodsOrServicesProvided = fields.goodsOrServicesProvided;
    this.quidProQuo = fields.quidProQuo;
  }

  /** The default table, quoted from IRS Publication 1771. */
  static get Pub1771() {
    return PUB_1771;
  }
}

const PUB_1771 = new StatementTexts({
  noGoodsOrServices: "No goods or services were provided in exchange for this contribution.",
  intangibleReligiousBenefits: "The only goods or services provided in exchange for this contribution were intangible religious benefits.",
  goodsOrServicesProvided: "In exchange for this contribution, the organization provided {description} with a good-faith estimated value of {value}.",
  quidProQuo: "The amount of the contribution deductible for federal income tax purposes is limited to the excess of {payment} over the value of goods or services provided, {value}.",
});

/**
 * Decides whether one gift needs a written acknowledgment. The answer is per gift, never per donor.
 *
 * @param {import("./models.js").Gift} gift The gift to judge.
 * @returns {string} "required" for a cash gift of 250.00 or more and for every non-cash gift, otherwise "recommended".
 */
export function acknowledgmentFor(gift) {
  if (gift === null || gift === undefined) {
    throw new TypeError("AcknowledgmentPolicy needs a gift.");
  }
  // IRS Publication 1771, "Written acknowledgment": 250.00 or more needs the acknowledgment, and exactly 250.00 counts.
  // IRS Publication 526, "Records to keep": the charity cannot know how a donor values property, so every non-cash gift
  // is required rather than assumed to be under the threshold.
  if (gift.kind === GiftKind.NonCash) {
    return AcknowledgmentLevel.Required;
  }
  const hasAmount = gift.amountMinor !== null && gift.amountMinor !== undefined;
  if (!hasAmount) {
    throw new TypeError(`Gift ${gift.id} has no amount, so its acknowledgment level cannot be judged.`);
  }
  return gift.amountMinor >= IrsRules.AcknowledgmentThresholdMinor
    ? AcknowledgmentLevel.Required
    : AcknowledgmentLevel.Recommended;
}

/**
 * The quid pro quo disclosure of one payment: what the donor paid, the good-faith value of what the donor received, the
 * deductible part and the exact disclosure text. IRS Publication 1771, "Quid pro quo contributions".
 */
export class QuidProQuoResult {
  /**
   * @param {{ paymentMinor: number, benefitValueMinor: number, disclosure: string }} fields
   */
  constructor(fields) {
    if (!Number.isSafeInteger(fields.paymentMinor) || fields.paymentMinor < 0) {
      throw new TypeError("A payment must be a non-negative integer number of minor units.");
    }
    if (!Number.isSafeInteger(fields.benefitValueMinor) || fields.benefitValueMinor < 0) {
      throw new TypeError("A benefit value must be a non-negative integer number of minor units.");
    }
    if (typeof fields.disclosure !== "string" || fields.disclosure.trim() === "") {
      throw new TypeError("A quid pro quo result needs a disclosure text.");
    }
    this.paymentMinor = fields.paymentMinor;
    this.benefitValueMinor = fields.benefitValueMinor;
    // The deductible amount is the payment minus the good-faith value, never below zero.
    this.deductibleMinor = fields.paymentMinor > fields.benefitValueMinor
      ? fields.paymentMinor - fields.benefitValueMinor
      : 0;
    this.disclosure = fields.disclosure;
  }

  /**
   * @returns {string} The deductible amount as "$60.00".
   */
  deductibleText() {
    return usd(this.deductibleMinor);
  }
}

/**
 * Decides whether a gift needs the quid pro quo disclosure and, when it does, splits the payment.
 *
 * @param {import("./models.js").Gift} gift The gift to judge.
 * @param {import("./models.js").GiftBenefit[]} reportableBenefits The benefits the receipt already counts.
 * @param {StatementTexts} texts The statement texts.
 * @returns {QuidProQuoResult | null} The split and the disclosure, or null when no disclosure is required.
 */
export function quidProQuoFor(gift, reportableBenefits, texts) {
  if (gift === null || gift === undefined) {
    throw new TypeError("QuidProQuoRules needs a gift.");
  }
  if (!Array.isArray(reportableBenefits)) {
    throw new TypeError("QuidProQuoRules needs the reportable benefits.");
  }
  if (texts === null || texts === undefined) {
    throw new TypeError("QuidProQuoRules needs the statement texts.");
  }
  // A gift of property has no payment to split, and a gift with nothing in return has nothing to disclose.
  if (gift.kind === GiftKind.NonCash || reportableBenefits.length === 0) {
    return null;
  }
  const hasAmount = gift.amountMinor !== null && gift.amountMinor !== undefined;
  if (!hasAmount) {
    throw new TypeError(`Gift ${gift.id} has no amount, so its quid pro quo disclosure cannot be judged.`);
  }
  // The 75.00 test uses the full payment, and the disclosure applies to a payment of more than 75.00.
  if (gift.amountMinor <= IrsRules.QuidProQuoThresholdMinor) {
    return null;
  }

  let benefitValueMinor = 0;
  for (const benefit of reportableBenefits) {
    const hasValue = benefit.fairMarketValueMinor !== null && benefit.fairMarketValueMinor !== undefined;
    if (!hasValue) {
      throw new TypeError(`Gift ${gift.id} benefit '${benefit.description}' needs fairMarketValueMinor.`);
    }
    benefitValueMinor += benefit.fairMarketValueMinor;
  }

  const disclosure = texts.quidProQuo
    .replaceAll("{payment}", usd(gift.amountMinor))
    .replaceAll("{value}", usd(benefitValueMinor));
  return new QuidProQuoResult({ paymentMinor: gift.amountMinor, benefitValueMinor, disclosure });
}
