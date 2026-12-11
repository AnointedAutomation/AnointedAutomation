// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

const REQUIRED_METHODS = Object.freeze(["resolveTxt", "resolveAddresses", "resolveMx", "resolvePtr"]);

/**
 * @typedef {object} DnsTxtRecord
 * @property {readonly string[]} segments The character-strings the TXT answer carries, in order.
 * @property {string} text The segments concatenated, the way RFC 7208, RFC 6376 and RFC 7489 read the record.
 */

/**
 * @typedef {object} DnsMxRecord
 * @property {number} preference The record preference.
 * @property {string} exchange The mail exchange host name.
 */

/**
 * @typedef {object} DnsResolver
 * @property {(name: string, options?: object) => Promise<DnsTxtRecord[]>} resolveTxt
 * @property {(name: string, options?: object) => Promise<string[]>} resolveAddresses The A and AAAA addresses.
 * @property {(name: string, options?: object) => Promise<DnsMxRecord[]>} resolveMx
 * @property {(address: string, options?: object) => Promise<string[]>} resolvePtr
 */

/**
 * Checks that a value has the shape every check reads DNS through, and returns it. The check is explicit so a missing
 * or misspelled method fails with a clear message instead of an empty audit; a resolver that cannot answer rejects
 * with an error rather than inventing an answer.
 *
 * @param {unknown} resolver The resolver to check.
 * @returns {DnsResolver} The same resolver, typed.
 * @throws {TypeError} The value is not an object or is missing one of the four methods.
 */
export function assertDnsResolver(resolver) {
  if (resolver === null || typeof resolver !== "object") {
    throw new TypeError("A DNS resolver is required.");
  }
  for (const method of REQUIRED_METHODS) {
    if (typeof resolver[method] !== "function") {
      throw new TypeError(`A DNS resolver needs ${method}().`);
    }
  }
  return resolver;
}
