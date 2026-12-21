// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * Writes one process warning under the stable code `DELIVERABILITY`. The package is a library, so the line goes to
 * `process.emitWarning`, the same way the default DNS resolver reports a failed lookup; a caller that wants no warning
 * can filter the process warning event.
 *
 * @param {string} message What failed.
 * @param {unknown} [cause] The caught value, appended as `(Name: message)` for an Error and as text otherwise.
 * @returns {void}
 */
function emit(message, cause) {
  let text = message;
  if (cause !== undefined) {
    const detail = cause instanceof Error ? `${cause.name}: ${cause.message}` : String(cause);
    text = `${message} (${detail})`;
  }
  process.emitWarning(text, { code: "DELIVERABILITY" });
}

/**
 * Logs a failure a check recovers from, before it handles the failure, so a failure is never silent.
 *
 * @param {string} message What failed and what the code does instead.
 * @param {unknown} [cause] The caught value.
 * @returns {void}
 */
export function logWarning(message, cause) {
  emit(message, cause);
}

/**
 * Logs a failure that stops the call or the run, before the code rethrows it or ends the run with a failing exit code.
 *
 * @param {string} message What failed and what stops.
 * @param {unknown} [cause] The caught value.
 * @returns {void}
 */
export function logError(message, cause) {
  emit(message, cause);
}
