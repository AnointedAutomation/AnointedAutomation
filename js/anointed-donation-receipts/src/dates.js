// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Calendar dates as they appear on a receipt: a YYYY-MM-DD string with no time zone, matching the .NET `DateOnly`.
 * Nothing here reads the machine clock, so the same input always produces the same text.
 */

const ISO_DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/;

/**
 * True when value is a YYYY-MM-DD string that names a real calendar date (2026-02-30 is not one).
 *
 * @param {unknown} value The value to check.
 * @returns {boolean} True for a real calendar date in YYYY-MM-DD form.
 */
export function isCalendarDate(value) {
  if (typeof value !== "string" || !ISO_DATE_PATTERN.test(value)) {
    return false;
  }

  const parts = value.split("-").map(Number);
  const date = new Date(Date.UTC(parts[0], parts[1] - 1, parts[2]));
  return date.getUTCFullYear() === parts[0]
    && date.getUTCMonth() === parts[1] - 1
    && date.getUTCDate() === parts[2];
}

/**
 * The calendar year of a YYYY-MM-DD date.
 *
 * @param {string} date A YYYY-MM-DD date.
 * @returns {number} The year.
 */
export function yearOf(date) {
  return Number(date.slice(0, 4));
}

/**
 * Adds whole days to a YYYY-MM-DD date with UTC arithmetic, so no daylight-saving rule can move it.
 *
 * @param {string} date A YYYY-MM-DD date.
 * @param {number} days The days to add; a negative number subtracts.
 * @returns {string} The new YYYY-MM-DD date.
 */
export function addDays(date, days) {
  const parts = date.split("-").map(Number);
  const moved = new Date(Date.UTC(parts[0], parts[1] - 1, parts[2] + days));
  const year = String(moved.getUTCFullYear()).padStart(4, "0");
  const month = String(moved.getUTCMonth() + 1).padStart(2, "0");
  const day = String(moved.getUTCDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}
