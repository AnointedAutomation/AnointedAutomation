// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Formats integer minor units as US dollars with a grouping comma and two decimals, for example "$1,234.56". The output
 * is built from integer arithmetic only, so it is the same on every machine and never takes the caller's locale.
 *
 * @param {number} minor The amount in integer minor units (cents). A negative amount keeps its sign.
 * @returns {string} The amount as "$1,234.56", matching AnointedAutomation.DonationReceipts.Formatting.MoneyFormat.Usd.
 */
export function usd(minor) {
  if (!Number.isSafeInteger(minor)) {
    throw new TypeError("MoneyFormat usd needs an integer number of minor units.");
  }

  const isNegative = minor < 0;
  const magnitude = Math.abs(minor);
  const dollars = Math.trunc(magnitude / 100);
  const cents = magnitude % 100;
  const digits = String(dollars);
  let grouped = "";
  for (let i = 0; i < digits.length; i += 1) {
    if (i > 0 && (digits.length - i) % 3 === 0) {
      grouped += ",";
    }
    grouped += digits[i];
  }

  const centsText = cents < 10 ? `0${cents}` : String(cents);
  return `${isNegative ? "-" : ""}$${grouped}.${centsText}`;
}
