// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";

const UNSUBSCRIBE_NAME = "List-Unsubscribe";
const POST_NAME = "List-Unsubscribe-Post";
const DKIM_NAME = "DKIM-Signature";
const POST_TOKEN = "List-Unsubscribe=One-Click";
const RFC2369 = "https://www.rfc-editor.org/rfc/rfc2369#section-3.2";
const RFC8058_POST = "https://www.rfc-editor.org/rfc/rfc8058#section-3.1";
const RFC8058_SIGNATURE = "https://www.rfc-editor.org/rfc/rfc8058#section-4";

/**
 * What kind of mail the checked message is, which decides how strict the unsubscribe rules are. `none` is the
 * undetermined value and every check rejects it.
 */
export const MessageKind = Object.freeze({
  None: "none",
  Marketing: "marketing",
  Transactional: "transactional",
});

/**
 * Splits a raw header block into name and value pairs, unfolding folded lines per RFC 5322 section 2.2.3 and stopping
 * at the first empty line, so a message body is never read as headers. Names and values are trimmed; duplicates are
 * kept in order.
 *
 * @param {string} raw The header block text, with CRLF or LF line endings.
 * @returns {Array<[string, string]>} The headers in order.
 * @throws {TypeError} The text is not a string, the block starts with a continuation line, or a line is not a header.
 */
export function parseHeaderBlock(raw) {
  if (typeof raw !== "string") {
    throw new TypeError("A header block is required.");
  }

  const headers = [];
  let name = null;
  let value = "";
  for (const rawLine of raw.split("\n")) {
    const line = rawLine.endsWith("\r") ? rawLine.slice(0, -1) : rawLine;
    if (line.length === 0) {
      break;
    }
    if (isContinuationLine(line)) {
      value = appendContinuation(name, value, line);
      continue;
    }
    if (name !== null) {
      headers.push([name, value.trim()]);
    }
    ({ name, value } = parseHeaderLine(line));
  }

  if (name !== null) {
    headers.push([name, value.trim()]);
  }
  return headers;
}

/**
 * Tells whether a header line continues the previous value.
 *
 * @param {string} line The unfolded line.
 * @returns {boolean} True when the line is a continuation.
 */
function isContinuationLine(line) {
  return line[0] === " " || line[0] === "\t";
}

/**
 * Appends a folded continuation line to the current header value.
 *
 * @param {string | null} name The current header name.
 * @param {string} value The current header value.
 * @param {string} line The continuation line.
 * @returns {string} The updated value.
 * @throws {TypeError} The block starts with a continuation line.
 */
function appendContinuation(name, value, line) {
  if (name === null) {
    throw new TypeError("A header block cannot start with a continuation line.");
  }
  return `${value} ${line.trim()}`;
}

/**
 * Parses one header name and value line.
 *
 * @param {string} line The header line.
 * @returns {{name: string, value: string}} The parsed header.
 * @throws {TypeError} The line is not a valid header.
 */
function parseHeaderLine(line) {
  const colon = line.indexOf(":");
  if (colon <= 0) {
    throw new TypeError(`The header block has a line that is not a header: ${line}`);
  }
  const name = line.slice(0, colon).trim();
  if (name.length === 0) {
    throw new TypeError("The header block has a header with no name.");
  }
  return { name, value: line.slice(colon + 1).trim() };
}

/**
 * Checks the unsubscribe headers of one sample message offline: the `List-Unsubscribe` URIs (RFC 2369 section 3.2),
 * the exact `List-Unsubscribe-Post` token (RFC 8058 section 3.1) and whether a `DKIM-Signature` covers both headers in
 * its `h=` tag (RFC 8058 section 4). It never sends a request to a URI and never verifies a signature; a normal outcome,
 * including a missing or broken header, is a finding.
 *
 * @param {string|Array<[string, string]>} headers The header block text, or the name and value pairs a parser gives.
 * @param {"marketing"|"transactional"} kind The message kind; `none` is rejected.
 * @returns {{unsubscribeUris: readonly string[], oneClickReady: boolean, findings: readonly DeliverabilityFinding[]}}
 *   The URIs, whether one-click unsubscribe is ready, and the findings sorted deterministically.
 * @throws {TypeError} The headers or the kind is missing, the kind is `none`, or a header name or value is not a
 *   string.
 */
export function checkUnsubscribeHeaders(headers, kind) {
  const pairs = normalizeHeaderInput(headers);
  assertMessageKind(kind);
  const grouped = collectHeaders(pairs);
  const report = new DeliverabilityReport();
  const uris = [];

  if (kind === MessageKind.Transactional && grouped.unsubscribeHeaders.length === 0 && grouped.postHeaders.length === 0) {
    return result(uris, false, report.findings);
  }

  addDuplicateUnsubscribeFinding(grouped.unsubscribeHeaders, report);
  evaluateUnsubscribeHeaders(grouped.unsubscribeHeaders, grouped.postHeaders.length > 0, kind, uris, report);
  evaluatePostHeader(grouped.postHeaders, kind, report);
  evaluateSignature(grouped.dkimHeaders, kind, report);

  const ready = kind === MessageKind.Marketing && report.errorCount === 0;
  return result(uris, ready, report.findings);
}

/**
 * Normalizes the input to a list of header name and value pairs.
 *
 * @param {string|Array<[string, string]>} headers The header block text, or the name and value pairs.
 * @returns {Array<[string, string]>} The header pairs.
 * @throws {TypeError} The headers are not a string or a pair list.
 */
function normalizeHeaderInput(headers) {
  if (typeof headers === "string") {
    return parseHeaderBlock(headers);
  }
  if (Array.isArray(headers)) {
    return headers;
  }
  throw new TypeError("The headers are a header block string or a list of name and value pairs.");
}

/**
 * Rejects an unknown or undetermined message kind.
 *
 * @param {string} kind The message kind.
 * @returns {void}
 * @throws {TypeError} The kind is missing, unknown or `none`.
 */
function assertMessageKind(kind) {
  if (Object.hasOwn(MessageKind, "None") && kind === MessageKind.None) {
    throw new TypeError("A message kind of marketing or transactional is required.");
  }
  if (kind !== MessageKind.Marketing && kind !== MessageKind.Transactional) {
    throw new TypeError("A message kind of marketing or transactional is required.");
  }
}

/**
 * Groups the header pairs by the three names this check reads.
 *
 * @param {Array<[string, string]>} pairs The header pairs.
 * @returns {{unsubscribeHeaders: string[], postHeaders: string[], dkimHeaders: string[]}} The grouped values.
 * @throws {TypeError} A pair or a name or value is not the expected type.
 */
function collectHeaders(pairs) {
  const unsubscribeHeaders = [];
  const postHeaders = [];
  const dkimHeaders = [];
  for (const pair of pairs) {
    addHeaderValue(pair, unsubscribeHeaders, postHeaders, dkimHeaders);
  }
  return { unsubscribeHeaders, postHeaders, dkimHeaders };
}

/**
 * Validates one header pair and adds its value to the matching group.
 *
 * @param {unknown} pair The header pair.
 * @param {string[]} unsubscribeHeaders The List-Unsubscribe values.
 * @param {string[]} postHeaders The List-Unsubscribe-Post values.
 * @param {string[]} dkimHeaders The DKIM-Signature values.
 * @returns {void}
 * @throws {TypeError} The pair is malformed.
 */
function addHeaderValue(pair, unsubscribeHeaders, postHeaders, dkimHeaders) {
  if (!Array.isArray(pair) || pair.length !== 2) {
    throw new TypeError("Every header is a [name, value] pair.");
  }
  const name = pair[0];
  const value = pair[1];
  if (typeof name !== "string") {
    throw new TypeError("A header name must be a string.");
  }
  if (typeof value !== "string") {
    throw new TypeError("A header value must be a string.");
  }

  const lower = name.toLowerCase();
  if (lower === UNSUBSCRIBE_NAME.toLowerCase()) {
    unsubscribeHeaders.push(value);
    return;
  }
  if (lower === POST_NAME.toLowerCase()) {
    postHeaders.push(value);
    return;
  }
  if (lower === DKIM_NAME.toLowerCase()) {
    dkimHeaders.push(value);
  }
}

/**
 * Reports a duplicate List-Unsubscribe header.
 *
 * @param {string[]} unsubscribeHeaders The List-Unsubscribe values.
 * @param {DeliverabilityReport} report The report.
 * @returns {void}
 */
function addDuplicateUnsubscribeFinding(unsubscribeHeaders, report) {
  if (unsubscribeHeaders.length <= 1) {
    return;
  }
  report.add(
    finding(
      "unsub.duplicate-header",
      DeliverabilitySeverity.Error,
      `The message has ${unsubscribeHeaders.length} List-Unsubscribe headers, and RFC 2369 allows one, so a mail client cannot tell which to use.`,
      unsubscribeHeaders.join(" | "),
      RFC2369,
    ),
  );
}

/**
 * Evaluates the List-Unsubscribe header values and collects their URIs.
 *
 * @param {string[]} unsubscribeHeaders The List-Unsubscribe values.
 * @param {boolean} hasPost Whether a post header is present.
 * @param {"marketing"|"transactional"} kind The message kind.
 * @param {string[]} uris The URI list to fill.
 * @param {DeliverabilityReport} report The report.
 * @returns {void}
 */
function evaluateUnsubscribeHeaders(unsubscribeHeaders, hasPost, kind, uris, report) {
  if (unsubscribeHeaders.length === 0) {
    addMissingUnsubscribeFinding(hasPost, kind, report);
    return;
  }
  for (const header of unsubscribeHeaders) {
    parseUris(header, uris, report);
  }
  addUriFindings(uris, unsubscribeHeaders, report);
}

/**
 * Reports a missing List-Unsubscribe header.
 *
 * @param {boolean} hasPost Whether a post header is present.
 * @param {"marketing"|"transactional"} kind The message kind.
 * @param {DeliverabilityReport} report The report.
 * @returns {void}
 */
function addMissingUnsubscribeFinding(hasPost, kind, report) {
  if (kind === MessageKind.Marketing) {
    report.add(
      finding(
        "unsub.missing",
        DeliverabilitySeverity.Error,
        "The marketing message has no List-Unsubscribe header, so a reader has no way to opt out.",
        "no List-Unsubscribe header",
        RFC2369,
      ),
    );
    return;
  }
  if (hasPost) {
    report.add(
      finding(
        "unsub.no-https",
        DeliverabilitySeverity.Error,
        "The message has a List-Unsubscribe-Post header but no List-Unsubscribe header with an https URI.",
        "no List-Unsubscribe header",
        RFC8058_POST,
      ),
    );
  }
}

/**
 * Reports URI-scheme findings for the parsed unsubscribe URIs.
 *
 * @param {string[]} uris The parsed URIs.
 * @param {string[]} unsubscribeHeaders The raw header values.
 * @param {DeliverabilityReport} report The report.
 * @returns {void}
 */
function addUriFindings(uris, unsubscribeHeaders, report) {
  const httpsUris = uris.filter((uri) => uri.toLowerCase().startsWith("https:"));
  const httpUris = uris.filter((uri) => uri.toLowerCase().startsWith("http:"));

  if (httpsUris.length === 0) {
    report.add(
      finding(
        "unsub.no-https",
        DeliverabilitySeverity.Error,
        "The List-Unsubscribe header has no https URI, so a mail client cannot offer one-click unsubscribe.",
        evidenceOf(uris, unsubscribeHeaders),
        RFC8058_POST,
      ),
    );
  }
  if (httpUris.length > 0) {
    report.add(
      finding(
        "unsub.http-uri",
        DeliverabilitySeverity.Warning,
        "The List-Unsubscribe header uses http, which is not secure; use https.",
        httpUris.join(", "),
        RFC8058_POST,
      ),
    );
  }
  if (httpsUris.length > 1) {
    report.add(
      finding(
        "unsub.multiple-https",
        DeliverabilitySeverity.Info,
        `The List-Unsubscribe header offers ${httpsUris.length} https URIs; a mail client takes the first, so keep one.`,
        httpsUris.join(", "),
        RFC8058_POST,
      ),
    );
  }
}

/**
 * Reports a missing or invalid List-Unsubscribe-Post header.
 *
 * @param {string[]} postHeaders The List-Unsubscribe-Post values.
 * @param {"marketing"|"transactional"} kind The message kind.
 * @param {DeliverabilityReport} report The report.
 * @returns {void}
 */
function evaluatePostHeader(postHeaders, kind, report) {
  if (postHeaders.length === 0) {
    if (kind === MessageKind.Marketing) {
      report.add(
        finding(
          "unsub.no-post-header",
          DeliverabilitySeverity.Error,
          "The marketing message has no List-Unsubscribe-Post header, so a mail client cannot unsubscribe in one click.",
          "no List-Unsubscribe-Post header",
          RFC8058_POST,
        ),
      );
    }
    return;
  }

  for (const header of postHeaders) {
    const value = header.trim();
    if (value === POST_TOKEN) {
      continue;
    }
    report.add(
      finding(
        "unsub.post-value",
        DeliverabilitySeverity.Error,
        `The List-Unsubscribe-Post value is not the exact token RFC 8058 requires (${POST_TOKEN}); the token is case-sensitive.`,
        value.length === 0 ? "(empty value)" : value,
        RFC8058_POST,
      ),
    );
    return;
  }
}

/**
 * Reports whether a DKIM signature covers both unsubscribe headers.
 *
 * @param {string[]} dkimHeaders The DKIM-Signature values.
 * @param {"marketing"|"transactional"} kind The message kind.
 * @param {DeliverabilityReport} report The report.
 * @returns {void}
 */
function evaluateSignature(dkimHeaders, kind, report) {
  if (dkimHeaders.some(coversUnsubscribeHeaders)) {
    report.add(
      finding(
        "unsub.signature-not-verified",
        DeliverabilitySeverity.Info,
        "A DKIM-Signature header lists both List-Unsubscribe headers in its h= tag; the signature itself is not verified here.",
        "h= lists list-unsubscribe and list-unsubscribe-post",
        RFC8058_SIGNATURE,
      ),
    );
    return;
  }

  if (dkimHeaders.length === 0 && kind === MessageKind.Marketing) {
    report.add(
      finding(
        "unsub.no-dkim-signature",
        DeliverabilitySeverity.Error,
        "The marketing message has no DKIM-Signature header, so neither unsubscribe header is signed.",
        "no DKIM-Signature header",
        RFC8058_SIGNATURE,
      ),
    );
    return;
  }

  report.add(notSigned(dkimHeaders, kind));
}

/**
 * Freezes the answer, so it never changes after the check returns.
 *
 * @param {string[]} uris The URIs.
 * @param {boolean} oneClickReady Whether the message meets the one-click rules.
 * @param {DeliverabilityFinding[]} findings The sorted findings.
 * @returns {{unsubscribeUris: readonly string[], oneClickReady: boolean, findings: readonly DeliverabilityFinding[]}}
 *   The result.
 */
function result(uris, oneClickReady, findings) {
  return Object.freeze({
    unsubscribeUris: Object.freeze([...uris]),
    oneClickReady,
    findings: Object.freeze([...findings]),
  });
}

/**
 * Parses the `<URI>` entries of one `List-Unsubscribe` value.
 *
 * @param {string} value The header value.
 * @param {string[]} uris The list the URIs are added to.
 * @param {DeliverabilityReport} report The report a syntax error is added to.
 * @returns {void}
 */
function parseUris(value, uris, report) {
  let index = 0;
  while (index < value.length) {
    const character = value[index];
    if (character === " " || character === "\t" || character === ",") {
      index++;
      continue;
    }
    if (character !== "<") {
      report.add(syntax(value));
      return;
    }

    const close = value.indexOf(">", index + 1);
    if (close < 0) {
      report.add(syntax(value));
      return;
    }
    const uri = value.slice(index + 1, close).trim();
    if (uri.length === 0) {
      report.add(syntax(value));
      return;
    }
    uris.push(uri);
    index = close + 1;
  }
}

/**
 * Builds the syntax finding for text that is not an angle-bracketed URI.
 *
 * @param {string} value The header value.
 * @returns {DeliverabilityFinding} The error finding.
 */
function syntax(value) {
  return finding(
    "unsub.syntax",
    DeliverabilitySeverity.Error,
    "The List-Unsubscribe header has text outside its angle brackets; RFC 2369 lists <URI> entries separated by commas.",
    value.trim(),
    RFC2369,
  );
}

/**
 * Builds the finding for a signature that does not cover both unsubscribe headers.
 *
 * @param {string[]} dkimHeaders The DKIM-Signature headers present.
 * @param {"marketing"|"transactional"} kind Marketing (error) or transactional (warning).
 * @returns {DeliverabilityFinding} The finding.
 */
function notSigned(dkimHeaders, kind) {
  const severity = kind === MessageKind.Marketing ? DeliverabilitySeverity.Error : DeliverabilitySeverity.Warning;
  const evidence = dkimHeaders.length > 0 ? dkimHeaders[0] : "no DKIM-Signature header";
  return finding(
    "unsub.not-signed",
    severity,
    "No DKIM-Signature header lists both List-Unsubscribe headers in its h= tag, so a mail client cannot trust that the unsubscribe link came from the sender.",
    evidence,
    RFC8058_SIGNATURE,
  );
}

/**
 * Tells whether one signature lists both unsubscribe headers in its `h=` tag.
 *
 * @param {string} signature The DKIM-Signature value.
 * @returns {boolean} True when the `h=` tag names both headers.
 */
function coversUnsubscribeHeaders(signature) {
  for (const part of signature.split(";")) {
    const value = hTagValue(part);
    if (value !== null && listsBothUnsubscribeHeaders(value)) {
      return true;
    }
  }
  return false;
}

/**
 * Returns the value of an `h=` tag, or null for any other tag.
 *
 * @param {string} part One semicolon-delimited DKIM-Signature tag.
 * @returns {string | null} The tag value when the tag is `h`, otherwise null.
 */
function hTagValue(part) {
  const tag = part.trim();
  const equals = tag.indexOf("=");
  if (equals <= 0) {
    return null;
  }
  // RFC 6376 section 3.2 allows folding whitespace around the '=', so "h =" names the same tag as "h=".
  const tagName = tag.slice(0, equals).trim();
  if (tagName.toLowerCase() !== "h") {
    return null;
  }
  return tag.slice(equals + 1);
}

/**
 * Tells whether an `h=` tag value names both unsubscribe headers.
 *
 * @param {string} value The `h=` tag value.
 * @returns {boolean} True when both header names are present.
 */
function listsBothUnsubscribeHeaders(value) {
  let unsubscribe = false;
  let post = false;
  for (const rawName of value.split(":")) {
    const name = rawName.trim().toLowerCase();
    if (name === "list-unsubscribe") {
      unsubscribe = true;
    } else if (name === "list-unsubscribe-post") {
      post = true;
    }
  }
  return unsubscribe && post;
}

/**
 * Gives the evidence for a finding about the URIs.
 *
 * @param {string[]} uris The URIs parsed so far.
 * @param {string[]} headers The raw List-Unsubscribe values.
 * @returns {string} The URIs, or the raw values when none parsed.
 */
function evidenceOf(uris, headers) {
  if (uris.length > 0) {
    return uris.join(", ");
  }
  return headers.join(" | ");
}

/**
 * Builds a finding whose documentation is an RFC section.
 *
 * @param {string} code The stable dotted code.
 * @param {string} severity How much it matters.
 * @param {string} message The explanation.
 * @param {string} evidence The header or value it is about.
 * @param {string} docUrl The absolute RFC URL.
 * @returns {DeliverabilityFinding} The finding.
 */
function finding(code, severity, message, evidence, docUrl) {
  return new DeliverabilityFinding(code, severity, message, evidence, docUrl);
}
