// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The log line of a handled failure. This package runs on the user's device, so it never prints to a console: the app
 * sets a sink with setLogger that sends every line to its own backend, and every factory refuses to run until it has one.
 */

import { AnointedSignInError, ERROR_CODES } from "./request.js";

/** The prefix of every log line the kit writes. */
export const LOG_PREFIX = "anointed-sso-react-native";

/** @type {((level: "warning"|"error", id: string, message: string, cause: unknown) => void) | null} */
let activeLogger = null;

/**
 * Routes the log lines of the kit to the sink of the app, which sends them to the backend of the app.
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
 * Removes the sink, so the factories refuse to run until setLogger is called again.
 * @returns {void}
 */
export function resetLogger() {
  activeLogger = null;
}

/**
 * Fails fast when the app has not set a sink, so no failure can go unrecorded.
 * @returns {void}
 * @throws {AnointedSignInError} config, when no sink is set.
 */
export function assertLoggerSet() {
  if (activeLogger === null) {
    throw new AnointedSignInError(
      ERROR_CODES.CONFIG,
      "@anointedautomation/sso-react-native: call setLogger(sink) with a sink that sends to your backend before creating a sign-in",
    );
  }
}

/**
 * Logs a failure the kit recovers from.
 * @param {string} id The id of the call that failed, for example "signIn.signIn".
 * @param {string} message What failed.
 * @param {unknown} [cause] The caught value, when there is one.
 * @returns {void}
 */
export function logWarning(id, message, cause) {
  assertLoggerSet();
  activeLogger("warning", id, message, cause);
}

/**
 * Logs a failure that stops the call, before the kit rethrows it.
 * @param {string} id The id of the call that failed.
 * @param {string} message What failed.
 * @param {unknown} [cause] The caught value, when there is one.
 * @returns {void}
 */
export function logError(id, message, cause) {
  assertLoggerSet();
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
