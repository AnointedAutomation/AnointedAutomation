// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Tells whether a value is an absolute http or https URL. The check validates up front with URL.canParse, so no caller
 * needs a try/catch around the URL constructor.
 * @param {unknown} value The value to check.
 * @returns {boolean} True for a string that parses as an absolute URL with the http: or https: protocol.
 */
export function isAbsoluteHttpUrl(value) {
  if (typeof value !== "string" || !URL.canParse(value)) {
    return false;
  }
  const protocol = new URL(value).protocol;
  return protocol === "http:" || protocol === "https:";
}
