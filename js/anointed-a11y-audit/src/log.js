// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The log line of a handled failure. Every catch in the kit writes one at Warning or higher, with the id of the call and
 * the URL or the text that failed, before it returns, rethrows or stops, so no failure goes unrecorded. An app routes
 * the lines elsewhere with setLogger, as the .NET kit does with LogMessage.LogAdded.
 */

/** The prefix of every log line the kit writes. */
export const LOG_PREFIX = "anointed-a11y-audit";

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
 * Describes the wait a crawl used between two page reads, in the words the .NET run log uses.
 * @param {number} delayMs The milliseconds the crawl waited between two page reads. Zero for no wait.
 * @returns {string} The pacing, for example "250 ms delay between pages" or "no delay between requests".
 */
export function pacingSuffix(delayMs) {
  return delayMs === 0 ? "no delay between requests" : `${delayMs} ms delay between pages`;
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
