// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The one JSON writer for a receipt and a year-end statement: two-space indentation with a line feed, member order as
 * the object declares it, and the escaping `System.Text.Json` writes by default, so the same document always produces
 * the same bytes as the .NET package.
 */

const SHORT_ESCAPES = Object.freeze({
  0x08: "\\b",
  0x09: "\\t",
  0x0a: "\\n",
  0x0c: "\\f",
  0x0d: "\\r",
  0x22: '\\"',
  0x5c: "\\\\",
});

/** The six printable characters the .NET encoder escapes so an HTML host can embed the JSON. */
const ENCODED_PRINTABLE = Object.freeze([0x26, 0x27, 0x2b, 0x3c, 0x3e]);

/**
 * Writes one JSON string exactly as the .NET serializer does: control characters, the HTML-sensitive printable
 * characters and every non-ASCII character are `\uXXXX` escapes with upper-case hex digits.
 *
 * @param {string} text The text to write.
 * @returns {string} The quoted JSON string.
 */
function quote(text) {
  let written = '"';
  for (let i = 0; i < text.length; i += 1) {
    const code = text.charCodeAt(i);
    if (Object.hasOwn(SHORT_ESCAPES, code)) {
      written += SHORT_ESCAPES[code];
    } else if (code < 0x20 || code >= 0x7f || ENCODED_PRINTABLE.includes(code)) {
      written += `\\u${code.toString(16).toUpperCase().padStart(4, "0")}`;
    } else {
      written += text[i];
    }
  }

  return `${written}"`;
}

/**
 * Writes one value with the package's fixed settings.
 *
 * @param {unknown} value The value to write.
 * @param {number} level The current indentation level.
 * @returns {string} The JSON text of the value.
 */
function write(value, level) {
  if (value === null || value === undefined) {
    return "null";
  }
  if (typeof value === "boolean") {
    return value ? "true" : "false";
  }
  if (typeof value === "number") {
    return writeNumber(value);
  }
  if (typeof value === "string") {
    return quote(value);
  }
  if (Array.isArray(value)) {
    return writeArray(value, level);
  }
  if (typeof value === "object") {
    return writeObject(value, level);
  }

  throw new TypeError(`A receipt document cannot hold a ${typeof value}.`);
}

/**
 * Writes an integer number of minor units.
 *
 * @param {number} value The number.
 * @returns {string} The JSON number.
 * @throws {TypeError} The number is not a safe integer.
 */
function writeNumber(value) {
  if (!Number.isSafeInteger(value)) {
    throw new TypeError("A receipt document holds integer minor units only.");
  }
  return String(value);
}

/**
 * Writes an array with the package's indentation.
 *
 * @param {unknown[]} value The array.
 * @param {number} level The current indentation level.
 * @returns {string} The JSON array.
 */
function writeArray(value, level) {
  if (value.length === 0) {
    return "[]";
  }
  const inner = "  ".repeat(level + 1);
  const items = value.map((item) => inner + write(item, level + 1));
  return `[\n${items.join(",\n")}\n${"  ".repeat(level)}]`;
}

/**
 * Writes an object with the package's fixed member order.
 *
 * @param {object} value The object.
 * @param {number} level The current indentation level.
 * @returns {string} The JSON object.
 */
function writeObject(value, level) {
  const document = typeof value.toJSON === "function" ? value.toJSON() : value;
  const names = Object.keys(document).filter((name) => document[name] !== undefined);
  if (names.length === 0) {
    return "{}";
  }
  const inner = "  ".repeat(level + 1);
  const members = names.map((name) => `${inner}${quote(name)}: ${write(document[name], level + 1)}`);
  return `{\n${members.join(",\n")}\n${"  ".repeat(level)}}`;
}

/**
 * Serializes a receipt, a statement or a list of statements as the indented JSON text the .NET package writes, with
 * no trailing newline.
 *
 * @param {unknown} value The document to serialize.
 * @returns {string} The JSON text.
 */
export function toJsonText(value) {
  return write(value, 0);
}
