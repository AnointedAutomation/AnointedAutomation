// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Minimal Cookie / Set-Cookie helpers so the adapters need no cookie-parser dependency.

import { logWarning } from "./log.js";

const COOKIE_NAME = /^[!#$%&'*+\-.^_`|~0-9A-Za-z]+$/;

/**
 * @summary    Parse a `Cookie` request header into a name to value map.
 * @description
 *   The first occurrence of a name wins (browsers send the most specific path first). Values that are not
 *   valid percent-encoding are kept raw rather than dropped.
 * @param {string | null | undefined} header
 * @returns {Record<string, string>}
 */
export function parseCookieHeader(header) {
  const cookies = {};
  if (typeof header !== "string" || header === "") return cookies;
  for (const part of header.split(";")) {
    const parsed = parseCookiePart(part);
    if (parsed === null) continue;
    if (Object.prototype.hasOwnProperty.call(cookies, parsed.name)) continue;
    try {
      cookies[parsed.name] = decodeURIComponent(parsed.value);
    } catch (err) {
      logWarning("cookies.parseCookieHeader", `The value of the cookie ${parsed.name} is not valid percent-encoding, so it is kept as sent.`, err);
      cookies[parsed.name] = parsed.value;
    }
  }
  return cookies;
}

/**
 * @summary    Parse one `Cookie` header part into a name and value, or null when it is not a cookie.
 * @description
 *   The first `=` splits name from value; an empty name is not a cookie. Surrounding quotes are stripped.
 * @param {string} part
 * @returns {{name: string, value: string} | null}
 */
function parseCookiePart(part) {
  const eq = part.indexOf("=");
  if (eq <= 0) return null;
  const name = part.slice(0, eq).trim();
  if (name === "") return null;
  let value = part.slice(eq + 1).trim();
  if (value.startsWith('"') && value.endsWith('"') && value.length >= 2) value = value.slice(1, -1);
  return { name, value };
}

/**
 * @summary    Build a `Set-Cookie` header value.
 * @param {string} name
 * @param {string} value
 * @param {{path: string, maxAge: number, httpOnly: boolean, secure: boolean, sameSite: "Lax" | "Strict" | "None", domain?: string}} options
 * @returns {string}
 * @throws {TypeError} When the cookie name is not a valid token.
 */
export function serializeCookie(name, value, options) {
  if (!COOKIE_NAME.test(name)) throw new TypeError(`invalid cookie name ${name}`);
  const parts = [`${name}=${encodeURIComponent(value)}`, `Path=${options.path}`, `Max-Age=${Math.floor(options.maxAge)}`];
  if (options.domain !== undefined) parts.push(`Domain=${options.domain}`);
  if (options.httpOnly) parts.push("HttpOnly");
  if (options.secure) parts.push("Secure");
  parts.push(`SameSite=${options.sameSite}`);
  return parts.join("; ");
}
