// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Parses a semicolon-separated tag list, as DKIM and DMARC records use, into a lower-case keyed map.
 *
 * @param {string} record The record text.
 * @returns {Map<string, string>} Every tag with its trimmed value; a part with no equals sign is skipped.
 */
export function parseTags(record) {
  const tags = new Map();
  for (const part of record.split(";")) {
    const trimmed = part.trim();
    const equals = trimmed.indexOf("=");
    if (equals <= 0) {
      continue;
    }
    tags.set(trimmed.slice(0, equals).trim().toLowerCase(), trimmed.slice(equals + 1).trim());
  }
  return tags;
}
