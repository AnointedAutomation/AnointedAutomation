// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Logs one line before a check handles or rethrows an error, so a failure is never silent. The package is a library,
 * so the line goes to `process.emitWarning` under a stable code, the same way the default DNS resolver reports a
 * failed lookup; a caller that wants no warning can filter the process warning event.
 *
 * @param {string} message The line.
 * @param {string} [code] The warning code; defaults to `DELIVERABILITY`.
 * @returns {void}
 */
export function logWarning(message, code = "DELIVERABILITY") {
  process.emitWarning(message, { code });
}
