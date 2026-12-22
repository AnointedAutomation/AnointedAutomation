// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The log line of a handled failure. Every catch in the kit writes one at Warning or higher, with the id of the call and
 * the URL or the text that failed, before it returns, rethrows or stops, so no failure goes unrecorded. An app routes
 * the lines elsewhere with setLogger, as the .NET kit does with LogMessage.LogAdded.
 */

/** The prefix of every log line the kit writes. */
export const LOG_PREFIX = "anointed-seo";

/**
 * Builds the sink of one kit's log lines: the console writer and the calls the kit uses to write at Warning or
 * higher. Every sink has its own active logger, so one kit never changes another kit's sink.
 * @param {string} prefix The prefix of every log line, for example "anointed-seo".
 * @returns {object} The sink: setLogger, resetLogger, logWarning and logError.
 */
/** Formats the caught value of one log line, or "" when there is none. */
function formatCause(cause) {
  if (cause === undefined) {
    return "";
  }
  const detail = cause instanceof Error ? `${cause.name}: ${cause.message}` : String(cause);
  return ` (${detail})`;
}

export function createLogger(prefix) {
  const writeConsole = (level, id, message, cause) => {
    const text = `${prefix} ${level} ${id}: ${message}${formatCause(cause)}`;
    if (level === "error") {
      console.error(text);
    } else {
      console.warn(text);
    }
  };
  let sink = writeConsole;
  return {
    setLogger(logger) {
      if (typeof logger !== "function") {
        throw new TypeError("A logger is a function (level, id, message, cause).");
      }
      sink = logger;
    },
    resetLogger() {
      sink = writeConsole;
    },
    logWarning(id, message, cause) {
      sink("warning", id, message, cause);
    },
    logError(id, message, cause) {
      sink("error", id, message, cause);
    },
  };
}

const { setLogger, resetLogger, logWarning, logError } = createLogger(LOG_PREFIX);

export { setLogger, resetLogger, logWarning, logError };
