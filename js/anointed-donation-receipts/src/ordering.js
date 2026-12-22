// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Compares two strings by UTF-16 code unit, which is what `CompareOrdinal` does in the .NET package.
 *
 * @param {string} left The first string.
 * @param {string} right The second string.
 * @returns {number} A negative, zero or positive number.
 */
export function ordinal(left, right) {
  if (left === right) {
    return 0;
  }
  return left < right ? -1 : 1;
}

/**
 * Orders findings by code, then subject, then message.
 *
 * @param {{ code: string, subjectId?: string | null, message: string }} left The first finding.
 * @param {{ code: string, subjectId?: string | null, message: string }} right The second finding.
 * @returns {number} A negative, zero or positive number.
 */
export function compareFindings(left, right) {
  const byCode = ordinal(left.code, right.code);
  if (byCode !== 0) {
    return byCode;
  }
  const bySubject = ordinal(left.subjectId ?? "", right.subjectId ?? "");
  if (bySubject !== 0) {
    return bySubject;
  }
  return ordinal(left.message, right.message);
}
