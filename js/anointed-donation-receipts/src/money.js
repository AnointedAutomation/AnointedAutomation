// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Money is an integer number of minor units (USD cents when the currency is USD) and is formatted by integer
 * arithmetic only, so the text is the same on every machine and does not depend on the caller's locale.
 */

/**
 * Formats minor units as US dollars with a grouping comma and two decimals, for example `$1,234.56`, matching
 * `MoneyFormat.Usd` in the .NET package.
 *
 * @param {number} minor The amount in integer minor units. A negative amount keeps its sign.
 * @returns {string} The amount as `$1,234.56`.
 * @throws {TypeError} The amount is not a safe integer.
 */
export function usd(minor) {
  if (!Number.isSafeInteger(minor)) {
    throw new TypeError("MoneyFormat.usd needs an integer number of minor units.");
  }

  const negative = minor < 0;
  const magnitude = Math.abs(minor);
  const dollars = Math.floor(magnitude / 100);
  const cents = magnitude % 100;

  const digits = String(dollars);
  let grouped = "";
  for (let i = 0; i < digits.length; i += 1) {
    if (i > 0 && (digits.length - i) % 3 === 0) {
      grouped += ",";
    }
    grouped += digits[i];
  }

  return `${negative ? "-" : ""}$${grouped}.${String(cents).padStart(2, "0")}`;
}

/**
 * The formatting helpers of the package, as one object so a caller can import `MoneyFormat` the way the .NET
 * package's `MoneyFormat` class is imported.
 */
export const MoneyFormat = Object.freeze({ usd });
