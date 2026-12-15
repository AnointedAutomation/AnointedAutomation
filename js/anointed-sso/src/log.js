// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The log line of a handled failure. Every catch in the kit writes one at Warning or higher, with the id of the call and
 * the URL or the text that failed, before it returns, rethrows or stops, so no failure goes unrecorded. An app routes
 * the lines elsewhere with setLogger, as the .NET kit does with LogMessage.LogAdded.
 */

/** The prefix of every log line the kit writes. */
export const LOG_PREFIX = "anointed-sso";

/**
 * Writes one log line to the console at the given level.
 * @param {"warning"|"error"} level The level of the line.
 * @param {string} id The id of the call that failed, for example "crawl.createGuardedFetch".
 * @param {string} message What failed, in plain words.
 * @param {unknown} [cause] The caught value, when there is one.
 * @returns {void}
 */
function consoleLogger(level, id, message, cause) {
  const line = `${LOG_PREFIX} ${level} ${id}: ${message}`;
  let text = line;
  if (cause !== undefined) {
    const detail = cause instanceof Error ? `${cause.name}: ${cause.message}` : String(cause);
    text = `${line} (${detail})`;
  }
  if (level === "error") {
    console.error(text);
  } else {
    console.warn(text);
  }
}

let activeLogger = consoleLogger;

/**
 * Routes the log lines of the kit to another sink, for example a file or the logger of the app.
 * @param {(level: "warning"|"error", id: string, message: string, cause: unknown) => void} logger The sink.
 * @returns {void}
 * @throws {TypeError} The logger is not a function.
 */
export function setLogger(logger) {
  if (typeof logger !== "function") {
    throw new TypeError("A logger is a function (level, id, message, cause).");
  }
  activeLogger = logger;
}

/**
 * Puts the default console logger back.
 * @returns {void}
 */
export function resetLogger() {
  activeLogger = consoleLogger;
}

/**
 * Logs a failure the kit recovers from, such as a page that did not answer or a link it skipped.
 * @param {string} id The id of the call that failed.
 * @param {string} message What failed.
 * @param {unknown} [cause] The caught value, when there is one.
 * @returns {void}
 */
export function logWarning(id, message, cause) {
  activeLogger("warning", id, message, cause);
}

/**
 * Logs a failure that stops the call, before the kit rethrows it or returns a failure.
 * @param {string} id The id of the call that failed.
 * @param {string} message What failed.
 * @param {unknown} [cause] The caught value, when there is one.
 * @returns {void}
 */
export function logError(id, message, cause) {
  activeLogger("error", id, message, cause);
}

/** The errors a kit call has already logged, so a caller above that catches them does not log the same failure again. */
const reported = new WeakSet();

/**
 * Records that a failure has been logged, so the catch that decides the outcome does not log it a second time.
 * @param {unknown} error The error about to be thrown after its log line.
 * @returns {unknown} The same error, so `throw markReported(error)` reads as one step.
 */
export function markReported(error) {
  if (typeof error === "object" && error !== null) reported.add(error);
  return error;
}

/**
 * Tells whether a failure has already been logged by the call that raised it.
 * @param {unknown} error The caught value.
 * @returns {boolean} True when markReported saw it.
 */
export function wasReported(error) {
  return typeof error === "object" && error !== null && reported.has(error);
}

/**
 * A copy of an error that keeps its type and stack but not its message, for a failure whose message can quote secret
 * input (a token, a cookie, a response body). The sink still receives an Error, so it records the type and where it
 * happened, and the secret never reaches the log.
 * @param {unknown} error The caught value.
 * @returns {Error} An error with the same name and a fixed message.
 */
export function withoutMessage(error) {
  const safe = new Error("the message is withheld because it can quote secret input");
  safe.name = error instanceof Error ? error.name : "NonError";
  return safe;
}
