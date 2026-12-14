// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

const HTML_ESCAPES = Object.freeze({
  0x22: "&quot;",
  0x26: "&amp;",
  0x27: "&#39;",
  0x3c: "&lt;",
  0x3e: "&gt;",
});

/**
 * Encodes text for HTML the way `System.Net.WebUtility.HtmlEncode` does: the five HTML-sensitive characters, and
 * every character from code point 160 to 255 as a numeric entity, so an accented name survives any encoding and a
 * character above that range stays as it is. This is the `htmlEncode` of the .NET template stack, and `escapeHtml` is
 * the name #924 already shipped for it.
 *
 * @param {string} text The text to encode.
 * @returns {string} The encoded text.
 * @throws {TypeError} The text is not a string.
 */
export function htmlEncode(text) {
  if (typeof text !== "string") {
    throw new TypeError("HTML encoding needs text.");
  }
  let encoded = "";
  for (let i = 0; i < text.length; i += 1) {
    const code = text.charCodeAt(i);
    if (Object.hasOwn(HTML_ESCAPES, code)) {
      encoded += HTML_ESCAPES[code];
    } else if (code >= 0xa0 && code <= 0xff) {
      encoded += `&#${code};`;
    } else {
      encoded += text[i];
    }
  }
  return encoded;
}

/** The #924 name for {@link htmlEncode}, kept so an existing consumer does not change. */
export const escapeHtml = htmlEncode;
