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
  const lines = raw.split("\n");
  let name = null;
  let value = "";

  for (const rawLine of lines) {
    const line = rawLine.endsWith("\r") ? rawLine.slice(0, -1) : rawLine;
    if (line.length === 0) {
      break;
    }

    if (line[0] === " " || line[0] === "\t") {
      if (name === null) {
        throw new TypeError("A header block cannot start with a continuation line.");
      }
      value += ` ${line.trim()}`;
      continue;
    }

    if (name !== null) {
      headers.push([name, value.trim()]);
      value = "";
    }

    const colon = line.indexOf(":");
    if (colon <= 0) {
      throw new TypeError(`The header block has a line that is not a header: ${line}`);
    }
    name = line.slice(0, colon).trim();
    if (name.length === 0) {
      throw new TypeError("The header block has a header with no name.");
    }
    value = line.slice(colon + 1).trim();
  }

  if (name !== null) {
    headers.push([name, value.trim()]);
  }
  return headers;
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
  let pairs;
  if (typeof headers === "string") {
    pairs = parseHeaderBlock(headers);
  } else if (Array.isArray(headers)) {
    pairs = headers;
  } else {
    throw new TypeError("The headers are a header block string or a list of name and value pairs.");
  }

  if (Object.hasOwn(MessageKind, "None") && kind === MessageKind.None) {
    throw new TypeError("A message kind of marketing or transactional is required.");
  }
  if (kind !== MessageKind.Marketing && kind !== MessageKind.Transactional) {
    throw new TypeError("A message kind of marketing or transactional is required.");
  }

  const unsubscribeHeaders = [];
  const postHeaders = [];
  const dkimHeaders = [];
  for (const pair of pairs) {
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

    if (name.toLowerCase() === UNSUBSCRIBE_NAME.toLowerCase()) {
      unsubscribeHeaders.push(value);
      continue;
    }
    if (name.toLowerCase() === POST_NAME.toLowerCase()) {
      postHeaders.push(value);
      continue;
    }
    if (name.toLowerCase() === DKIM_NAME.toLowerCase()) {
      dkimHeaders.push(value);
    }
  }

  const report = new DeliverabilityReport();
  const uris = [];
  const hasUnsubscribe = unsubscribeHeaders.length > 0;
  const hasPost = postHeaders.length > 0;

  if (kind === MessageKind.Transactional && !hasUnsubscribe && !hasPost) {
    return result(uris, false, report.findings);
  }

  if (unsubscribeHeaders.length > 1) {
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

  if (!hasUnsubscribe) {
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
    } else if (hasPost) {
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
  } else {
    for (const header of unsubscribeHeaders) {
      parseUris(header, uris, report);
    }

    const httpsUris = [];
    const httpUris = [];
    for (const uri of uris) {
      if (uri.toLowerCase().startsWith("https:")) {
        httpsUris.push(uri);
        continue;
      }
      if (uri.toLowerCase().startsWith("http:")) {
        httpUris.push(uri);
      }
    }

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

  if (hasPost) {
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
      break;
    }
  } else if (kind === MessageKind.Marketing) {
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

  let covering = false;
  for (const signature of dkimHeaders) {
    if (coversUnsubscribeHeaders(signature)) {
      covering = true;
      break;
    }
  }

  if (covering) {
    report.add(
      finding(
        "unsub.signature-not-verified",
        DeliverabilitySeverity.Info,
        "A DKIM-Signature header lists both List-Unsubscribe headers in its h= tag; the signature itself is not verified here.",
        "h= lists list-unsubscribe and list-unsubscribe-post",
        RFC8058_SIGNATURE,
      ),
    );
  } else if (dkimHeaders.length === 0) {
    if (kind === MessageKind.Marketing) {
      report.add(
        finding(
          "unsub.no-dkim-signature",
          DeliverabilitySeverity.Error,
          "The marketing message has no DKIM-Signature header, so neither unsubscribe header is signed.",
          "no DKIM-Signature header",
          RFC8058_SIGNATURE,
        ),
      );
    } else {
      report.add(notSigned(dkimHeaders, kind));
    }
  } else {
    report.add(notSigned(dkimHeaders, kind));
  }

  const ready = kind === MessageKind.Marketing && report.errorCount === 0;
  return result(uris, ready, report.findings);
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
    const tag = part.trim();
    const equals = tag.indexOf("=");
    if (equals <= 0) {
      continue;
    }
    // RFC 6376 section 3.2 allows folding whitespace around the '=', so "h =" names the same tag as "h=".
    const tagName = tag.slice(0, equals).trim();
    if (tagName.toLowerCase() !== "h") {
      continue;
    }

    let unsubscribe = false;
    let post = false;
    for (const rawName of tag.slice(equals + 1).split(":")) {
      const name = rawName.trim().toLowerCase();
      if (name === "list-unsubscribe") {
        unsubscribe = true;
        continue;
      }
      if (name === "list-unsubscribe-post") {
        post = true;
      }
    }
    if (unsubscribe && post) {
      return true;
    }
  }
  return false;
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
